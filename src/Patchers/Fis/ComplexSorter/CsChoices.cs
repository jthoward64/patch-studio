// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>
/// What the user chose in Complex Sorter itself, kept in its <c>Rules (User)/settings.ini</c> under the settings profile <c>[CS_Global]
/// SettingsProfile</c> names, <c>Settings</c> when it names none, as <c>ScriptConfiguration</c> reads them.
/// </summary>
/// <param name="ini">The file; null when there is none, which leaves every choice to the plugins.</param>
internal sealed class CsChoices(CsIni? ini)
{
    private readonly string _profile = ini?.Get("CS_Global", "SettingsProfile") is { Length: > 0 } profile ? profile : "Settings";

    /// <summary>Whether the user switched a plugin on or off; null when they did neither.</summary>
    public bool? Active(string plugin) => Flag(ini?.Get(_profile, $"plugin.{plugin}.active"));

    /// <summary>The tag set the user picked, by canonical name; null for the one the active plugins choose.</summary>
    public string? TagSet => ini?.Get(_profile, "config.sUseTagSet2") is { Length: > 0 } set && set != "Automatic" ? CsNames.TagSet(set) : null;

    /// <summary>The value the user gave a plugin setting, as its definition writes one: <c>true</c> or <c>false</c> for a toggle; null when they gave none.</summary>
    public string? Value(string plugin, string name, string type) => ini?.Get(_profile, $"plugin.{plugin}.{name}") is { } value
        ? type == "bool" ? Flag(value) switch { true => "true", false => "false", null => null } : value
        : null;

    // TIniFile.ReadBool: a number other than 0 is on
    private static bool? Flag(string? value) =>
        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) ? number != 0 : null;
}
