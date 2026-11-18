// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Spid;

/// <summary>Whether an entry's filters pass for an NPC's base as the game has it at actor load (LookupFilters.cpp, LookupNPC.cpp): null where
/// that is decided per actor, by a roll, or by data only the game works out.</summary>
/// <param name="modlist">The load order.</param>
/// <param name="races">Each race as the frameworks before SPID leave it.</param>
/// <param name="editorIds">Whether NPCs' editor IDs exist in game, which takes po3 Tweaks.</param>
internal sealed class SpidMatcher(IModlistContext modlist, IReadOnlyDictionary<FormKey, IRecordContext> races, bool editorIds)
{
    private static readonly FormKey PotentialFollowerFaction = new(ModKey.FromFileName("Skyrim.esm"), 0x05C84D);

    /// <param name="entry">The entry, its filters resolved.</param>
    /// <param name="npc">The NPC as Edits, earlier frameworks and SPID's distributions so far leave it.</param>
    public bool? Matches(SpidResolved entry, IRecordContext npc)
    {
        var keywords = KeywordIds(npc);
        bool? result = entry.Entry.Chance >= 1 ? true : null;
        return And(result, () => Strings(entry.Entry.Strings, npc, keywords), () => Forms(entry, npc), () => Levels(entry.Entry.Levels, npc),
            () => Traits(entry.Entry.Traits, npc));
    }

    /// <summary>The editor IDs of the keywords the NPC and its race carry, in any case.</summary>
    public HashSet<string> KeywordIds(IRecordContext npc)
    {
        IEnumerable<string?> Of(IRecordContext record) => record is EffectiveContext effective
            ? effective.KeywordRefs.Select(k => k switch { KeywordForm f => modlist.KeywordEditorId(f.FormKey), RuntimeKeyword r => r.EditorId, _ => null })
            : record.Keywords.Select(modlist.KeywordEditorId);
        var race = npc.Link(RecordLink.Race) is { } key ? races.GetValueOrDefault(key) : null;
        return [with(StringComparer.OrdinalIgnoreCase), .. Of(npc).Concat(race is null ? [] : Of(race)).OfType<string>()];
    }

    private bool? Strings(SpidStrings strings, IRecordContext npc, HashSet<string> keywords)
    {
        var names = Names(npc);
        bool Exact(string s) => keywords.Contains(s) || names.Contains(s, StringComparer.OrdinalIgnoreCase);
        bool Partial(string s) => keywords.Concat(names).Any(n => n.Contains(s, StringComparison.OrdinalIgnoreCase));
        return strings.All.All(Exact) && !strings.Not.Any(Exact) && (strings.Match.Count == 0 || strings.Match.Any(Exact)) && (strings.Any.Count == 0 || strings.Any.Any(Partial));
    }

    // the base's name and the editor IDs of its "IDs": itself and its template
    private List<string> Names(IRecordContext npc)
    {
        List<string> names = [];
        if (npc.Name is { } name)
        {
            names.Add(name);
        }
        if (editorIds)
        {
            if (npc.EditorId is { } own)
            {
                names.Add(own);
            }
            if (npc.Link(RecordLink.Template) is { } template && (modlist.Record(template, "Npc") ?? modlist.Record(template, "LeveledNpc"))?.EditorId is { } templateId)
            {
                names.Add(templateId);
            }
        }
        return names;
    }

    private bool? Forms(SpidResolved entry, IRecordContext npc)
    {
        var all = entry.All.Select(f => Has(f, npc)).ToList();
        var not = entry.Not.Select(f => Has(f, npc)).ToList();
        var match = entry.Match.Select(f => Has(f, npc)).ToList();
        bool? AllPass() => all.Contains(false) ? false : all.Contains(null) ? null : true;
        bool? NotPass() => not.Contains(true) ? false : not.Contains(null) ? null : true;
        bool? MatchPass() => match.Count == 0 || match.Contains(true) ? true : match.Contains(null) ? null : false;
        return And(AllPass(), NotPass, MatchPass);
    }

