#!/bin/sh
# SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
# SPDX-License-Identifier: GPL-3.0-only

# Writes the generated half of the patcher pages: manual/patchers.sh
set -eu

here=$(dirname "$(realpath "$0")")
dotnet build "$here/Shots/Shots.csproj" --verbosity quiet
MANUAL="$here" dotnet "$here/Shots/bin/Debug/net11.0/PatchStudio.Manual.Shots.dll" --patchers "$here/patchers/generated"
