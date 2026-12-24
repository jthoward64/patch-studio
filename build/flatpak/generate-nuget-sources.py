#!/usr/bin/env python3
# SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
# SPDX-License-Identifier: GPL-3.0-only
"""Writes nuget-sources.json, the packages the Flatpak build restores offline.

Packages from any feed other than nuget.org are copied into vendor/ and listed by path. PGPatcher's PGMutagen, which its build
restores on its own, is restored here too. The runtime packs of the SDK's own .NET are left out, as Flathub's SDK brings them.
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
PGMUTAGEN = ROOT / "external/PGPatcher/PGMutagen"
VENDOR = HERE / "vendor"
OUTPUT = HERE / "nuget-sources.json"
NUGET_ORG = "https://api.nuget.org/v3/index.json"
DEST = "nuget-sources"
SDK_PACKS = ("microsoft.netcore.app.runtime.linux-x64/11.", "microsoft.aspnetcore.app.runtime.linux-x64/11.")


def source(sha512_file: Path) -> dict:
    package = sha512_file.parent
    name, version = package.parent.name, package.name
    filename = f"{name}.{version}.nupkg"
    sha512 = base64.b64decode(sha512_file.read_text()).hex()
    feed = json.loads((package / ".nupkg.metadata").read_text())["source"]
    if feed == NUGET_ORG:
        location = {"url": f"https://api.nuget.org/v3-flatcontainer/{name}/{version}/{filename}"}
    else:
        # dotnet pack names a package as its id is cased, and restore in lower case
        vendored = next((p for p in VENDOR.glob("*.nupkg") if p.name.lower() == filename), VENDOR / filename)
        shutil.copyfile(package / filename, vendored)
        location = {"path": f"vendor/{vendored.name}"}
    return {"type": "file", **location, "sha512": sha512, "dest": DEST, "dest-filename": filename}


# restores what `dotnet publish -r linux-x64 --self-contained` needs, runtime packs included
def restore(project: Path, packages: str) -> None:
    subprocess.run(
        ["dotnet", "restore", str(project), "-r", "linux-x64", "-p:SelfContained=true", "--packages", packages],
        check=True,
        env={**os.environ, "MSBUILDDISABLENODEREUSE": "1", "DOTNET_CLI_TELEMETRY_OPTOUT": "1"},
    )


# its project as PGPatcher's CMake writes it, in a folder of its own beside the original
def restore_pgmutagen(packages: str) -> None:
    with tempfile.TemporaryDirectory(dir=PGMUTAGEN) as folder:
        template = (PGMUTAGEN / "PGMutagen.csproj.in").read_text()
        for name, value in {"PGMUTAGEN_RID": "linux-x64", "PGMUTAGEN_DNNE_LINKER_FLAGS": "", "PGMUTAGENNE_NUGET_DIR": packages,
                            "PGMUTAGENNE_OBJ_DIR": f"{folder}/obj", "PGMUTAGENNE_BIN_DIR": f"{folder}/bin"}.items():
            template = template.replace(f"@{name}@", value)
        project = Path(folder) / "PGMutagen.csproj"
        project.write_text(template)
        restore(project, packages)


def main() -> None:
    work = ROOT / "artifacts"
    work.mkdir(exist_ok=True)
    VENDOR.mkdir(exist_ok=True)
    with tempfile.TemporaryDirectory(dir=work) as packages:
        restore(APP, packages)
        restore_pgmutagen(packages)
        sources = sorted((source(f) for f in Path(packages).glob("*/*/*.nupkg.sha512")
                          if not f.parent.relative_to(packages).as_posix().startswith(SDK_PACKS)),
                         key=lambda s: s["dest-filename"])
    # only now, as the restore reads vendor/ as a feed
    used = {s["path"].lower() for s in sources if "path" in s}
    for package in VENDOR.glob("*.nupkg"):
        if f"vendor/{package.name}".lower() not in used:
            package.unlink()
    OUTPUT.write_text(json.dumps(sources, indent=4) + "\n")


if __name__ == "__main__":
    main()
