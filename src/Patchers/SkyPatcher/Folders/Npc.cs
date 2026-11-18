// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using Mutagen.Bethesda.Plugins;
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
        .. line.ListActions("factionsToRemove", "factionsToAdd", "changeStats"),
        .. line.ValueActions("levelRange", "healthBonus", "staminaBonus", "magickaBonus"),
        .. line.ListActions("perksToAdd"),
        .. line.ValueActions("outfitDefault", "outfitSleep", "deathItem", "skin", "race", "class", "haircolor", "voiceType", "weight", "height", "level", "calcLevelMin", "calcLevelMax"),
        .. line.ListActions("spellsToAdd", "spellsToRemove", "levSpellsToAdd", "levSpellsToRemove", "shoutsToAdd", "shoutsToRemove"),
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
