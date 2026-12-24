// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Tests.Support;

/// <summary>Scripts in the place of LipGenerator and the decoder beside it, for a <see cref="ShellHost"/>. As the real one does, it works on a copy of the sound
/// in the folder it runs in and ends as if all went well whatever happens. It takes the lip data from the sound, which is what a test wrote there after the header.
/// What each was given is in <c>seen</c>; a file
/// <c>crash</c> there has the first run fail with half its work done, and every run for the line that a file <c>broken</c> there holds fails.</summary>
public static class FakeLipGenerator
{
    /// <summary>Writes it into a folder.</summary>
    /// <param name="tree">Where.</param>
    /// <param name="folder">The folder, in the tree.</param>
    /// <returns>The program.</returns>
    public static string Write(TempTree tree, string folder = "apps/LipGenerator")
    {
        var seen = tree.Dir("seen");
        _ = tree.File($"{folder}/FonixData.cdf", "speech");
        _ = tree.File($"{folder}/ffmpeg.exe", $"seen='{seen}'\n" + """
            while [ $# -gt 1 ]; do case $1 in -i) in=$2;; -af) echo "$2" >> "$seen/filters";; esac; shift; done
            tail -c +45 "$in" > "$1"
            """);
        return tree.File($"{folder}/LipGenerator.exe", $"seen='{seen}'\n" + """
            [ -e "$(dirname "$0")/FonixData.cdf" ] || exit 0
            cp "$1" tmp16khz.wav; printf '%s\n' "$2" >> "$seen/texts"
            for a; do case $a in -OutputFileName:*) out=${a#*:};; -PhonememSourceFile:*) cp "${a#*:}" "$seen/map";; esac; done
            [ ! -e "$seen/broken" ] || [ "$(cat "$seen/broken")" != "$2" ] || exit 1
            sleep 0.05
            [ ! -s tmp16khz.wav ] || cp tmp16khz.wav "$out"
            ! mv "$seen/crash" "$seen/crashed" 2>/dev/null || { head -c 40 tmp16khz.wav > "$out"; exit 1; }
            """);
    }
}
