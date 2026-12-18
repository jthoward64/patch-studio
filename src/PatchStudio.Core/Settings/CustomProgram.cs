// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Security.Cryptography;

namespace PatchStudio.Core.Settings;

/// <summary>A program the user added, to make files or records with.</summary>
/// <param name="Name">What the user calls it.</param>
/// <param name="Path">Its file.</param>
/// <param name="Arguments">What it is started with, as on a command line, where the names of <see cref="Places"/> stand for folders and files of a run.</param>
/// <param name="WaitForDone">Whether its run goes on once it ends, until the user says they are done, for one that hands its work to another program as
/// Explorer does.</param>
public sealed record CustomProgram(string Name, string Path, string Arguments, bool WaitForDone = false)
{
    /// <summary>What can stand in the arguments: the data folder, an empty folder to write into, <c>plugins.txt</c>, the folder of the game's INI files.</summary>
    public static IReadOnlyList<string> Places { get; } = ["{data}", "{output}", "{plugins}", "{ini}"];

    /// <summary>Whether it is one for Windows.</summary>
    public bool ForWindows => System.IO.Path.GetExtension(Path).Equals(".exe", StringComparison.OrdinalIgnoreCase);

    /// <summary>Tells it from any other version of it; null when it is gone.</summary>
    public string? Version()
    {
        if (!File.Exists(Path))
        {
            return null;
        }
        using var content = File.OpenRead(Path);
        return Convert.ToHexStringLower(SHA256.HashData(content))[..16];
    }

    /// <summary>The arguments one by one, taken apart at spaces outside double quotes.</summary>
    /// <param name="places">What each of <see cref="Places"/> is.</param>
    public IReadOnlyList<string> Split(IReadOnlyDictionary<string, string> places)
    {
        ArgumentNullException.ThrowIfNull(places);
        var (all, one, quoted, any) = (new List<string>(), new System.Text.StringBuilder(), false, false);
        foreach (var letter in Arguments)
        {
            if (letter == '"')
            {
                (quoted, any) = (!quoted, true);
            }
            else if (char.IsWhiteSpace(letter) && !quoted)
            {
                End();
            }
            else
            {
                one.Append(letter);
            }
        }
        End();
        return all;

        void End()
        {
            if (one.Length > 0 || any)
            {
                // a place can hold spaces, so they are filled in last
                all.Add(places.Aggregate(one.ToString(), (text, place) => text.Replace(place.Key, place.Value, StringComparison.OrdinalIgnoreCase)));
            }
            one.Clear();
            any = false;
        }
    }
}
