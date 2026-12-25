// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text.RegularExpressions;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.RobCo.Folders;

/// <summary>object_npcs.cpp: one scan; some filters never match the player, and a keyword counts on the NPC or, without a template, its race.</summary>
internal sealed partial class Npc : RobCoFolder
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

    private static readonly RuleFilter NotFormPlayer = new Negated(new FormIs(FormKey.Factory("000007:Fallout4.esm")));

    private static readonly (string Key, RecordFlagKind Flag)[] FlagKeys =
        [("setAutoCalcStats", RecordFlagKind.AutoCalcStats), ("setEssential", RecordFlagKind.Essential), ("setProtected", RecordFlagKind.Protected)];

    private static readonly string[] Levels = ["xpValueOffset", "level", "calcLevelMin", "calcLevelMax"];

    public override string Name => "npc";

    public override string Switch => "iEnableNPCPatching";

    public override IReadOnlyList<string> RecordTypes { get; } = ["Npc"];

    public override string Filter => "filterByNpcs";

    public override bool AbortsReading(RobCoText text) =>
        BadNumbers(text, "changeAVIFS", @"([^,]+[ ]*[|][ ]*[a-zA-Z0-9]{1,8})\s*=\s*(-?[\d.]+)(?:\s*~\s*(-?[\d.]+))?")
        || BadNumbers(text, "factionsToAdd", FormNumbers)
        || BadNumbers(text, "setPcLevelMult", @"(\w+)\s*=\s*([\d.]+)(?:\s*~\s*([\d.]+))?");

    // each catches only invalid_argument (object_npcs.cpp:860-887)
    public override bool AbortsApplying(RobCoText text) =>
        Levels.Any(k => text.Value(k) is { } v && CNumbers.Stof(v).Error == CNumberError.OutOfRange);

    public override IEnumerable<Rule> Read(RobCoLineReader line)
    {
        var text = line.Text;
        // the race's keyword counts only for an NPC without baseTemplateForm (object_npcs.cpp:386), which is not yet tied to a record field here, so a
        // keyword the NPC lacks leaves the match undecided
        static RuleFilter Has(FormKey keyword) => new AnyOf([new HasKeyword(new KeywordForm(keyword)), new FrameworkFilter(RobCoFramework.Id, "raceKeyword", FormRefs.Pipe(keyword))]);
        var everything = !Positive.Any(line.Listed);
        // membership at any rank (object_npcs.cpp:424-482, 536-552; CommonLibF4 TESActorBaseData::HasFaction)
        var factions = line.Group("filterByFactions", "filterByFactionsOr", k => line.Forms(k, "Faction"), f => new InList(RecordList.Factions, f));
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
            line.Listed("filterByFactionsExcluded") ? RuleFilters.All(NotPlayer, new AnyOf([.. line.InLists("filterByFactionsExcluded", RecordList.Factions, "Faction")])) : null,
            line.Named("filterByNpcsExcluded"),
        };
        var filter = RuleFilters.All(line.Scan(RecordTypes, positive, false, excluded), line.UnmodelledFilter("filterByGender"), Race.Roll(text));
        // the level and the flag that makes it follow the player's ahead of the rest: nothing between reads or sets either
        // (object_npcs.cpp:601-614, 867-873)
        List<(RuleFilter? Condition, IEnumerable<Change> Changes)> steps = [.. PcLevelMult(line)];
        var level = NpcLevels.Raw(line.Number("level", CNumbers.Stof));
        if (level is { } raw)
        {
            steps.AddRange(NpcLevels.SetRaw(raw));
        }
        return steps.SelectMany(s => One(s.Condition is null ? filter : RuleFilters.All(filter, s.Condition), s.Changes)).Concat(One(filter,
        [
            .. Flags(text),
            // a level range counts only toward changeAVIFS (object_npcs.cpp:636-700)
            .. line.Listed("changeAVIFS") ? line.UnmodelledActions("levelRange", "changeAVIFS") : [],
            .. line.AddKeywords("keywordsToAdd"),
            .. line.RemoveKeywords("keywordsToRemove"),
            // object_npcs.cpp:729-903
            .. line.Entries("factionsToRemove", RecordList.Factions, "Faction", add: false),
            .. Factions(line),
            .. line.Entries("perksToAdd", RecordList.Perks, "Perk", add: true),
            .. RobCoLinks.Read(line, "outfitDefault", RecordLink.DefaultOutfit, empties: false),
            .. RobCoLinks.Read(line, "outfitSleep", RecordLink.SleepOutfit, empties: false),
            .. RobCoLinks.Read(line, "skin", RecordLink.Skin),
            .. RobCoLinks.Read(line, "race", RecordLink.Race, empties: false),
            .. RobCoLinks.Read(line, "class", RecordLink.Class, empties: false),
            .. line.Entries("spellsToAdd", RecordList.Spells, "Spell", add: true),
            .. RobCoLinks.Read(line, "deathItem", RecordLink.DeathItem),
            .. line.UnmodelledActions("powerArmorStand"),
            // std::stof into 16-bit fields (object_npcs.cpp:860-887; CommonLibF4 ACTOR_BASE_DATA)
            .. Whole(line, "xpValueOffset", RecordField.XpValueOffset, short.MinValue),
            .. level is null ? line.UnmodelledActions("level") : [],
            .. Whole(line, "calcLevelMin", RecordField.CalcLevelMin, 0),
            .. Whole(line, "calcLevelMax", RecordField.CalcLevelMax, 0),
            .. line.Name(caseSensitive: true),
            .. Objects(line),
            // TESContainer::RemoveObject takes out the first entry of each (object_npcs.cpp:935-951; CommonLibF4 FormComponents.h)
            .. line.Forms("ObjectsToRemove").Select(f => new RemoveItem(f, First: true)),
        ]));
    }

    // yes or true sets a flag and no or false clears it, in that case (object_npcs.cpp:591-634)
    private static IEnumerable<Change> Flags(RobCoText text) =>
        FlagKeys.Select(k => text.Value(k.Key) switch
        {
            "yes" or "true" => new SetRecordFlag(k.Flag, true),
            "no" or "false" => new SetRecordFlag(k.Flag, false),
            _ => null,
        }).OfType<Change>();

    // name=level[~level] entries: the first name, in any case, sets the flag with yes or true, and with no or false clears it, the NPC
    // taking the first level, if any; never the player (object_npcs.cpp:52-92, 601-614)
    private static IEnumerable<(RuleFilter?, IEnumerable<Change>)> PcLevelMult(RobCoLineReader line)
    {
        if (line.Text.Value("setPcLevelMult") is not { } value)
        {
            yield break;
        }
        foreach (Match match in MultiData().Matches(value))
        {
            var name = CText.Trim(match.Groups[1].Value).ToUpperInvariant();
            if (name == "NONE")
            {
                break;
            }
            if (name is "YES" or "TRUE")
            {
                yield return (NotFormPlayer, [new SetRecordFlag(RecordFlagKind.PcLevelMult, true)]);
            }
            else if (name is "NO" or "FALSE")
            {
                var level = CNumbers.Stoi(match.Groups[2].Value).Value;
                yield return level is >= 0 and <= short.MaxValue
                    ? (RuleFilters.All(NotFormPlayer, NpcLevels.FollowsPlayer), [new SetField(RecordField.Level, level.Value)])
                    : (null, line.UnmodelledActions("setPcLevelMult"));
            }
            yield break;
        }
    }

    private static IEnumerable<Change> Whole(RobCoLineReader line, string key, RecordField field, short min) =>
        line.Number(key, CNumbers.Stof) is { } value
            ? Math.Truncate(value) is var whole && whole >= min && whole <= short.MaxValue ? [new SetField(field, whole)] : line.UnmodelledActions(key)
            : [];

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
                && CNumbers.Stoi(entry[(equals + 1)..]).Value is { } count)
            {
                yield return new DistributeItem(item, Count: (int)count);
            }
        }
    }

    [GeneratedRegex(@"(\w+)\s*=\s*([\d.]+)(?:\s*~\s*([\d.]+))?", RegexOptions.IgnoreCase | RegexOptions.ECMAScript)]
    private static partial Regex MultiData();
}
