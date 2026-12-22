// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Tests.Support;

/// <summary>Scripts in the place of LipGenerator and the decoder beside it, for a <see cref="ShellHost"/>. As the real one does, it works on a copy of the sound
/// in its own folder and ends as if all went well whatever happens. It takes the lip data from the sound, which is what a test wrote there after the header.
/// What each was given is in <c>seen</c>.</summary>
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
            own=$(dirname "$0"); [ -e "$own/FonixData.cdf" ] || exit 0
            cp "$1" "$own/tmp16khz.wav"; printf '%s\n' "$2" >> "$seen/texts-$(basename "$own")"
            for a; do case $a in -OutputFileName:*) out=${a#*:};; -PhonememSourceFile:*) cp "${a#*:}" "$seen/map";; esac; done
            sleep 0.05
            [ ! -s "$own/tmp16khz.wav" ] || cp "$own/tmp16khz.wav" "$out"
            """);
    }
}
