"""Validate tracked engineering assets using Python 3.11+."""

import re
import subprocess
import tomllib
from pathlib import Path
from urllib.parse import unquote, urlsplit


def require(condition, message):
    if not condition:
        raise SystemExit(message)


root = Path.cwd()
files = subprocess.check_output(["git", "ls-files", "-z"]).decode().split("\0")
tracked = {root / name for name in files if name}
team = Path("docs/engineering/team.md").read_text(encoding="utf-8")
config = tomllib.loads(Path(".codex/config.toml").read_text(encoding="utf-8"))
require(config["agents"]["max_threads"] > 0, "Invalid agent concurrency")

roles = {}
for path in Path(".codex/agents").glob("*.toml"):
    role = tomllib.loads(path.read_text(encoding="utf-8"))
    require(role["name"] == path.stem and role["description"].strip(), str(path))
    require(role["developer_instructions"].strip(), f"Missing instructions in {path}")
    roles[path.stem] = role

required = "orchestrator frontend backend database devops tester reviewer".split()
require(set(required) <= roles.keys(), f"Missing roles: {set(required) - roles.keys()}")
require(roles["reviewer"].get("sandbox_mode") == "read-only", "Reviewer must be read-only")

skills = set()
for path in Path(".agents/skills").glob("*/SKILL.md"):
    name = path.parent.name
    text = path.read_text(encoding="utf-8")
    header, sep, body = text.partition("\n---\n")
    require(header.startswith("---\n") and sep and body.strip(), f"Invalid skill: {path}")
    require(f"name: {name}" in header.splitlines(), f"Wrong skill name: {path}")
    require(re.search(r"(?m)^description: +\S", header), f"Missing description: {path}")
    skills.add(name)

documented = set()
for line in team.splitlines():
    if "/SKILL.md" not in line:
        continue
    owner = line.split("|")[1].strip()
    for skill in re.findall(r"\.agents/skills/([^/]+)/SKILL.md", line):
        documented.add(skill)
        if owner != "shared":
            require(skill in roles[owner]["developer_instructions"], f"{owner} missing {skill}")
require(skills == documented and len(skills) >= 24, "Check the team skill inventory")

for page in tracked:
    if page.suffix.lower() != ".md":
        continue
    for link in re.findall(r"\]\(([^)]+)\)", page.read_text(encoding="utf-8")):
        url = urlsplit(link)
        if url.scheme or url.netloc or not url.path:
            continue
        target = (page.parent / unquote(url.path)).resolve()
        require(target in tracked, f"Broken local file link in {page.name}: {link}")

print(f"Validated {len(roles)} roles, {len(skills)} skills and local Markdown file links.")
