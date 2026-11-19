// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyPatcher.Folders;

/// <summary>How a folder's <c>patch()</c> reads the effect keys.</summary>
/// <param name="StandaloneClear">Whether <c>clear</c> is read again from the token whose key is exactly <c>clear</c> (alch.cpp:55-78, 103-105).</param>
/// <param name="AddsFirst">Whether an added effect with a fifth part goes first (spell.cpp:669-672).</param>
/// <param name="ChangesFirst">Whether it takes <c>mgefsToChangeFirst</c> and <c>mgefsToChangeDamageHealthEffects</c>.</param>
internal sealed record EffectKeys(bool StandaloneClear, bool AddsFirst, bool ChangesFirst)
{
    public static readonly EffectKeys Spell = new(false, true, true);
    public static readonly EffectKeys Scroll = new(true, true, true);
    public static readonly EffectKeys Ingestible = new(true, false, true);
    public static readonly EffectKeys Ingredient = new(true, false, false);
}

/// <summary>The effect filters and changes spells, scrolls, enchantments, ingestibles and ingredients share.</summary>
internal static class MagicItem
{
    /// <summary>
    /// <c>filterByMgefs</c> and <c>Or</c>: the record has an effect of each, or of any, resolved magic effect; a list with none resolved holds for nothing
    /// (spell.cpp:381-420, alch.cpp:217-258).
    /// </summary>
    public static (bool Given, RuleFilter? Group) Effects(SkyPatcherLineReader line) =>
        (line.Listed("filterByMgefs") || line.Listed("filterByMgefsOr"), line.Group("filterByMgefs", "filterByMgefsOr", r => HasEffect(line, r)));

    /// <summary><c>filterByMgefsExcluded</c>: the record has an effect of any resolved magic effect.</summary>
    public static RuleFilter? Excluded(SkyPatcherLineReader line) => line.Listed("filterByMgefsExcluded") ? line.AnyOf("filterByMgefsExcluded", r => HasEffect(line, r)) : null;

    /// <summary>
    /// <c>clear</c>, then each entry of <c>mgefsToRemove</c>, <c>mgefsToAdd</c>, <c>mgefsToChange</c>, <c>mgefsToChangeAdd</c> and <c>mgefsToChangeFirst</c>
    /// in that order, an entry whose magic effect does not resolve or whose number throws skipped (spell.cpp:621-836).
    /// </summary>
    public static IEnumerable<Change> Changes(SkyPatcherLineReader line, EffectKeys keys)
    {
        var clear = line.Text.Value("clear") is not null && keys.StandaloneClear ? line.Text.Standalone("clear") : line.Text.Value("clear");
        if (SkyPatcherValues.IsSwitchOn(clear))
        {
            yield return new ClearEffects();
        }
        foreach (var effect in line.Forms("mgefsToRemove", "MagicEffect"))
        {
            yield return new RemoveEffect(effect);
        }
        // magnitude, duration, area
        foreach (var parts in line.Text.Entries("mgefsToAdd"))
        {
            if (parts.Length >= 4 && Stof(parts[1]) is { } magnitude && Stoi(parts[2]) is { } duration && Stoi(parts[3]) is { } area && Effect(line, parts[0]) is { } effect)
            {
                yield return new AddEffect(effect, magnitude, area, duration, keys.AddsFirst && parts.Length >= 5);
            }
        }
        foreach (var parts in line.Text.Entries("mgefsToChange").Select(p => Padded(p, 5)))
        {
            if (Effect(line, parts[0]) is { } effect && Values(parts[1..]) is { } values)
            {
                yield return new SetEffectValues(effect, values.Magnitude, values.Area, values.Duration, values.Factor);
            }
        }
        foreach (var parts in line.Text.Entries("mgefsToChangeAdd").Select(p => Padded(p, 5)))
        {
            if (Effect(line, parts[0]) is { } effect && Values([.. parts[1..4], "null"]) is { } values)
            {
                yield return new AddToEffectValues(effect, values.Magnitude, values.Area, values.Duration);
            }
        }
        if (!keys.ChangesFirst)
        {
            yield break;
        }
        foreach (var parts in line.Text.Entries("mgefsToChangeFirst").Select(p => Padded(p, 4)))
        {
            if (Values(parts) is { } values)
            {
                yield return new SetEffectValues(null, values.Magnitude, values.Area, values.Duration, values.Factor);
            }
        }
    }

    /// <summary>The effect key this reproduction does not apply: <c>mgefsToChangeDamageHealthEffects</c>, which reads each effect's magic effect.</summary>
    public static IEnumerable<Change> Carried(SkyPatcherLineReader line, EffectKeys keys) => keys.ChangesFirst ? line.ListActions("mgefsToChangeDamageHealthEffects") : [];

    private static RuleFilter? HasEffect(SkyPatcherLineReader line, string reference) => line.InList(reference, RecordList.Effects, "MagicEffect");

    private static FormKey? Effect(SkyPatcherLineReader line, string reference) =>
        SkyPatcherForms.Resolve(reference, line.Modlist) is { } form && line.Modlist.IsRecordType(form, "MagicEffect") == true ? form : null;

    // resized as the entry is, the missing parts null
    private static string[] Padded(string[] parts, int count) => parts.Length >= count ? parts : [.. parts, .. Enumerable.Repeat("null", count - parts.Length)];

    // magnitude, duration, area and factor, each null when given as null; null when one throws
    private static (float? Magnitude, int? Duration, int? Area, float? Factor)? Values(string[] parts)
    {
        float? magnitude = null;
        int? duration = null;
        int? area = null;
        float? factor = null;
        if ((!SkyPatcherValues.IsNull(parts[0]) && (magnitude = Stof(parts[0])) is null)
            || (!SkyPatcherValues.IsNull(parts[1]) && (duration = Stoi(parts[1])) is null)
            || (!SkyPatcherValues.IsNull(parts[2]) && (area = Stoi(parts[2])) is null)
            || (!SkyPatcherValues.IsNull(parts[3]) && (factor = Stof(parts[3])) is null))
        {
            return null;
        }
        return (magnitude, duration, area, factor);
    }

    private static float? Stof(string text) => CNumbers.Stof(text).Value is { } value ? (float)value : null;

    private static int? Stoi(string text) => CNumbers.Stoi(text).Value is { } value ? (int)value : null;
}
