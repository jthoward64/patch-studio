// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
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
            .. Entries(line, "factionsToRemove", RecordList.Factions, "Faction", add: false),
            .. Factions(line),
            .. Entries(line, "perksToAdd", RecordList.Perks, "Perk", add: true),
            .. RobCoLinks.Read(line, "outfitDefault", RecordLink.DefaultOutfit, empties: false),
            .. RobCoLinks.Read(line, "outfitSleep", RecordLink.SleepOutfit, empties: false),
            .. RobCoLinks.Read(line, "skin", RecordLink.Skin),
            .. RobCoLinks.Read(line, "race", RecordLink.Race, empties: false),
            .. RobCoLinks.Read(line, "class", RecordLink.Class, empties: false),
            .. Entries(line, "spellsToAdd", RecordList.Spells, "Spell", add: true),
            .. line.UnmodelledActions("deathItem", "powerArmorStand", "xpValueOffset", "level", "calcLevelMin", "calcLevelMax"),
            .. line.Name(caseSensitive: true),
            .. Objects(line),
            .. line.UnmodelledActions("ObjectsToRemove"),
        ]);
    }

    // forms of one type put in or taken out of a list of the NPC; a perk joins at rank 1 and a form of another type does nothing
    // (object_npcs.cpp:729-903)
    private static IEnumerable<Change> Entries(RobCoLineReader line, string key, RecordList list, string recordType, bool add) =>
        line.Forms(key).Where(f => line.Modlist.IsRecordType(f, recordType) == true)
            .Select(f => add ? (Change)new AddEntry(list, f, list == RecordList.Perks ? (short)1 : (short)0) : new RemoveEntry(list, f));

    // factionsToAdd=Plugin|ID=rank[~rank], rolled as floor(rand / RAND_MAX * (hi - lo + 1) + lo) into an int8 (object_npcs.cpp:153-193,
    // 741-760); a whole rank of int8's range taken as is, though a roll of RAND_MAX gives one more; any other carries the key as written
    private static IEnumerable<Change> Factions(RobCoLineReader line)
    {
        List<Change> added = [];
        foreach (var entry in line.Text.List("factionsToAdd"))
        {
            var equals = entry.LastIndexOf('=', StringComparison.Ordinal);
            if (equals <= 0)
            {
                continue;
            }
            var rank = CText.Trim(entry[(equals + 1)..]);
            if (!sbyte.TryParse(rank, NumberStyles.None, CultureInfo.InvariantCulture, out var number))
            {
                return line.UnmodelledActions("factionsToAdd");
            }
            if (RobCoForms.Resolve(CText.Trim(entry[..equals]), line.Modlist) is { } faction && line.Modlist.IsRecordType(faction, "Faction") == true)
            {
                added.Add(new AddEntry(RecordList.Factions, faction, number));
            }
        }
        return added;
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
