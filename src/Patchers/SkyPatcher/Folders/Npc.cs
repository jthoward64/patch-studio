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
        ["restrictToSkill", "restrictToMaleModelContains", "restrictToTemplateFlags", "restrictToFlags"];

    private static readonly (string Key, RecordFlagKind Flag)[] FlagKeys =
        [("setAutoCalcStats", RecordFlagKind.AutoCalcStats), ("setEssential", RecordFlagKind.Essential), ("setProtected", RecordFlagKind.Protected)];

    // npc.cpp:459-482; the female, calc-for-all-templates, no-rumors and no-activation flags have no flag kind here
    private static readonly Dictionary<string, RecordFlagKind?> BaseFlags = new(StringComparer.OrdinalIgnoreCase)
    {
        ["female"] = null,
        ["essential"] = RecordFlagKind.Essential,
        ["ischargenfacepreset"] = RecordFlagKind.IsCharGenFacePreset,
        ["respawn"] = RecordFlagKind.Respawn,
        ["autocalcstats"] = RecordFlagKind.AutoCalcStats,
        ["unique"] = RecordFlagKind.Unique,
        ["doesntaffectstealthmeter"] = RecordFlagKind.DoesntAffectStealthMeter,
        ["pclevelmult"] = RecordFlagKind.PcLevelMult,
        ["usestemplate"] = RecordFlagKind.UseTemplate,
        ["calcfalltemplates"] = null,
        ["protected"] = RecordFlagKind.Protected,
        ["norumors"] = null,
        ["summonable"] = RecordFlagKind.Summonable,
        ["doesntbleed"] = RecordFlagKind.DoesNotBleed,
        ["bleedoutoverride"] = RecordFlagKind.BleedoutOverride,
        ["oppositegenderanims"] = RecordFlagKind.OppositeGenderAnims,
        ["simpleactor"] = RecordFlagKind.SimpleActor,
        ["loopedscript"] = RecordFlagKind.LoopedScript,
        ["noactivation"] = null,
        ["loopedaudio"] = RecordFlagKind.LoopedAudio,
        ["isghost"] = RecordFlagKind.IsGhost,
        ["invulnerable"] = RecordFlagKind.Invulnerable,
    };

    private static readonly string[] Switches = ["filterByPCLevelMult", "filterByAutoCalc", "filterByEssential", "filterByProtected"];

    public override string Name => "npc";

    public override string Switch => "iEnableNPCPatching";

    public override IReadOnlyList<string> RecordTypes { get; } = ["Npc"];

    public override string Filter => "filterByNpcs";

    protected override bool Keywords => false;

    protected override bool EditorIds => false;

    protected override RuleFilter CatchAll => NotPlayer;

    protected override IEnumerable<(bool Given, RuleFilter? Group)> OwnGroups(SkyPatcherLineReader line) =>
    [
        Guarded(line.Group("filterByKeywords", "filterByKeywordsOr", k => Has(line, k))),
        // each the form the NPC links to, one of those named (npc.cpp:2165-2192, formfilter.cpp operandHolds)
        Guarded(line.Linked("filterByRaces", RecordLink.Race, "Race")),
        Given(line.Linked("filterByDefaultOutfits", RecordLink.DefaultOutfit, "Outfit")),
        Given(line.Linked("filterByClass", RecordLink.Class, "Class")),
        Given(line.Linked("filterByCombatStyle", RecordLink.CombatStyle, "CombatStyle")),
        Given(line.Linked("filterByTemplate", RecordLink.Template, "Npc", "LeveledNpc")),
        Guarded(line.Group("filterByEditorIdContains", "filterByEditorIdContainsOr", line.EditorIdContains)),
        // membership at any rank (npc.cpp:2205-2210; NGCompat.h HasFaction)
        Guarded(line.Group("filterByFactions", "filterByFactionsOr", f => line.InList(f, RecordList.Factions, "Faction"))),
    ];

    protected override IEnumerable<RuleFilter?> OwnExclusions(SkyPatcherLineReader line) =>
    [
        RuleFilters.All(NotPlayer, line.AnyOf("filterByKeywordsExcluded", k => Has(line, k))),
        line.Listed("filterByFactionsExcluded") ? RuleFilters.All(NotPlayer, new AnyOf([.. line.InLists("filterByFactionsExcluded", RecordList.Factions, "Faction")])) : null,
        RuleFilters.All(NotPlayer, line.AnyOf("filterByEditorIdContainsExcluded", line.EditorIdContains)),
        line.ListFilter("filterByTemplateFlagExclude"),
        line.Linked("filterByClassExclude", RecordLink.Class, "Class"),
    ];

    protected override IEnumerable<RuleFilter?> Restrictions(SkyPatcherLineReader line) =>
    [
        .. Switches.Select(line.ValueFilter),
        Gender(line, "filterByGender"),
        Gender(line, "restrictToGender"),
        .. Restricting.Select(line.ListFilter),
        line.Linked("restrictToRaces", RecordLink.Race, "Race"),
        line.Linked("restrictToVoiceType", RecordLink.VoiceType, "VoiceType"),
        line.Linked("restrictToCombatStyle", RecordLink.CombatStyle, "CombatStyle"),
        line.Listed("restrictToKeywords") ? line.AnyOf("restrictToKeywords", k => Has(line, k)) : null,
    ];

    // the flags, which skip the player, then the level, ahead of the rest: nothing between reads or sets the level or the flag that
    // makes it follow the player's (npc.cpp:529-600, 1200-1206), and none of the flags is one a filter here reads
    protected override IEnumerable<(RuleFilter? Condition, IEnumerable<Change> Changes)> Steps(SkyPatcherLineReader line, RuleFilter filter)
    {
        var flags = Flags(line).ToList();
        var level = PcLevelMultLevel(line);
        if (flags.Count == 0 && level is null && Raw(line, "level") is null)
        {
            return base.Steps(line, filter);
        }
        List<(RuleFilter?, IEnumerable<Change>)> steps = [];
        if (flags.Count > 0)
        {
            steps.Add((NotPlayer, flags));
        }
        if (level is { } fallback)
        {
            steps.Add((RuleFilters.All(NotPlayer, NpcLevels.FollowsPlayer), [new SetField(RecordField.Level, fallback)]));
        }
        if (Raw(line, "level") is { } raw)
        {
            steps.AddRange(NpcLevels.SetRaw(raw));
        }
        steps.Add((null, Actions(line)));
        return steps;
    }

    protected override IEnumerable<Change> Actions(SkyPatcherLineReader line) =>
    [
        .. line.ListActions("setRandomCombatStyle"),
        .. line.ValueActions("setAggression", "setConfidence", "setAssistance", "setMorality", "setMood", "aggressionRadiusBehavior"),
        .. line.ListActions("aggressionRadiusRanges", "setRandomVisualStyle", "addRandomVisualStyle"),
        .. line.AddKeywords(),
        .. line.RemoveKeywords(),
        .. line.Entries("factionsToRemove", RecordList.Factions, "Faction", add: false),
        .. Factions(line),
        // a level range and the bonuses count only toward changeStats (npc.cpp:881-951)
        .. line.Listed("changeStats") ? [.. line.ListActions("changeStats"), .. line.ValueActions("levelRange", "healthBonus", "staminaBonus", "magickaBonus")] : Array.Empty<Change>(),
        // npc.cpp:1075-1092
        .. line.Entries("perksToAdd", RecordList.Perks, "Perk", add: true),
        .. SkyPatcherLinks.Read(line, "outfitDefault", RecordLink.DefaultOutfit, empties: false),
        .. SkyPatcherLinks.Read(line, "outfitSleep", RecordLink.SleepOutfit, empties: false),
        // npc.cpp:1112-1123
        .. SkyPatcherLinks.Read(line, "deathItem", RecordLink.DeathItem),
        .. SkyPatcherLinks.Read(line, "skin", RecordLink.Skin),
        .. SkyPatcherLinks.Read(line, "race", RecordLink.Race, empties: false),
        .. SkyPatcherLinks.Read(line, "class", RecordLink.Class, empties: false),
        .. line.ValueActions("haircolor"),
        .. SkyPatcherLinks.Read(line, "voiceType", RecordLink.VoiceType, empties: false),
        // std::stof into the base NPC (npc.cpp:1182-1198)
        .. line.Set("weight", RecordField.Weight, CNumbers.Stof),
        .. line.Set("height", RecordField.Height, CNumbers.Stof),
        .. line.Number("level", CNumbers.Stof) is not null && Raw(line, "level") is null ? line.ValueActions("level") : [],
        .. CalcLevel(line, "calcLevelMin", RecordField.CalcLevelMin),
        .. CalcLevel(line, "calcLevelMax", RecordField.CalcLevelMax),
        .. line.Entries("spellsToAdd", RecordList.Spells, "Spell", add: true),
        .. line.Entries("spellsToRemove", RecordList.Spells, "Spell", add: false),
        .. line.Entries("levSpellsToAdd", RecordList.Spells, "LeveledSpell", add: true),
        .. line.Entries("levSpellsToRemove", RecordList.Spells, "LeveledSpell", add: false),
        .. line.Entries("shoutsToAdd", RecordList.Spells, "Shout", add: true),
        .. line.Entries("shoutsToRemove", RecordList.Spells, "Shout", add: false),
        // npc.cpp:1314-1465; ObjectsToRemove and objectsToRemove are one key in any case, read twice
        .. line.Switch("clearInventory") ? [new ClearItems()] : Array.Empty<Change>(),
        .. Removals.Every(line, "objectsToRemove"),
        .. Removals.ByCount(line, "removeInventoryObjectsByCount", Removals.Stoul),
        .. line.ListActions("removeInventoryObjectsByKeywords"),
        .. Objects(line),
        .. Distributions.Inventory(line, "addOnceToInventory"),
        .. line.ListActions("objectsToReplace"),
        .. line.ValueActions("speedMultiplier"),
        .. line.Name(),
        .. line.ListActions("changeSkills"),
        .. line.ValueActions("clearClassFromAttributes"),
        .. line.ListActions("setTemplateFlags", "removeTemplateFlags"),
        // npc.cpp:1553-1578
        .. SkyPatcherFlags.Read(line, "removeFlags", on: false, BaseFlags),
        .. SkyPatcherFlags.Read(line, "setFlags", on: true, BaseFlags),
        .. line.ValueActions("copyVisualStyle"),
        .. line.ListActions("attackDataToAdd", "attackDataToRemove", "attackDataToChange"),
    ];

    // yes or true sets a flag and no or false clears it, in any case (npc.cpp:529-600)
    private static IEnumerable<Change> Flags(SkyPatcherLineReader line)
    {
        foreach (var (key, flag) in FlagKeys)
        {
            if (YesNo(line.Text.Value(key)) is { } set)
            {
                yield return new SetRecordFlag(flag, set);
            }
        }
        if (PcLevelMult(line) is ({ } name, var level) && YesNo(name) is { } on)
        {
            if (on || level is null)
            {
                yield return new SetRecordFlag(RecordFlagKind.PcLevelMult, on);
            }
            else if (PcLevelMultLevel(line) is null)
            {
                foreach (var carried in line.ListActions("setPcLevelMult"))
                {
                    yield return carried;
                }
            }
        }
    }

    // turned off with a level, an NPC that followed the player's takes that level, which ends the following, when SkyPatcher's ini says to
    // set it directly; otherwise it takes the lower of that and the middle of its calculated range (npc.cpp:545-571), which no change here
    // reproduces
    private static short? PcLevelMultLevel(SkyPatcherLineReader line) =>
        PcLevelMult(line) is (var name, int level) && YesNo(name) == false && PcMultLevelDirectly(line) && level is >= 0 and <= short.MaxValue
            ? (short)level
            : null;

    private static bool PcMultLevelDirectly(SkyPatcherLineReader line) =>
        RuleFormat.Enabled(IniValues.Open(line.Modlist, SkyPatcherFormat.Settings), "iEnableSetLevelDirectlyByPCMult", "Features");

    // word or name=level[~level] entries, repeated: the first name read with whole numbers switches, its first level falls back; a lone
    // word without = is the name (parsetable.h:420-457, 146-150)
    private static (string Name, int? Level)? PcLevelMult(SkyPatcherLineReader line)
    {
        if (line.Text.ListText("setPcLevelMult") is not { } value)
        {
            return null;
        }
        foreach (Match match in MultiData().Matches(value))
        {
            var name = CText.Trim(match.Groups[1].Value);
            if (name == "none")
            {
                break;
            }
            var low = match.Groups[2].Value;
            var high = match.Groups[3].Value is { Length: > 0 } given ? given : low;
            if (CNumbers.Stoi(low).Value is { } level && CNumbers.Stoi(high).Value is not null)
            {
                return (name, (int)level);
            }
        }
        var word = CText.Trim(value);
        return word.Length > 0 && word != "none" && !word.Contains('=', StringComparison.Ordinal) ? (word, null) : null;
    }

    private static bool? YesNo(string? value) => value?.ToUpperInvariant() switch
    {
        "YES" or "TRUE" => true,
        "NO" or "FALSE" => false,
        _ => null,
    };

    // std::stof into the 16-bit level (npc.cpp:1200-1206)
    private static short? Raw(SkyPatcherLineReader line, string key) => NpcLevels.Raw(line.Number(key, CNumbers.Stof));

    // std::stoi into the 16-bit calculated level (npc.cpp:1208-1226)
    private static IEnumerable<Change> CalcLevel(SkyPatcherLineReader line, string key, RecordField field) =>
        line.Number(key, CNumbers.Stoi) is { } value
            ? NpcLevels.Raw(value) is { } level ? [new SetField(field, level)] : line.ValueActions(key)
            : [];

    private static (bool Given, RuleFilter? Group) Guarded(RuleFilter? group) => (group is not null, group is null ? null : RuleFilters.All(NotPlayer, group));

    // female or male in any case asks for the female flag set or clear; any other value tests nothing (npc.cpp:2046-2065, 2234-2237)
    private static TraitIs? Gender(SkyPatcherLineReader line, string key) => line.Text.Value(key)?.ToUpperInvariant() switch
    {
        "FEMALE" => new TraitIs(RecordTrait.Female, "true"),
        "MALE" => new TraitIs(RecordTrait.Female, "false"),
        _ => null,
    };

    // a keyword counts on the NPC or its race as the race patcher left it (npc.cpp:2370-2373, formfilter.cpp holdsKeyword)
    private static AnyOf? Has(SkyPatcherLineReader line, string reference) =>
        line.HasKeyword(reference) is { } has ? new AnyOf([has, new LinkedRecord(RecordLink.Race, "Race", has)]) : null;


    // factionsToAdd=Plugin|ID=rank[~rank], rank clamped to 0-127 (npc.cpp:844-872); an entry without Plugin|ID is skipped by the regex
    // (parsetable.h:461-489); a rank range, rolled in game, carries the key as written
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
        return added;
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

    [GeneratedRegex(@"(\w+)\s*=\s*([\d.]+)(?:\s*~\s*([\d.]+))?", RegexOptions.IgnoreCase | RegexOptions.ECMAScript)]
    private static partial Regex MultiData();
}
