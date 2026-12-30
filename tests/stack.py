"""Start a private instance of the real API, Auth emulator and database."""

from contextlib import contextmanager
import os
from pathlib import Path
import secrets
import socket
import subprocess
import time
from urllib.error import URLError
from urllib.request import urlopen

ROOT = Path(__file__).resolve().parents[1]
DLL = ROOT / "backend/PolicyAdmin.Api/bin/Debug/net10.0/PolicyAdmin.Api.dll"


def port():
    with socket.socket() as sock:
        sock.bind(("127.0.0.1", 0))
        return str(sock.getsockname()[1])


@contextmanager
def api(connection):
    base = f"http://127.0.0.1:{port()}"
    settings = dict(os.environ, ConnectionStrings__PolicyAdmin=connection,
                    ASPNETCORE_ENVIRONMENT="Test", DOTNET_ENVIRONMENT="Test",
                    Firebase__ProjectId="demo-policy-admin", FIREBASE_AUTH_EMULATOR_HOST="127.0.0.1:9099")
    process = subprocess.Popen(["dotnet", DLL, "--urls", base], env=settings, cwd=DLL.parent,
                               stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    try:
        deadline = time.monotonic() + 45
        while process.poll() is None and time.monotonic() < deadline:
            try:
                with urlopen(base + "/health/ready", timeout=6) as response:
                    if response.status == 200:
                        break
            except URLError:
                pass
            time.sleep(0.25)
        else:
            raise RuntimeError("Disposable API failed readiness")
        yield base
    finally:
        process.terminate()
        process.wait(timeout=15)


def journeys(edge):
    if not DLL.is_file():
        raise SystemExit("Build the API before running browser tests")
    project = "pas20-" + secrets.token_hex(8)
    password = secrets.token_hex(24)
    env = dict(os.environ, PAS_DEMO_PASSWORD=password, PAS_DB_PASSWORD=secrets.token_hex(24),
               PAS_VERIFY_PORT=port(), COMPOSE_DISABLE_ENV_FILE="1")

    def compose(*args, sql=None):
        command = ["docker", "compose", "-p", project, "-f", "compose.yaml",
                   "-f", "backend/verify.override.yaml", "-f", "tests/verify.override.yaml", *args]
        # Failed SQL statements may contain the disposable login password.
        return subprocess.run(command, input=sql, cwd=ROOT, env=env, check=True, text=True,
                              stderr=subprocess.DEVNULL if sql else None,
                              stdout=subprocess.PIPE, timeout=600).stdout.strip()

    print("Starting disposable stack", project, flush=True)
    try:
        compose("up", "-d", "--build", "--wait", "postgres", "auth")
        compose("run", "--rm", "--no-deps", "migrate", "update")
        login = secrets.token_hex(24)
        compose("exec", "-T", "postgres", "psql", "-Xq", "-v", "ON_ERROR_STOP=1", "-U", "pas_local",
                "-d", "policy_admin", sql=f"CREATE ROLE pas_ui LOGIN PASSWORD '{login}' IN ROLE pas_api;")
        connection = (f"Host=127.0.0.1;Port={env['PAS_VERIFY_PORT']};Database=policy_admin;"
                      f"Username=pas_ui;Password={login}")
        auth = compose("port", "auth", "9099").rsplit(":", 1)[1]
        with api(connection) as base:
            browser = dict(os.environ, PAS_TEST_API=base, PAS_TEST_AUTH=auth, PAS_TEST_PASSWORD=password,
                           PAS_TEST_EDGE=str(int(edge)), DEBUG="", PWDEBUG="0")
            subprocess.run(["node", "tests/browser.mjs"], cwd=ROOT, env=browser, check=True, timeout=240)
    finally:
        compose("down", "--volumes", "--rmi", "local")
