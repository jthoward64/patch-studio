// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Kit;

/// <summary>A line-based runtime patcher's files: where they go, how they comment, and each record type's keys.</summary>
/// <param name="Root">The folder under the data folder holding one folder per type.</param>
/// <param name="Settings">The INI holding the <c>[Patcher]</c> enable switches.</param>
/// <param name="Comment">What starts a comment line.</param>
/// <param name="Types">Each record type's keys, by record type name.</param>
/// <param name="LeveledListEntry">One <c>addToLLs</c> entry.</param>
/// <param name="Nameable">Whether <c>fullName=~...~</c> can carry a name.</param>
/// <param name="ReadFilter">The filter of one line for a record type, as the patcher's own reading finds it; null for a line it does not read as one rule.</param>
public sealed record RuleFormat(
    string Root,
    string Settings,
    string Comment,
    IReadOnlyDictionary<string, RuleType> Types,
    Func<DistributeItem, string> LeveledListEntry,
    Func<string, bool> Nameable,
    Func<string, string, Contract.IModlistContext, Contract.Rules.RuleFilter?> ReadFilter)
{
    /// <summary>Whether a folder's switch is on, as <c>GetPrivateProfileInt</c> reads it.</summary>
    public static bool Enabled(IniValues? settings, string @switch, string section = "Patcher") =>
        settings?.Get(section, @switch) is { } value && int.TryParse(value, System.Globalization.CultureInfo.InvariantCulture, out var number) && number != 0;
}
