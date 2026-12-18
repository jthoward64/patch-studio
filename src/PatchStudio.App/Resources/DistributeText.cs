// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;

namespace PatchStudio.Resources;

/// <summary>What the Distribute section calls places, groups and targets.</summary>
internal static class DistributeText
{
    public static string Place(DistributionPlace place) => place switch
    {
        DistributionPlace.Npcs => Strings.DistributeNpcs,
        DistributionPlace.Worn => Strings.DistributeWorn,
        DistributionPlace.LeveledList => Strings.DistributeLeveledLists,
        DistributionPlace.FormList => Strings.DistributeFormLists,
        _ => Strings.DistributeContainers,
    };

    public static string Kind(NpcGroupKind kind) => kind switch
    {
        NpcGroupKind.Faction => Strings.DistributeFaction,
        NpcGroupKind.Race => Strings.DistributeRace,
        NpcGroupKind.Class => Strings.DistributeClass,
        _ => Strings.DistributeKeyword,
    };

    public static string Named(NpcGroupName name) => name switch
    {
        NpcGroupName.Bandits => Strings.DistributeBandits,
        NpcGroupName.Guards => Strings.DistributeGuards,
        NpcGroupName.Raiders => Strings.DistributeRaiders,
        _ => Strings.DistributeGunners,
    };

    /// <summary>What a record given into is, by its type.</summary>
    public static string Holder(string? recordType) => recordType switch
    {
        "Outfit" => Strings.DistributeOutfit,
        "LeveledItem" or "LeveledNpc" or "LeveledSpell" => Strings.DistributeLeveledList,
        "Container" => Strings.DistributeContainer,
        "FormList" => Strings.DistributeFormList,
        "Npc" => Strings.DistributeNpc,
        null => "",
        _ => recordType,
    };

    /// <summary>A group by the name the game's master gives it, else by its form and what the NPCs share.</summary>
    /// <param name="group">The group.</param>
    /// <param name="name">Its form's label.</param>
    /// <param name="game">The game.</param>
    public static string Group(NpcGroup group, string name, GameCategory game) =>
        NamedNpcGroups.For(game).Where(n => n.Group == group).Select(n => Named(n.Name)).FirstOrDefault()
            ?? Punctuation.Qualified(name, Kind(group.Kind));

    /// <summary>A target given: the group or record, a leveled list's level, and a count above one.</summary>
    /// <param name="target">The target.</param>
    /// <param name="name">A form's label.</param>
    /// <param name="type">A record's type; null when the modlist lacks it.</param>
    /// <param name="game">The game.</param>
    public static string Target(DistributionTarget target, Func<FormKey, string> name, Func<FormKey, string?> type, GameCategory game)
    {
        var label = target switch
        {
            { Group: { } group } => Group(group, name(group.Form), game),
            { Into: { } into } when Distributables.PlaceOf(type(into) ?? "") == DistributionPlace.LeveledList =>
                Formats.Format(Formats.DistributeAtLevel, Punctuation.Qualified(name(into), Holder(type(into))), target.Level),
            { Into: { } into } => Punctuation.Qualified(name(into), Holder(type(into))),
            _ => "",
        };
        label = target.Levels switch
        {
            { Min: { } min, Max: { } max } => Formats.Format(Formats.DistributeLevels, label, min, max),
            { Min: { } min } => Formats.Format(Formats.DistributeLevelsFrom, label, min),
            { Max: { } max } => Formats.Format(Formats.DistributeLevelsTo, label, max),
            _ => label,
        };
        return target.Count > 1 ? Formats.Format(Formats.DistributeTimes, label, target.Count) : label;
    }
}
