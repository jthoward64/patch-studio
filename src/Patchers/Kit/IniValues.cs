// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Kit;

/// <summary>An INI file's values by section and key, both case-insensitive, as Windows' profile functions read them.</summary>
public sealed class IniValues
{
    private readonly Dictionary<(string Section, string Key), string> _values = [];

    public static IniValues Read(TextReader reader)
    {
        var ini = new IniValues();
        var section = "";
        while (reader.ReadLine() is { } raw)
        {
            var line = raw.Trim();
            if (line is ['[', .., ']'])
            {
                section = line[1..^1].Trim().ToUpperInvariant();
            }
            else if (line is not [';', ..] && line.IndexOf('=', StringComparison.Ordinal) is > 0 and var equals)
            {
                ini._values.TryAdd((section, line[..equals].Trim().ToUpperInvariant()), line[(equals + 1)..].Trim());
            }
        }
        return ini;
    }

    /// <summary>An INI in the data folder; null when there is none.</summary>
    public static IniValues? Open(PatchStudio.Contract.IModlistContext modlist, string path)
    {
        using var stream = modlist.OpenFile(path);
        if (stream is null)
        {
            return null;
        }
        using var reader = new StreamReader(stream);
        return Read(reader);
    }

    public string? Get(string section, string key) => _values.GetValueOrDefault((section.ToUpperInvariant(), key.ToUpperInvariant()));
}
