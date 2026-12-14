// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.Contract;

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>A setting a Complex Sorter plugin declares in its <c>[PluginSettings]</c> or <c>[Settings]</c>, as <c>CSPluginSystem</c> reads it.</summary>
/// <param name="Id">The plugin's ID and the setting's name, such as <c>cpp_ecoPatcher:bArmourEntry</c>.</param>
/// <param name="Type"><c>bool</c>, <c>int</c>, <c>float</c> or <c>string</c>.</param>
/// <param name="Default">Its default: the value the user gave it in Complex Sorter, else the plugin's.</param>
/// <param name="Label">The plugin's own label for it.</param>
/// <param name="Hint">The plugin's own description of it; null for none.</param>
internal sealed record CsSetting(string Id, string Type, string Default, string Label, string? Hint)
{
    /// <summary>The setting a run of its plugin offers; null for a text setting, which a run cannot offer and which keeps its default.</summary>
    public RecipeSetting? Declared => Type switch
    {
        "bool" => new ToggleSetting(Id, Label, Default == "true", Hint),
        "int" or "float" when double.TryParse(Default, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) =>
            new NumberSetting(Id, Label, number, int.MinValue, int.MaxValue, Hint),
        _ => null,
    };

    /// <summary>Its value as text, as <c>getPluginUserSetting</c> gives it: <c>true</c> or <c>false</c> for a toggle.</summary>
    public string Value(IReadOnlyDictionary<string, object> settings) => settings.GetValueOrDefault(Id) switch
    {
        bool on => on ? "true" : "false",
        double number when Type == "int" => ((long)number).ToString(CultureInfo.InvariantCulture),
        double number => number.ToString(CultureInfo.InvariantCulture),
        _ => Type == "bool" ? Default == "true" ? "true" : "false" : Default,
    };

    /// <summary>A plugin's settings; a line that is no setting, such as a <c>form:text</c> heading, is left out.</summary>
    /// <param name="plugin">The plugin's ID.</param>
    /// <param name="lines">Its settings section.</param>
    /// <param name="choices">What the user chose in Complex Sorter.</param>
    public static IReadOnlyList<CsSetting> Read(string plugin, IReadOnlyList<(string Key, string Value)> lines, CsChoices choices)
    {
        var hints = lines.Where(l => l.Key.EndsWith(":hint", StringComparison.Ordinal)).DistinctBy(l => l.Key, StringComparer.Ordinal)
            .ToDictionary(l => l.Key[..^5], l => l.Value, StringComparer.Ordinal);
        var settings = new List<CsSetting>();
        foreach (var (key, value) in lines)
        {
            // setting:type:default:"label"
            if (!key.Contains(':', StringComparison.Ordinal) && CsNames.Split(value, ':') is ["setting", var type, var @default, .. var rest])
            {
                settings.Add(new CsSetting(
                    $"{plugin}:{key}", type, choices.Value(plugin, key, type) ?? @default, rest is [var label, ..] ? label : key, hints.GetValueOrDefault(key) ?? (rest is [_, var hint, ..] ? hint : null)));
            }
        }
        return settings;
    }
}
