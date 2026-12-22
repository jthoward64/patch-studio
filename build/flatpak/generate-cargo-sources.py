#!/usr/bin/env python3
# SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
# SPDX-License-Identifier: GPL-3.0-only
"""Writes cargo-sources.json, the crates the Flatpak build compiles previsibine from offline, and the notices of those
compiled into it, build/notices/crates/previsibine crates.txt.

The sources come from Flathub's flatpak-cargo-generator, the notices from cargo-about. Needs network, uv, mise and cargo.
"""
import hashlib
import subprocess
import tempfile
import urllib.request
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
PREVISIBINE = ROOT / "external/previsibine-generator"
OUTPUT = HERE / "cargo-sources.json"
NOTICES = ROOT / "build/notices/crates/previsibine crates.txt"
GENERATOR = "https://raw.githubusercontent.com/flatpak/flatpak-builder-tools/41c20aa10819cdb2a4f3ca171758a96d1955c018/cargo/flatpak-cargo-generator.py"
GENERATOR_SHA256 = "0a2db6be87d75910facef28ab46d4d6460802e8419ab850d0caa6a364d26b380"
CARGO_ABOUT = "github:EmbarkStudios/cargo-about@0.9.3"


def run(*args: str, **kwargs) -> subprocess.CompletedProcess:
    return subprocess.run(args, check=True, **kwargs)


def main() -> None:
    with tempfile.TemporaryDirectory() as temp:
        generator = Path(temp) / "flatpak-cargo-generator.py"
        with urllib.request.urlopen(GENERATOR) as response:
            generator.write_bytes(response.read())
        if hashlib.sha256(generator.read_bytes()).hexdigest() != GENERATOR_SHA256:
            raise SystemExit(f"{GENERATOR} is not the pinned script")
        run("uv", "run", "--no-project", "--with", "aiohttp", "--with", "tomlkit", "python", "-I", str(generator),
            str(PREVISIBINE / "Cargo.lock"), "-o", str(OUTPUT))
    NOTICES.parent.mkdir(parents=True, exist_ok=True)
    run("mise", "exec", CARGO_ABOUT, "--", "cargo", "about", "generate", "--locked", "-m", "crates/previsibine-ffi/Cargo.toml",
        "-c", str(HERE / "cargo-about.toml"), str(HERE / "cargo-about.hbs"), "-o", str(NOTICES), cwd=PREVISIBINE)


if __name__ == "__main__":
    main()
