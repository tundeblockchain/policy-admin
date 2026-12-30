"""Check the built API against a private Compose project with an ephemeral API login."""

import json
import os
from pathlib import Path
import secrets
import socket
import subprocess
import time
from urllib.error import HTTPError, URLError
from urllib.request import urlopen

ROOT = Path(__file__).resolve().parents[1]
ENV = dict(os.environ, PAS_DB_PASSWORD=secrets.token_hex(24), PAS_DEMO_PASSWORD=secrets.token_hex(24))
PROJECT = "pas16-" + secrets.token_hex(8)
COMPOSE = ["docker", "compose", "-p", PROJECT, "-f", "compose.yaml", "-f", "backend/verify.override.yaml"]


def compose(*args, sql=None):
    return subprocess.run([*COMPOSE, *args], cwd=ROOT, env=ENV, input=sql, text=True,
                          stdout=subprocess.PIPE, check=True, timeout=240).stdout.strip()


def query(sql):
    compose("exec", "-T", "postgres", "psql", "-Xq", "-v", "ON_ERROR_STOP=1", "-U", "pas_local",
            "-d", "policy_admin", sql=sql)


def expect(api, url, status, attempts=1):
    for _ in range(attempts):
        if api.poll() is not None:
            raise RuntimeError("API exited before the check completed")
        try:
            with urlopen(url, timeout=7) as response:
                actual = response.status
        except HTTPError as error:
            actual = error.code
            if actual == 503:
                body = json.load(error)
                if body.get("title") != "Service unavailable" or body.get("detail") or not body.get("traceId"):
                    raise RuntimeError("Unexpected readiness error body")
        except URLError:
            actual = None
        if actual == status:
            print(url.rsplit("/", 1)[1], actual)
            return
        time.sleep(0.25)
    raise RuntimeError(f"Expected HTTP {status}, got {actual}")


def free_port():
    with socket.socket() as sock:
        sock.bind(("127.0.0.1", 0))
        return str(sock.getsockname()[1])


def verify():
    # Pin the chosen port across restarts so the same API process can reconnect.
    ENV["PAS_VERIFY_PORT"] = free_port()
    compose("up", "-d", "--wait", "postgres")
    port = compose("port", "postgres", "5432").rsplit(":", 1)[1]
    password = secrets.token_hex(24)
    query(f"CREATE ROLE pas_probe LOGIN PASSWORD '{password}';")
    connection = f"Host=127.0.0.1;Port={port};Database=policy_admin;Username=pas_probe;Password={password}"
    base = f"http://127.0.0.1:{free_port()}"
    env = dict(os.environ, ConnectionStrings__PolicyAdmin=connection, ASPNETCORE_ENVIRONMENT="Production")
    dll = ROOT / "backend/PolicyAdmin.Api/bin/Debug/net10.0/PolicyAdmin.Api.dll"
    api = subprocess.Popen(["dotnet", dll, "--urls", base], cwd=dll.parent, env=env, stdout=subprocess.DEVNULL)
    try:
        live, ready = base + "/health/live", base + "/health/ready"
        expect(api, live, 200, 60)
        expect(api, ready, 503)
        compose("run", "--rm", "--no-deps", "migrate", "update")
        expect(api, ready, 503)
        query("GRANT pas_api TO pas_probe;")
        expect(api, ready, 200)
        compose("stop", "postgres")
        expect(api, live, 200)
        expect(api, ready, 503)
        compose("up", "-d", "--wait", "postgres")
        expect(api, ready, 200, 12)
    finally:
        api.terminate()
        api.wait(timeout=10)


if __name__ == "__main__":
    try:
        verify()
    finally:
        compose("down", "--volumes")
