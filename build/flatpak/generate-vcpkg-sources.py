#!/usr/bin/env python3
# SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
# SPDX-License-Identifier: GPL-3.0-only
"""Writes vcpkg-sources.json, what the Flatpak build needs to install PGPatcher's vcpkg ports offline.

vcpkg is checked out at the newest baseline PGPatcher's registries name, which holds the others in its history, and every
file its ports download goes into vcpkg's asset cache by checksum. Needs network, git and a C++ compiler.
"""
import hashlib
import json
import os
import re
import subprocess
import tempfile
import urllib.request
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
PGPATCHER = ROOT / "external/PGPatcher"
OUTPUT = HERE / "vcpkg-sources.json"
VCPKG = "https://github.com/microsoft/vcpkg"
TRIPLET = "x64-linux"
ASSETS = "vcpkg-assets"
TRIED = re.compile(r"Trying to download \S+ using asset cache \S+/([0-9a-f]{128})$")
ORIGIN = re.compile(r"trying authoritative source (\S+)$")


def run(*args: str, **kwargs) -> subprocess.CompletedProcess:
    return subprocess.run(args, check=True, **kwargs)


def baseline(checkout: Path) -> str:
    config = json.loads((PGPATCHER / "vcpkg-configuration.json").read_text())
    registries = [config["default-registry"], *config.get("registries", [])]
    commits = {r["baseline"] for r in registries if r.get("kind") == "git" and r["repository"] == VCPKG}
    newest = max(commits, key=lambda c: int(run("git", "-C", str(checkout), "log", "-1", "--format=%ct", c, capture_output=True, text=True).stdout))
    for commit in commits:
        run("git", "-C", str(checkout), "merge-base", "--is-ancestor", commit, newest)
    return newest


def tool(checkout: Path) -> dict:
    metadata = dict(line.split("=", 1) for line in (checkout / "scripts/vcpkg-tool-metadata.txt").read_text().split())
    url = f"https://github.com/microsoft/vcpkg-tool/releases/download/{metadata['VCPKG_TOOL_RELEASE_TAG']}/vcpkg-glibc"
    return {"type": "file", "url": url, "sha512": metadata["VCPKG_GLIBC_SHA"], "dest": "vcpkg", "dest-filename": "vcpkg"}


def downloads(log: str) -> list[dict]:
    found, sha512 = {}, None
    for line in log.splitlines():
        if tried := TRIED.search(line):
            sha512 = tried.group(1)
        elif (origin := ORIGIN.search(line)) and sha512:
            found[sha512] = {"type": "file", "url": origin.group(1), "sha512": sha512, "dest": ASSETS, "dest-filename": sha512}
            sha512 = None
    return sorted(found.values(), key=lambda s: s["url"])


def main() -> None:
    work = ROOT / "artifacts"
    work.mkdir(exist_ok=True)
    with tempfile.TemporaryDirectory(dir=work) as temp:
        temp = Path(temp)
        checkout = temp / "vcpkg"
        local = os.environ.get("VCPKG_ROOT")
        run("git", "clone", "-q", "--no-checkout", local if local and (Path(local) / ".git").exists() else VCPKG, str(checkout))
        commit = baseline(checkout)
        run("git", "-C", str(checkout), "checkout", "-q", commit)
        binary = tool(checkout)
        with urllib.request.urlopen(binary["url"]) as response:
            data = response.read()
        if hashlib.sha512(data).hexdigest() != binary["sha512"]:
            raise SystemExit(f"{binary['url']} does not match its checksum")
        (checkout / "vcpkg").write_bytes(data)
        (checkout / "vcpkg").chmod(0o755)
        # as the Flatpak runs it, so the same files are downloaded
        env = {
            **os.environ,
            "VCPKG_ROOT": str(checkout),
            "VCPKG_DOWNLOADS": str(temp / "downloads"),
            "X_VCPKG_REGISTRIES_CACHE": str(temp / "registries"),
            "X_VCPKG_ASSET_SOURCES": f"x-azurl,file://{temp / 'assets'},,readwrite",
            "VCPKG_BINARY_SOURCES": "clear",
            "VCPKG_FORCE_SYSTEM_BINARIES": "1",
            "VCPKG_DISABLE_METRICS": "1",
        }
        for folder in ("downloads", "registries", "assets"):
            (temp / folder).mkdir()
        done = subprocess.run(
            [str(checkout / "vcpkg"), "install", "--triplet", TRIPLET, f"--x-install-root={temp / 'installed'}"],
            cwd=PGPATCHER, env=env, capture_output=True, text=True)
        (work / "vcpkg-sources.log").write_text(done.stdout + done.stderr)
        if done.returncode != 0:
            raise SystemExit(f"vcpkg install failed; see {work / 'vcpkg-sources.log'}")
        assets = downloads(done.stdout + done.stderr)
    checkout_source = {"type": "git", "url": f"{VCPKG}.git", "commit": commit, "dest": "vcpkg", "disable-shallow-clone": True}
    OUTPUT.write_text(json.dumps([checkout_source, binary, *assets], indent=4) + "\n")


if __name__ == "__main__":
    main()
