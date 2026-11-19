#!/bin/sh
# SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
# SPDX-License-Identifier: GPL-3.0-only
# Builds the Flatpak into artifacts/flatpak; arguments go to flatpak-builder, e.g. --install
set -eu
here="$(cd "$(dirname "$0")" && pwd)"
if [ -f /.flatpak-info ]; then
    exec flatpak-spawn --host "$here/build.sh" "$@"
fi
out="$here/../../artifacts/flatpak"
mkdir -p "$out"
exec flatpak-builder --user --install-deps-from=flathub --force-clean --state-dir="$out/state" --repo="$out/repo" \
    "$@" "$out/build" "$here/dev.jthoward.PatchStudio.yml"
