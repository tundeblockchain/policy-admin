"""Run PAS-15 against a disposable, port-free PostgreSQL cluster."""

import os
from pathlib import Path
import secrets
import subprocess
import time

ROOT = Path(__file__).resolve().parents[1]
PROJECT = "pas15-" + secrets.token_hex(6)
ENV = dict(os.environ, PAS_DB_PASSWORD=secrets.token_hex(20), PAS_DEMO_PASSWORD=secrets.token_hex(20))
COMPOSE = ["docker", "compose", "-p", PROJECT, "-f", "compose.yaml",
           "-f", "database/verify.override.yaml"]
EXEC = COMPOSE + ["exec", "-T", "postgres"]
PSQL = EXEC + ["psql", "-XqAt", "-v", "ON_ERROR_STOP=1", "-U", "pas_local", "-d"]


def run(command, sql=None):
    return subprocess.run(command, cwd=ROOT, env=ENV, check=True, timeout=240, text=True,
                          input=sql, stdout=subprocess.PIPE).stdout.strip()


def query(sql, database="policy_admin"):
    return run(PSQL + [database], sql)


def expect(actual, expected):
    if actual != expected:
        raise RuntimeError(f"Expected {expected!r}, received {actual!r}")


def migrate(*args):
    run(COMPOSE + ["run", "--rm", "--no-deps", "migrate", *args])


def race():
    revision = int(query('SELECT "Revision" FROM pas."Profile" WHERE "UID"=\'pas-staff\''))
    # Hold the first transaction open until PostgreSQL reports the second waiting on it.
    command = PSQL + ["policy_admin"]
    with subprocess.Popen(command, cwd=ROOT, env=ENV, text=True, stdin=subprocess.PIPE) as first:
        try:
            first.stdin.write(f"""
              SET application_name='first_writer';
              BEGIN;
              CALL pas."Profile_u"('first','tester','update','pas-staff',{revision},
                   'First','{{}}','{{}}',NULL);
            """)
            first.stdin.flush()
            wait_for("application_name='first_writer' AND state='idle in transaction'")
            with subprocess.Popen(command, cwd=ROOT, env=ENV, text=True,
                                  stdin=subprocess.PIPE, stderr=subprocess.PIPE) as second:
                try:
                    second.stdin.write(f"""
                      SET application_name='second_writer';
                      CALL pas."Profile_u"('second','tester','update','pas-staff',{revision},
                           'Second','{{}}','{{}}',NULL);
                    """)
                    second.stdin.flush()
                    wait_for("application_name='second_writer' AND cardinality(pg_blocking_pids(pid))>0")
                    first.communicate('COMMIT;', timeout=15)
                    expect(first.returncode, 0)
                    _, error = second.communicate(timeout=15)
                    if not second.returncode or 'Stale revision' not in error:
                        raise RuntimeError(f"Expected a stale writer: {error}")
                finally:
                    if second.poll() is None:
                        second.kill()
        finally:
            if first.poll() is None:
                first.kill()
    expect(query("""SELECT "DisplayName" FROM pas."Profile" WHERE "UID"='pas-staff';
                   SELECT count(*) FROM pas."Profile_A";
                   SELECT count(*) FROM pas."Event" WHERE "RequestID"='second';"""),
           "First\n1\n0")
    print("Two writers: one commit, one stale revision, one archive", flush=True)


def wait_for(predicate):
    deadline = time.monotonic() + 30
    while time.monotonic() < deadline:
        if query(f"SELECT count(*) FROM pg_stat_activity WHERE {predicate}") == "1":
            return
        time.sleep(0.2)
    raise TimeoutError(predicate)


def verify_restore():
    run(EXEC + ["pg_dump", "-U", "pas_local", "-Fc", "-f", "/tmp/profile.dump", "policy_admin"])
    run(EXEC + ["createdb", "-U", "pas_local", "restored"])
    run(EXEC + ["pg_restore", "-U", "pas_local", "--exit-on-error", "-d", "restored", "/tmp/profile.dump"])
    for table in ("Profile", "Profile_A", "Event", "Audit"):
        sql = f'SELECT to_jsonb(t) FROM pas."{table}" t ORDER BY 1'
        expect(query(sql, "restored"), query(sql))
    print("Restore matched current, archive, event and audit data", flush=True)


def main():
    try:
        run(COMPOSE + ["up", "-d", "--wait", "postgres"])
        migrate("update")
        history = "SELECT id, dateexecuted FROM databasechangelog ORDER BY orderexecuted"
        initial = query(history)
        expect(len(initial.splitlines()), 3)
        migrate("update")
        expect(query(history), initial)
        query((ROOT / "database/verify.sql").read_text(encoding="utf-8"))
        print("Repeated migration, profile, role, archive, rollback and replay checks passed", flush=True)
        migrate("rollback-count", "--count=3")
        expect(query("SELECT to_regnamespace('pas') IS NULL"), "t")
        migrate("update")
        race()
        verify_restore()
    finally:
        run(COMPOSE + ["down", "--volumes"])


if __name__ == "__main__":
    main()
