// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Tests.Support;

/// <summary>A script in the place of FasterNGIO, which makes one cell of each of Tamriel and Other that <c>GrassControl.ini</c> asks for, and finds the cell
/// 1, 1 of them and of City without grass. Files beside its folder change what it does: <c>crash</c> has it give up halfway. What it saw is in <c>seen</c>.</summary>
public static class FakeFasterNgio
{
    /// <summary>Writes it under <c>apps/FasterNGIO</c>, not marked as a program, with what starts it on Windows.</summary>
    /// <returns>The program.</returns>
    public static string Write(TempTree tree) => OperatingSystem.IsWindows() ? Sh.Runnable(Script(tree)) : Script(tree);

    private static string Script(TempTree tree) => tree.File("apps/FasterNGIO/FasterNGIO", $"#!/bin/sh\nworld='{tree.Root}'; seen='{tree.Dir("seen")}'\n" + """
        echo "$@" | sed 's/--data .* --world/--world/' > "$seen/grass-arguments"
        while [ $# -gt 0 ]; do case $1 in --data) data=$2;; --plugins) plugins=$2;; --out) out=$2;; --game-ini-dir) ini=$2;; esac; shift; done
        cat "$plugins" > "$seen/grass-plugins"; ls "$ini" > "$seen/grass-ini"
        control="$data/SKSE/Plugins/GrassControl.ini"
        cat "$control" > "$seen/GrassControl.ini" 2>/dev/null
        only=$(sed -n 's/^Only-pregenerate-world-spaces *= *//p' "$control" 2>/dev/null | tr -d '\r')
        ls "$data/meshes/landscape/grass" > /dev/null 2>&1
        echo '[2026-12-17 10:00:00.000] [info] 2 worldspace(s) with LAND records'
        mkdir -p "$out" && cd "$out" || exit 1
        ls > /dev/null
        rm -f ./Cityx0001y0001.cgid
        for w in Tamriel Other; do
          case ";$only;" in ";;"|*";$w;"*) ;; *) continue;; esac
          echo "[2026-12-17 10:00:01.000] [info] world $w (0000003C): 2 cell(s) -> $out"
          sleep 0.6
          echo "$(cat "$data/meshes/landscape/grass/grass.nif") of $w" > "./$w.tmp"
          mv -f "./$w.tmp" "./${w}x0000y0000.cgid"
          rm -f "./${w}x0001y0001.cgid"
          if [ -e "$world/crash" ]; then echo '[2026-12-17 10:00:02.000] [error] no memory left'; exit 1; fi
        done
        echo '[2026-12-17 10:00:02.000] [warning] odd grass'
        echo '[2026-12-17 10:00:03.000] [info] wrote 2 file(s), skipped 0, empty 2, failed 0'
        """);
}
