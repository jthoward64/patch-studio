// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Patchers.Scourge;

/// <summary>One filter of a SCOURGE YAML file, its forms as the game found them.</summary>
/// <param name="GlobalString">The name of the Global set it rolls from.</param>
/// <param name="Source">Where its name is.</param>
/// <param name="Forms">Base NPCs that match whatever else the filter asks.</param>
/// <param name="Races">Races one of which an NPC is of.</param>
/// <param name="Factions">Factions an NPC is in, every one.</param>
/// <param name="Keywords">Keywords an NPC carries, every one.</param>
/// <param name="Male">Whether men match; null where SCOURGE leaves it undefined.</param>
/// <param name="Female">Whether women match; null where SCOURGE leaves it undefined.</param>
/// <param name="Mults">What each stat's roll is multiplied by.</param>
internal sealed record ScourgeFilter(
    string GlobalString,
    RuleSource Source,
    IReadOnlyList<FormKey> Forms,
    IReadOnlyList<FormKey> Races,
    IReadOnlyList<FormKey> Factions,
    IReadOnlyList<FormKey> Keywords,
    bool? Male,
    bool? Female,
    IReadOnlyDictionary<NpcStat, double> Mults)
{
    /// <summary>Whether SCOURGE keeps it: a filter with no Forms, Races, Factions or Keywords is dropped.</summary>
    public bool Kept => Forms.Count > 0 || HasConditions;

    /// <summary>Which NPCs it matches (PapyrusManager.cpp BuildValueList): one of its Forms, or failing that every other condition it has.</summary>
    public RuleFilter Filter
    {
        get
        {
            var forms = new AnyOf([.. Forms.Select(f => new FormIs(f))]);
            return Forms.Count == 0 ? Conditions() : HasConditions ? new AnyOf([forms, Conditions()]) : forms;
        }
    }

    private bool HasConditions => Races.Count > 0 || Factions.Count > 0 || Keywords.Count > 0;

    private AllOf Conditions() => new(
    [
        .. Races.Count > 0 ? [new AnyOf([.. Races.Select(r => new LinksTo(RecordLink.Race, r))])] : Array.Empty<RuleFilter>(),
        .. Factions.Select(f => new InList(RecordList.Factions, f)),
        .. Keywords.Select(k => new HasKeyword(new KeywordForm(k))),
        .. Male == true && Female == true ? [] : new[] { Gender() },
    ]);

    // a gender left undefined is decided by memory SCOURGE never set, so a filter is undecided for it
    private AnyOf Gender() => new([.. Sex("false", Male), .. Sex("true", Female)]);

    private static IEnumerable<RuleFilter> Sex(string female, bool? matches) => matches switch
    {
        true => [new TraitIs(RecordTrait.Female, female)],
        null => [new AllOf([new TraitIs(RecordTrait.Female, female), new FrameworkFilter(ScourgeFramework.Identity.Id, "Gender", female)])],
        false => [],
    };
}