    /// <summary>Whether the NPC has the form, as SPID's form filters and exclusive groups see it (LookupNPC.cpp:126-182).</summary>
    public bool? Has(SpidFilterForm form, IRecordContext npc) => form.Type switch
    {
        "Faction" => npc.Entries(RecordList.Factions)?.Contains(form.Form),
        "Class" => npc.Link(RecordLink.Class) == form.Form,
        "CombatStyle" => npc.Link(RecordLink.CombatStyle) == form.Form,
        "Race" => npc.Link(RecordLink.Race) == form.Form,
        "Outfit" => npc.Link(RecordLink.DefaultOutfit) == form.Form,
        "Npc" => npc.FormKey == form.Form || npc.Link(RecordLink.Template) == form.Form,
        "VoiceType" => npc.Link(RecordLink.VoiceType) == form.Form,
        "Spell" => npc.Entries(RecordList.Spells)?.Contains(form.Form),
        "Armor" => npc.Link(RecordLink.Skin) == form.Form,
        "Perk" => npc.Entries(RecordList.Perks)?.Contains(form.Form),
        "FormList" => AnyMember(form.Form, npc, []),
        SpidFilterForm.PluginType => npc.FormKey.ModKey.FileName.String.Equals(form.Plugin, StringComparison.OrdinalIgnoreCase)
            || npc.Link(RecordLink.Template)?.ModKey.FileName.String.Equals(form.Plugin, StringComparison.OrdinalIgnoreCase) == true,
        // a placed actor, a location, or a form of a type SPID never matches
        SpidFilterForm.PerActor => null,
        _ => false,
    };

    // any member of a form list, recursively
    private bool? AnyMember(FormKey list, IRecordContext npc, HashSet<FormKey> seen)
    {
        if (!seen.Add(list) || modlist.Record(list, "FormList")?.Record is not IFormListGetter found)
        {
            return false;
        }
        bool? result = false;
        foreach (var member in found.Items.Select(i => i.FormKey))
        {
            var has = SpidFilterForm.Classify(member, modlist) is { Type: "FormList" } ? AnyMember(member, npc, seen) : Has(SpidFilterForm.Classify(member, modlist), npc);
            if (has == true)
            {
                return true;
            }
            result = has is null ? null : result;
        }
        return result;
    }

    // a skill range comes from class and level at runtime; a player-level-relative NPC's level follows the player's
    private static bool? Levels(SpidLevels levels, IRecordContext npc)
    {
        if (levels.Skills)
        {
            return null;
        }
        if (levels.Min == 0 && levels.Max == ushort.MaxValue)
        {
            return true;
        }
        return npc.Field(RecordField.Level) is { } level ? level >= levels.Min && level <= levels.Max : null;
    }

    private bool? Traits(SpidTraits traits, IRecordContext npc)
    {
        bool? Is(bool? wanted, Func<bool?> actual) => wanted is not { } want ? true : actual() is { } value ? value == want : null;
        bool? Trait(RecordTrait trait) => npc.Trait(trait) is { } value ? value == "true" : null;
        bool? Child()
        {
            var race = npc.Link(RecordLink.Race) is { } key ? races.GetValueOrDefault(key) : null;
            return race is null ? null : race.Trait(RecordTrait.Child) == "true" || race.EditorId?.Contains("RaceChild", StringComparison.Ordinal) == true;
        }
        // a teammate by the follower faction is known; one by the player's doing is not
        bool? Teammate() => npc.Entries(RecordList.Factions)?.Contains(PotentialFollowerFaction) == true ? true : null;
        return And(Is(traits.Female, () => Trait(RecordTrait.Female)), () => Is(traits.Unique, () => Trait(RecordTrait.Unique)),
            () => Is(traits.Summonable, () => Trait(RecordTrait.Summonable)), () => Is(traits.Child, Child), () => Is(traits.Teammate, Teammate),
            () => traits.Leveled is null ? true : null, () => traits.Dead is null ? true : null);
    }

    // false wins at once; otherwise null when any is null
    private static bool? And(bool? first, params Func<bool?>[] rest)
    {
        var result = first;
        if (result == false)
        {
            return false;
        }
        foreach (var next in rest)
        {
            var value = next();
            if (value == false)
            {
                return false;
            }
            result = result is null || value is null ? null : true;
        }
        return result;
    }
}
