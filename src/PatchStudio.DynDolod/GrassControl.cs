// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Ini;

namespace PatchStudio.DynDolod;

/// <summary>What No Grass In Objects' settings say of making a grass cache.</summary>
internal sealed class GrassControl
{
    /// <summary>The file, in the data folder.</summary>
    public const string FileName = "SKSE/Plugins/GrassControl.ini";

    private const string Section = "GrassConfig";
    private const string OnlyWorlds = "Only-pregenerate-world-spaces";

    private readonly IReadOnlyList<string> _lines;
    private readonly Dictionary<string, string> _values = [with(StringComparer.OrdinalIgnoreCase)];

    /// <param name="lines">The file's lines; none when there is no file.</param>
    public GrassControl(IReadOnlyList<string> lines)
    {
        _lines = lines;
        new IniReader<string>("", n => n, v => v.Trim()).Read(lines, _values);
    }

    /// <summary>Whether grass inside objects is left out.</summary>
    public bool Rejects => _values.GetValueOrDefault("RayCastConfig/Ray-cast-enabled")?.ToUpperInvariant() is not (['F' or 'N' or '0', ..] or ['O', 'F', ..]);

    /// <summary>Those of the worlds it has a cache made for.</summary>
    public IReadOnlyList<string> Of(IEnumerable<string> worlds)
    {
        var (only, skipped) = (Names(OnlyWorlds), Names("Skip-pregenerate-world-spaces"));
        return [.. worlds.Where(w => only.Count > 0 ? only.Contains(w) : !skipped.Contains(w))];
    }

    /// <summary>The file's lines with only these worlds asked for.</summary>
    public IEnumerable<string> For(IEnumerable<string> worlds)
    {
        var asked = $"{OnlyWorlds} = {string.Join(';', worlds)}";
        var kept = _lines.Where(l => !l.Split('=')[0].Trim().Equals(OnlyWorlds, StringComparison.OrdinalIgnoreCase)).ToList();
        var header = kept.FindIndex(l => l.Trim().StartsWith($"[{Section}]", StringComparison.OrdinalIgnoreCase));
        return header < 0 ? [.. kept, $"[{Section}]", asked] : [.. kept.Take(header + 1), asked, .. kept.Skip(header + 1)];
    }

    private HashSet<string> Names(string key) =>
        [with(StringComparer.OrdinalIgnoreCase), .. (_values.GetValueOrDefault($"{Section}/{key}") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)];
}
