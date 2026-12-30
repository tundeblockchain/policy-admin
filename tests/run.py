"""Run the Sprint 1 acceptance suite from a clean checkout."""

import argparse
import os
from pathlib import Path
import shutil
import subprocess
import sys

from stack import journeys

ROOT = Path(__file__).resolve().parents[1]


def run(*args, cwd=ROOT):
    print("Running", *args, flush=True)
    subprocess.run(args, cwd=cwd, check=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--edge", action="store_true", help="Use installed Edge instead of installing Chromium")
    parser.add_argument("--browser-only", action="store_true", help="Reuse installed dependencies and Debug build")
    args = parser.parse_args()
    if not args.browser_only:
        npm = shutil.which("npm.cmd" if os.name == "nt" else "npm")
        if not npm:
            raise SystemExit("npm is required")
        run("dotnet", "build", "backend/PolicyAdmin.slnx", "-warnaserror")
        run("dotnet", "test", "backend/PolicyAdmin.slnx", "--no-build")
        for name in ("database", "backend"):
            run(sys.executable, f"{name}/verify.py")
        for name in ("frontend", "tests"):
            run(npm, "ci", "--prefix", ".", "--no-audit", "--no-fund", cwd=ROOT / name)
        run(npm, "run", "check", cwd=ROOT / "frontend")
        if not args.edge:
            run("node", "tests/node_modules/@playwright/test/cli.js", "install", "chromium")
    journeys(args.edge)


if __name__ == "__main__":
    main()
