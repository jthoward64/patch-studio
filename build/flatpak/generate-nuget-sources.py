#!/usr/bin/env python3
# SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
# SPDX-License-Identifier: GPL-3.0-only
"""Writes nuget-sources.json, the packages the Flatpak build restores offline.

Packages from any feed other than nuget.org are copied into vendor/ and listed by path.
"""
import base64
import json
import os
import shutil
import subprocess
import tempfile
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
APP = ROOT / "src/PatchStudio.App/PatchStudio.App.csproj"
VENDOR = HERE / "vendor"
OUTPUT = HERE / "nuget-sources.json"
NUGET_ORG = "https://api.nuget.org/v3/index.json"
DEST = "nuget-sources"


def source(sha512_file: Path) -> dict:
    package = sha512_file.parent
    name, version = package.parent.name, package.name
    filename = f"{name}.{version}.nupkg"
    sha512 = base64.b64decode(sha512_file.read_text()).hex()
    feed = json.loads((package / ".nupkg.metadata").read_text())["source"]
    if feed == NUGET_ORG:
        location = {"url": f"https://api.nuget.org/v3-flatcontainer/{name}/{version}/{filename}"}
    else:
        shutil.copyfile(package / filename, VENDOR / filename)
        location = {"path": f"vendor/{filename}"}
    return {"type": "file", **location, "sha512": sha512, "dest": DEST, "dest-filename": filename}


def main() -> None:
    work = ROOT / "artifacts"
    work.mkdir(exist_ok=True)
    VENDOR.mkdir(exist_ok=True)
    # restores what `dotnet publish -r linux-x64 --self-contained` needs, runtime packs included
    with tempfile.TemporaryDirectory(dir=work) as packages:
        subprocess.run(
            ["dotnet", "restore", str(APP), "-r", "linux-x64", "-p:SelfContained=true", "--packages", packages],
            check=True,
            env={**os.environ, "MSBUILDDISABLENODEREUSE": "1", "DOTNET_CLI_TELEMETRY_OPTOUT": "1"},
        )
        sources = sorted((source(f) for f in Path(packages).glob("*/*/*.nupkg.sha512")),
                         key=lambda s: s["dest-filename"])
    # only now, as the restore reads vendor/ as a feed
    used = {s["path"] for s in sources if "path" in s}
    for package in VENDOR.glob("*.nupkg"):
        if f"vendor/{package.name}" not in used:
            package.unlink()
    OUTPUT.write_text(json.dumps(sources, indent=4) + "\n")


if __name__ == "__main__":
    main()
