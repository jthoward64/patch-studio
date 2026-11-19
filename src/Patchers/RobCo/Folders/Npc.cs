// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.RobCo.Folders;

/// <summary>object_npcs.cpp: one scan; some filters never match the player, and a keyword counts on the NPC or, without a template, its race.</summary>
internal sealed class Npc : RobCoFolder
{
    // gameforms.cpp:31-35
    private static readonly RuleFilter Player = new AnyOf(
    [
        new FormIs(FormKey.Factory("000007:Fallout4.esm")),
        new HasKeyword(new KeywordForm(FormKey.Factory("099306:Fallout4.esm"))),
    ]);

    private static readonly RuleFilter NotPlayer = new Negated(Player);

    private static readonly string[] Positive =
        ["filterByNpcs", "filterByClass", "filterByRaces", "filterByKeywords", "filterByKeywordsOr", "filterByFactions", "filterByFactionsOr"];

    private static readonly string[] Levels = ["xpValueOffset", "level", "calcLevelMin", "calcLevelMax"];

    public override string Name => "npc";

    public override string Switch => "iEnableNPCPatching";

    public override IReadOnlyList<string> RecordTypes { get; } = ["Npc"];

    public override string Filter => "filterByNpcs";

    public override bool Aborts(RobCoText text) =>
        BadNumbers(text, "changeAVIFS", @"([^,]+[ ]*[|][ ]*[a-zA-Z0-9]{1,8})\s*=\s*(-?[\d.]+)(?:\s*~\s*(-?[\d.]+))?")
        || BadNumbers(text, "factionsToAdd", FormNumbers)
        || BadNumbers(text, "setPcLevelMult", @"(\w+)\s*=\s*([\d.]+)(?:\s*~\s*([\d.]+))?")
        || Levels.Any(k => text.Value(k) is { } v && CNumbers.Stof(v).Error == CNumberError.OutOfRange);

    public override IEnumerable<Rule> Read(RobCoLineReader line)
    {
        var text = line.Text;
        // the race's keywords are not read here, so a keyword the NPC lacks leaves the match undecided
        static RuleFilter Has(FormKey keyword) => new AnyOf([new HasKeyword(new KeywordForm(keyword)), new FrameworkFilter(RobCoFramework.Id, "raceKeyword", FormRefs.Pipe(keyword))]);
        var everything = !Positive.Any(line.Listed);
        var factions = line.Listed("filterByFactions") || line.Listed("filterByFactionsOr")
            ? RuleFilters.All(line.UnmodelledFilter("filterByFactions"), line.UnmodelledFilter("filterByFactionsOr"))
            : null;
        var positive = new[]
        {
            line.Listed(Filter) ? line.Named(Filter) : null,
            line.Listed("filterByClass") ? line.UnmodelledFilter("filterByClass") : null,
            line.Listed("filterByRaces") ? RuleFilters.All(NotPlayer, line.UnmodelledFilter("filterByRaces")) : null,
            line.KeywordGroup("filterByKeywords", "filterByKeywordsOr", Has) is { } keywords ? RuleFilters.All(NotPlayer, keywords) : null,
            factions is null ? null : RuleFilters.All(NotPlayer, factions),
            everything ? NotPlayer : null,
        };
        var excluded = new[]
        {
            RuleFilters.All(NotPlayer, line.AnyKeyword("filterByKeywordsExcluded", Has)),
            line.UnmodelledFilter("filterByFactionsExcluded") is { } factionsOut ? RuleFilters.All(NotPlayer, factionsOut) : null,
            line.Named("filterByNpcsExcluded"),
        };
        var filter = RuleFilters.All(line.Scan(RecordTypes, positive, false, excluded), line.UnmodelledFilter("filterByGender"), Race.Roll(text));
        return One(filter,
        [
            .. line.UnmodelledActions("setAutoCalcStats", "setPcLevelMult", "setEssential", "setProtected", "levelRange", "changeAVIFS"),
            .. line.AddKeywords("keywordsToAdd"),
            .. line.RemoveKeywords("keywordsToRemove"),
            .. line.UnmodelledActions(
                "factionsToRemove", "factionsToAdd", "perksToAdd", "outfitDefault", "outfitSleep", "deathItem", "skin", "race", "powerArmorStand", "class",
                "xpValueOffset", "level", "calcLevelMin", "calcLevelMax", "spellsToAdd"),
            .. line.Name(caseSensitive: true),
            .. Objects(line),
            .. line.UnmodelledActions("ObjectsToRemove"),
        ]);
    }

    // objectsToAdd=Plugin|ID=count (object_npcs.cpp:203-223)
    private static IEnumerable<Change> Objects(RobCoLineReader line)
    {
        foreach (var entry in line.Text.List("objectsToAdd"))
        {
            var equals = entry.LastIndexOf('=', StringComparison.Ordinal);
            if (equals > 0 && RobCoForms.Resolve(CText.Trim(entry[..equals]), line.Modlist) is { } item
                && CNumbers.Stoi(entry[(equals + 1)..]).Value is { } count and >= short.MinValue and <= short.MaxValue)
            {
                yield return new DistributeItem(item, Count: (short)count);
            }
        }
    }

}
