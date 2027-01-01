// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Tests.Support;

/// <summary>Scripts in the place of TexGen and DynDOLOD, which tell of their windows as the helper would, for a <see cref="ShellHost"/>. Files beside their
/// folder change what they do: <c>ask</c> has TexGen ask something first, <c>die</c> has DynDOLOD end early, <c>saved.ini</c> is what the user saves in
/// DynDOLOD's own windows, and <c>close</c> has the user close it without a run, and <c>summary</c> has DynDOLOD write its Summary. What they saw is in <c>seen</c>.
/// TexGen says its data folder and a line with an escaped tab in its log.</summary>
public static class FakeDynDolod
{
    private const string Common = """
        cd "$(dirname "$0")"; presets="Edit Scripts/DynDOLOD/Presets"; mkdir -p Logs
        for a; do case $a in -d:*) data=${a#-d:};; -m:*) ini=${a#-m:};; -p:*) plugins=${a#-p:};; esac; done
        window() { [ -z "$PRESSED" ] || printf 'window\t%s\t%s\t1\t%s\n' "$1" "$1" "$1"; }
        label() { [ -z "$PRESSED" ] || printf 'control\tl\tTLabel\t1\t%s\n' "$1"; }
        button() { [ -z "$PRESSED" ] || printf 'control\t%s\tTButton\t1\t%s\n' "$1" "$1"; }
        wait() { [ -n "$PRESSED" ] || return 0; echo shown; read -r _ pressed; echo "$pressed" >> "$seen/presses"; }
        ended() { [ -z "$PRESSED" ] || printf 'ended\t0\n'; exit 0; }
        say() { [ -z "$PRESSED" ] || printf 'log\t%s\n' "$1"; }

        """;

    /// <summary>Writes them under <c>apps/DynDOLOD</c>.</summary>
    /// <returns>DynDOLOD's program.</returns>
    public static string Write(TempTree tree)
    {
        var seen = $"world='{tree.Root}'; seen='{tree.Dir("seen")}'\n";
        tree.File("apps/DynDOLOD/Edit Scripts/DynDOLOD/Configs/DynDOLOD_SSE_worldspace_ignore.txt", "// not offered\nSkyrim.esm;0001;TestWorld\n");
        tree.File("apps/DynDOLOD/TexGenx64.exe", seen + Common + """
            cat "$plugins" > "$seen/plugins"; cat "$presets/DynDOLOD_SSE_TexGen.ini" > "$seen/texgen.ini"; (cd "$data" && find . -type f) > "$seen/texgen-files"
            say "[00:00] Using Data Path: $(printf '%s' "$data" | sed 's/\\/&&/g')"; say '[00:01] \tCreating rock'
            window TfrmTexGen; button Start; wait
            if [ -e "$world/ask" ]; then
              window TForm; label 'Old <b>textures</b> found'; button '&Ignore'; button 'Exit TexGen'; wait
              [ "$pressed" = '&Ignore' ] || ended
            fi
            cat "$data/meshes/architecture/wall.nif" "$data/textures/farm/wall.dds" "$data/scripts/a.pex" > "$seen/models" 2> /dev/null
            mkdir -p TexGen_Output/textures/lod; echo "$(cat "$data/meshes/lod/rock.nif") texture" > TexGen_Output/textures/lod/rock.dds
            window TfrmMain; window TMessageForm; label done; button 'Exit TexGen'; button 'Zip and Exit'; wait
            echo '[00:01] Error: odd rock' > Logs/TexGen_SSE_log.txt; echo '[00:02] [1F] [DoTexGen] TexGen completed successfully' > Logs/TexGen_SSE_Debug_log.txt
            ended
            """);
        return tree.File("apps/DynDOLOD/DynDOLODx64.exe", seen + Common + """
            cat "$presets/DynDOLOD_SSE_Default.ini" > "$seen/preset.ini"; (cd "$data" && find . -type f) > "$seen/files"
            window TfrmDynDOLOD; button 'Advanced >>>'; wait
            [ -e "$world/die" ] && { echo '[00:01] Error: no large references' > Logs/DynDOLOD_SSE_log.txt; ended; }
            while [ -n "$PRESSED" ] && [ "$pressed" != OK ]; do window TfrmDynDOLODAdvanced; for b in Low Medium High OK; do button $b; done; wait; done
            [ -e "$world/saved.ini" ] && { sleep 0.02; cp "$world/saved.ini" "$presets/DynDOLOD_SSE_Preset.ini"; }
            [ -e "$world/close" ] && ended
            mkdir -p DynDOLOD_Output/meshes/terrain; echo "$(cat "$data/textures/lod/rock.dds") in detail" > DynDOLOD_Output/meshes/terrain/rock.bto; echo plugin > DynDOLOD_Output/DynDOLOD.esp
            window TMessageForm; label done; button 'Save and Exit'; button 'Zip and Exit'; wait
            [ -e "$world/summary" ] && { mkdir -p Summary; echo index > Summary/DynDOLOD_Index.html; echo links > Summary/DynDOLOD_Summary_Links.html; }
            echo '[00:02] DynDOLOD plugins generated successfully' > Logs/DynDOLOD_SSE_log.txt
            ended
            """);
    }

    /// <summary>Writes DynDOLOD's preset, as a user saved it.</summary>
    public static void Preset(TempTree tree, string contents) => tree.File("apps/DynDOLOD/Edit Scripts/DynDOLOD/Presets/DynDOLOD_SSE_Preset.ini", contents);
}
