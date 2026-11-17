// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Ini;

namespace PatchStudio.Core.GameSetup.Games;

/// <summary>The game's INI settings, read from several files where a later file overrides an earlier one.</summary>
internal sealed class BethesdaIni
{
    private static readonly IniReader<string> Reader = new("", name => name, value => value.Trim());

    private readonly Dictionary<string, string> _values = [with(StringComparer.OrdinalIgnoreCase)];

    /// <param name="files">Lowest priority first; missing files are skipped.</param>
    public static BethesdaIni Load(IEnumerable<string> files)
    {
        var ini = new BethesdaIni();
        foreach (var file in files.Where(File.Exists))
        {
            Reader.Read(File.ReadLines(file), ini._values);
        }
        return ini;
    }

    /// <param name="key">Section and key joined by <c>/</c>.</param>
    public string? Get(string key) => _values.GetValueOrDefault(key);

    /// <param name="key">Section and key joined by <c>/</c>.</param>
    /// <returns>The comma separated items of the value.</returns>
    public IEnumerable<string> GetList(string key) =>
        (Get(key) ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
