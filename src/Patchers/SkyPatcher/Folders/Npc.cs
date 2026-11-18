// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyPatcher.Folders;

/// <summary>
/// npc.cpp: keyword, race, outfit, class, combat style and template filters, or editor IDs and factions; keyword, race, faction and
/// editor-ID filters never match the player, and a keyword counts on the NPC or its race.
/// </summary>
internal sealed partial class Npc : ScanFolder
{
    private static readonly RuleFilter NotPlayer = new Negated(new FormIs(FormKey.Factory("000007:Skyrim.esm")));

    private static readonly string[] Restricting =
    [
        "filterByClassExclude", "restrictToSkill", "restrictToMaleModelContains", "restrictToTemplateFlags", "restrictToFlags", "restrictToCombatStyle",
        "restrictToRaces", "restrictToVoiceType",
    ];

    private static readonly string[] Switches = ["filterByPCLevelMult", "filterByAutoCalc", "filterByEssential", "filterByProtected", "filterByGender", "restrictToGender"];

    public override string Name => "npc";

    public override string Switch => "iEnableNPCPatching";

    public override IReadOnlyList<string> RecordTypes { get; } = ["Npc"];

    protected override string NamedKey => "filterByNpcs";

    protected override bool Keywords => false;

    protected override bool EditorIds => false;

    protected override RuleFilter CatchAll => NotPlayer;

    protected override IEnumerable<(bool Given, RuleFilter? Group)> OwnGroups(SkyPatcherLineReader line) =>
    [
        Guarded(line.Group("filterByKeywords", "filterByKeywordsOr", k => Has(line, k))),
        Guarded(line.ListFilter("filterByRaces")),
        Given(line.ListFilter("filterByDefaultOutfits")),
        Given(line.ListFilter("filterByClass")),
        Given(line.ListFilter("filterByCombatStyle")),
        Given(line.ListFilter("filterByTemplate")),
        Guarded(line.Group("filterByEditorIdContains", "filterByEditorIdContainsOr", line.EditorIdContains)),
        Guarded(line.Listed("filterByFactions") || line.Listed("filterByFactionsOr") ? SkyPatcherLineReader.All(line.ListFilter("filterByFactions"), line.ListFilter("filterByFactionsOr")) : null),
    ];

    protected override IEnumerable<RuleFilter?> OwnExclusions(SkyPatcherLineReader line) =>
    [
        SkyPatcherLineReader.All(NotPlayer, line.AnyOf("filterByKeywordsExcluded", k => Has(line, k))),
        line.ListFilter("filterByFactionsExcluded") is { } factions ? SkyPatcherLineReader.All(NotPlayer, factions) : null,
        SkyPatcherLineReader.All(NotPlayer, line.AnyOf("filterByEditorIdContainsExcluded", line.EditorIdContains)),
        line.ListFilter("filterByTemplateFlagExclude"),
    ];

    protected override IEnumerable<RuleFilter?> Restrictions(SkyPatcherLineReader line) =>
    [
        .. Switches.Select(line.ValueFilter),
        .. Restricting.Select(line.ListFilter),
        line.Listed("restrictToKeywords") ? line.AnyOf("restrictToKeywords", k => Has(line, k)) : null,
    ];

    protected override IEnumerable<Change> Actions(SkyPatcherLineReader line) =>
    [
        .. line.ValueActions("setAutoCalcStats", "setPcLevelMult", "setEssential", "setProtected"),
        .. line.ListActions("setRandomCombatStyle"),
        .. line.ValueActions("setAggression", "setConfidence", "setAssistance", "setMorality", "setMood", "aggressionRadiusBehavior"),
        .. line.ListActions("aggressionRadiusRanges", "setRandomVisualStyle", "addRandomVisualStyle"),
        .. line.AddKeywords(),
        .. line.RemoveKeywords(),
        .. Entries(line, "factionsToRemove", RecordList.Factions, "Faction", add: false),
        .. Factions(line),
        .. line.ListActions("changeStats"),
        .. line.ValueActions("levelRange", "healthBonus", "staminaBonus", "magickaBonus"),
        .. Entries(line, "perksToAdd", RecordList.Perks, "Perk", add: true),
        .. SkyPatcherLinks.Read(line, "outfitDefault", RecordLink.DefaultOutfit, empties: false),
        .. SkyPatcherLinks.Read(line, "outfitSleep", RecordLink.SleepOutfit, empties: false),
        .. line.ValueActions("deathItem"),
        .. SkyPatcherLinks.Read(line, "skin", RecordLink.Skin),
        .. SkyPatcherLinks.Read(line, "race", RecordLink.Race, empties: false),
        .. SkyPatcherLinks.Read(line, "class", RecordLink.Class, empties: false),
        .. line.ValueActions("haircolor"),
        .. SkyPatcherLinks.Read(line, "voiceType", RecordLink.VoiceType, empties: false),
        .. line.ValueActions("weight", "height", "level", "calcLevelMin", "calcLevelMax"),
        .. Entries(line, "spellsToAdd", RecordList.Spells, "Spell", add: true),
        .. Entries(line, "spellsToRemove", RecordList.Spells, "Spell", add: false),
        .. Entries(line, "levSpellsToAdd", RecordList.Spells, "LeveledSpell", add: true),
        .. Entries(line, "levSpellsToRemove", RecordList.Spells, "LeveledSpell", add: false),
        .. Entries(line, "shoutsToAdd", RecordList.Spells, "Shout", add: true),
        .. Entries(line, "shoutsToRemove", RecordList.Spells, "Shout", add: false),
        .. line.ValueActions("clearInventory"),
        .. line.ListActions("objectsToRemove", "removeInventoryObjectsByCount", "removeInventoryObjectsByKeywords"),
        .. Objects(line),
        .. line.ListActions("addOnceToInventory", "objectsToReplace"),
        .. line.ValueActions("speedMultiplier"),
        .. line.Name(),
        .. line.ListActions("changeSkills"),
        .. line.ValueActions("clearClassFromAttributes"),
        .. line.ListActions("setTemplateFlags", "removeTemplateFlags", "removeFlags", "setFlags"),
        .. line.ValueActions("copyVisualStyle"),
        .. line.ListActions("attackDataToAdd", "attackDataToRemove", "attackDataToChange"),
    ];

