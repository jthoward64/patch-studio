#!/bin/sh
# SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
# SPDX-License-Identifier: GPL-3.0-only
# Builds artifacts/PatchStudio-x86_64.AppImage; needs mise for appimagetool
set -eu
root="$(cd "$(dirname "$0")/.." && pwd)"
appdir="$root/artifacts/appimage/AppDir"
rm -rf "$appdir"
dotnet publish "$root/src/PatchStudio.App" -c Release -r linux-x64 --self-contained -p:PublishTrimmed=false -o "$appdir/usr/lib/patchstudio"
cp "$root/build/linux/AppRun" "$appdir/AppRun"
cp "$root/build/linux/PatchStudio.desktop" "$root/build/linux/patchstudio.svg" "$appdir/"
APPIMAGE_EXTRACT_AND_RUN=1 ARCH=x86_64 mise x github:AppImage/appimagetool@1.9.1 -- appimagetool.AppImage --no-appstream "$appdir" "$root/artifacts/PatchStudio-x86_64.AppImage"
