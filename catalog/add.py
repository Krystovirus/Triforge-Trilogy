#!/usr/bin/env python3
"""add.py FILE.tfmod URL: puts a mod, or a new version of it, into index.json (see README.md)."""
import datetime
import hashlib
import json
import pathlib
import sys
import zipfile

if len(sys.argv) != 3 or not sys.argv[2].startswith("https://"):
    sys.exit(__doc__)
data = pathlib.Path(sys.argv[1]).read_bytes()
with zipfile.ZipFile(sys.argv[1]) as z:
    name = next(n for n in z.namelist() if n.split("/")[-1] == "mod.json")
    info = json.loads(z.read(name).decode("utf-8-sig"))
index_file = pathlib.Path(__file__).with_name("index.json")
index = json.loads(index_file.read_text("utf-8"))
now = datetime.datetime.now(datetime.timezone.utc)
mod = next((m for m in index["mods"] if m["id"].lower() == info["id"].lower()), None)
if mod is None:
    mod = {"id": info["id"], "versions": []}
    index["mods"].append(mod)
for key in ("name", "author", "description", "website", "repository", "license", "tags"):
    if info.get(key):
        mod[key] = info[key]
if any(v["version"] == info["version"] for v in mod["versions"]):
    sys.exit(f"{info['id']} {info['version']} is there already: a version is never replaced.")
mod["versions"].insert(0, {
    "version": info["version"], "api": info.get("api"), "dependencies": info.get("dependencies") or [], "url": sys.argv[2],
    "sha256": hashlib.sha256(data).hexdigest(), "size": len(data), "date": now.strftime("%Y-%m-%d"), "changes": info.get("changes") or ""})
index["updated"] = now.strftime("%Y-%m-%dT%H:%M:%SZ")
index_file.write_text(json.dumps(index, ensure_ascii=False, indent=2) + "\n", "utf-8")
print(f"{mod['name']} {info['version']}: added")
