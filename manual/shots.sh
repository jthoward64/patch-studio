#!/bin/sh
# SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
# SPDX-License-Identifier: GPL-3.0-only

# Takes the manual's screenshots in a virtual compositor: manual/shots.sh FOLDER [SHOT...]
set -eu

here=$(dirname "$(realpath "$0")")
shots=$here/Shots/bin/Debug/net11.0/PatchStudio.Manual.Shots.dll

if [ "${1-}" = --inside ]; then
    shift
    kwin_wayland --virtual --width 1920 --height 1080 --no-lockscreen --no-global-shortcuts --no-kactivities --socket "$WAYLAND_DISPLAY" &
    tries=0
    until [ -S "$XDG_RUNTIME_DIR/$WAYLAND_DISPLAY" ]; do
        tries=$((tries + 1))
        [ "$tries" -lt 100 ] || { echo "kwin_wayland did not start" >&2; exit 1; }
        sleep 0.1
    done
    dotnet "$shots" "$@"
    exit
fi

[ $# -gt 0 ] || { echo "usage: $0 FOLDER [SHOT...]" >&2; exit 2; }
for game in "skyrimse:Skyrim.esm" "fallout4:Fallout4.esm"; do
    [ -e "$here/games/${game%%:*}/${game#*:}" ] || {
        echo "the shots need the game: ln -s '/path/to/its/Data' '$here/games/${game%%:*}', the folder holding ${game#*:}" >&2
        exit 1
    }
done
folder=$(realpath -m "$1")
shift
dotnet build "$here/Shots/Shots.csproj" --verbosity quiet

state=$(mktemp -d)
trap 'rm -rf "$state"' EXIT
# the document portal mounts itself in the runtime folder, and would take over the host's in a shared one
mkdir -m 700 "$state/run"

# a service, since systemd ends whatever is left in it, bus activated processes included, once the shots are done
systemd-run --user --wait --pipe --collect --quiet \
    --setenv=PATH --setenv=HOME --setenv=LANG=en_US.UTF-8 \
    --setenv=TMPDIR="$state" --setenv=XDG_RUNTIME_DIR="$state/run" --setenv=XDG_CONFIG_HOME="$state/config" --setenv=XDG_CACHE_HOME="$state/cache" \
    --setenv=XDG_DATA_HOME="$state/data" --setenv=XDG_STATE_HOME="$state/state" \
    --setenv=MANUAL="$here" --setenv=WAYLAND_DISPLAY=wayland-shots --property=UnsetEnvironment=DISPLAY --property=OOMScoreAdjust=1000 \
    dbus-run-session -- "$here/shots.sh" --inside "$folder" "$@"