    private static (bool Given, RuleFilter? Group) Guarded(RuleFilter? group) => (group is not null, group is null ? null : SkyPatcherLineReader.All(NotPlayer, group));

    // the race's keywords are not read here, so a keyword the NPC lacks leaves the match undecided
    private static AnyOf? Has(SkyPatcherLineReader line, string reference) =>
        line.HasKeyword(reference) is { } has ? new AnyOf([has, new FrameworkFilter(SkyPatcherLineReader.Framework, "raceKeyword", reference)]) : null;

    // forms of one type put in or taken out of a list of the NPC; a list naming any form by editor ID is carried as written, as the
    // game's editor ID map is not the load order's. A perk joins at rank 1 (npc.cpp:1075-1092); a form of another type does nothing.
    private static IEnumerable<Change> Entries(SkyPatcherLineReader line, string key, RecordList list, string recordType, bool add)
    {
        var references = line.Text.List(key);
        if (references.Count == 0)
        {
            return [];
        }
        if (references.Any(r => !r.Contains('|', StringComparison.Ordinal)))
        {
            return line.ListActions(key);
        }
        return line.Forms(key).Where(f => line.Modlist.IsRecordType(f, recordType) == true)
            .Select(f => add ? (Change)new AddEntry(list, f, list == RecordList.Perks ? (short)1 : (short)0) : new RemoveEntry(list, f));
    }

    // factionsToAdd=Plugin|ID=rank[~rank], rank clamped to 0-127 (npc.cpp:844-872); a rank range, rolled in game, or a faction by editor ID
    // carries the key as written
    private static IEnumerable<Change> Factions(SkyPatcherLineReader line)
    {
        if (line.Text.ListText("factionsToAdd") is not { } value)
        {
            return [];
        }
        var matches = ObjectEntries().Matches(value);
        List<Change> added = [];
        foreach (Match match in matches)
        {
            var rank = CText.Trim(match.Groups[2].Value);
            if (rank.Contains('~', StringComparison.Ordinal) || CNumbers.Stoi(rank).Value is not { } number)
            {
                return line.ListActions("factionsToAdd");
            }
            if (SkyPatcherForms.Resolve(CText.Trim(match.Groups[1].Value), line.Modlist) is { } faction && line.Modlist.IsRecordType(faction, "Faction") == true)
            {
                added.Add(new AddEntry(RecordList.Factions, faction, (short)Math.Clamp(number, 0, 127)));
            }
        }
        return matches.Count == line.Text.List("factionsToAdd").Count ? added : line.ListActions("factionsToAdd");
    }

    // objectsToAdd=Plugin|ID=count, repeated (parsetable.h:159-163)
    private static IEnumerable<Change> Objects(SkyPatcherLineReader line)
    {
        if (line.Text.ListText("objectsToAdd") is not { } value)
        {
            yield break;
        }
        foreach (Match match in ObjectEntries().Matches(value))
        {
            if (SkyPatcherForms.Resolve(CText.Trim(match.Groups[1].Value), line.Modlist) is { } item
                && CNumbers.Stoi(match.Groups[2].Value).Value is { } count and >= 1 and <= short.MaxValue)
            {
                yield return new DistributeItem(item, Count: (short)count);
            }
        }
    }

    [GeneratedRegex(@"([^,]+[ ]*[|][ ]*[a-zA-Z0-9]{1,8})\s*=\s*([^,]+)")]
    private static partial Regex ObjectEntries();
}
