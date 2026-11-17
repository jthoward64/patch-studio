// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;
using PatchStudio.Core.Ini;

namespace PatchStudio.Core.GameSetup.ModManagers;

/// <summary>Reads INI files written by QSettings (Mod Organizer 2's <c>ModOrganizer.ini</c> and <c>meta.ini</c>).</summary>
internal sealed class QtIni
{
    private static readonly IniReader<string[]> Reader = new("General", QtIniKey.Unescape, QtIniValue.Unescape);

    private readonly Dictionary<string, string[]> _values = [with(StringComparer.OrdinalIgnoreCase)];

    public static QtIni Load(string path) => Parse(File.ReadAllLines(path, Encoding.UTF8));

    public static QtIni Parse(IEnumerable<string> lines)
    {
        var ini = new QtIni();
        Reader.Read(lines, ini._values);
        return ini;
    }

    /// <param name="key">Section and key joined by <c>/</c>, as QSettings names them.</param>
    /// <returns>The value; list items are joined with <c>", "</c>.</returns>
    public string? Get(string key) =>
        _values.TryGetValue(key, out var items) ? (items.Length == 1 ? QtIniValue.UnwrapByteArray(items[0]) : string.Join(", ", items)) : null;

    /// <param name="key">Section and key joined by <c>/</c>, as QSettings names them.</param>
    /// <returns>The items of a string list value; a scalar is a one-item list.</returns>
    public IReadOnlyList<string>? GetList(string key) =>
        _values.TryGetValue(key, out var items) ? (items is ["@Invalid()"] ? [] : items) : null;
}
