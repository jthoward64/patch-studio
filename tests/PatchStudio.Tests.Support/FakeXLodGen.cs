// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Tests.Support;

/// <summary>A script in the place of xLODGen, which offers the worlds Tamriel, chosen at its start, and Other, for a <see cref="ShellHost"/>. Files beside its
/// folder change what it does: <c>crash</c> has it end without being done, <c>wrong</c> has it make a world nobody asked for, and <c>saved.ini</c> is what the
/// user sets in its own window, where it makes both worlds. What it saw is in <c>seen</c>.</summary>
public static class FakeXLodGen
{
    /// <summary>Writes it under <c>apps/xLODGen</c>.</summary>
    /// <returns>The program.</returns>
    public static string Write(TempTree tree) => tree.File("apps/xLODGen/xLODGenx64.exe", $"world='{tree.Root}'; seen='{tree.Dir("seen")}'\n" + """
        cd "$(dirname "$0")"
        for a; do case $a in -d:*) data=${a#-d:};; -m:*) ini=${a#-m:};; -o:*) out=${a#-o:};; -t:*) echo temp > "$seen/temp";; esac; done
        show() { [ -z "$PRESSED" ] || printf "$@"; }
        wait() { [ -n "$PRESSED" ] || return 0; echo shown; read -r what pressed; echo "$what $pressed" | tr '\t' ' ' >> "$seen/terrain-presses"; }
        cat "$ini/plugins.sseviewsettings" > "$seen/terrain.ini"; (cd "$data" && find . -type f) > "$seen/terrain-files"
        tamriel=1; other=
        while [ -n "$PRESSED" ]; do
          show 'window\tw\tTfrmLODGen\t1\tLODGen Options\ncontrol\tl\tTCheckListBox\t1\tTamriel "Skyrim" [WRLD:0000003C]\\nOther "Else" [WRLD:00000001]\n'
          show 'control\tCancel\tTButton\t1\tCancel\ncontrol\tGenerate\tTButton\t1\tGenerate\n'; wait
          case $pressed in
            *0) [ -n "$tamriel" ] && tamriel= || tamriel=1;;
            *1) [ -n "$other" ] && other= || other=1;;
            *) break;;
          esac
        done
        log=SSELODGen_log.txt; echo '[00:00] starting' > $log
        [ -n "$PRESSED" ] || { cp "$world/saved.ini" "$ini/plugins.sseviewsettings" 2>/dev/null || exit 0; other=1; }
        [ ! -e "$world/wrong" ] || other=1
        for w in ${tamriel:+Tamriel} ${other:+Other}; do
          show 'window\tm\tTfrmMain\t1\t[Generating LOD] [%s Default] Running LODGen\nshown\n' $w
          echo "[00:01] [$w] Generating Terrain LOD" >> $log
          mkdir -p "$out/meshes/terrain/$w"; echo "$(cat "$data/textures/landscape/dirt.dds") of $w" > "$out/meshes/terrain/$w/$w.4.0.0.btr"
        done
        show 'window\tm\tTfrmMain\t1\tSSELODGen 4.1.5\n'; wait
        echo '[00:02] <Error: odd dirt>' >> $log
        [ -e "$world/crash" ] || echo '[00:03] LOD generation done.' >> $log
        show 'ended\t0\n'
        """);
}
