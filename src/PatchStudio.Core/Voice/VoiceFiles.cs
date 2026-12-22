// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Voice;

/// <summary>The voice files a modlist gives, by the plugin and voice type folders they are in.</summary>
internal sealed class VoiceFiles
{
    // <folder>/<plugin>/<voice type>/<name>
    private const int Depth = 5;

    private readonly HashSet<string> _files = [with(StringComparer.OrdinalIgnoreCase)];
    private readonly HashSet<string> _named = [with(StringComparer.OrdinalIgnoreCase)];
    private readonly Dictionary<string, string> _numbered = [with(StringComparer.OrdinalIgnoreCase)];

    /// <param name="paths">Sound files under the voice folder, relative to the data folder.</param>
    public VoiceFiles(IEnumerable<string> paths)
    {
        foreach (var path in paths)
        {
            var parts = path.Split('/');
            if (parts.Length != Depth)
            {
                continue;
            }
            var (plugin, name) = (parts[^3], Path.GetFileNameWithoutExtension(parts[^1]));
            _ = _files.Add($"{plugin}/{parts[^2]}/{name}");
            _ = _named.Add($"{plugin}/{name}");
            var numbered = $"{plugin}/{Numbered(name)}";
            if (!_numbered.TryGetValue(numbered, out var other) || string.CompareOrdinal(path, other) < 0)
            {
                _numbered[numbered] = path;
            }
        }
    }

    public bool Has(ModKey plugin, string voiceType, string name) => _files.Contains($"{plugin.FileName}/{voiceType}/{name}");

    /// <summary>Whether any voice type of the plugin has a file of the name.</summary>
    public bool Named(ModKey plugin, string name) => _named.Contains($"{plugin.FileName}/{name}");

    /// <summary>A file of the plugin for the record and line number, whatever the rest of its name.</summary>
    public string? OtherName(FormKey record, int line) => _numbered.GetValueOrDefault($"{record.ModKey.FileName}/{record.ID:X8}_{line}");

    // most names end in the record's ID and the line's number
    private static string Numbered(string name)
    {
        var number = name.AsSpan().LastIndexOf('_');
        return number <= 0 ? name : name[(name.AsSpan(0, number).LastIndexOf('_') + 1)..];
    }
}
