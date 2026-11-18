// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Spid;

/// <summary>Whether an entry's filters pass for one NPC's base as the game has it at actor load (LookupFilters.cpp, LookupNPC.cpp): null where
/// that is decided per actor, by a roll, or by data only the game works out.</summary>
internal sealed class SpidNpc
{
    private static readonly FormKey PotentialFollowerFaction = new(ModKey.FromFileName("Skyrim.esm"), 0x05C84D);

    private readonly SpidMatcher _matcher;
    private readonly IRecordContext _npc;
    private readonly IRecordContext? _race;
    private readonly HashSet<string> _keywords;
    private readonly List<string> _names;
    private readonly Dictionary<RecordList, IReadOnlySet<FormKey>?> _entries = [];
    private readonly Func<string, bool> _exact;
    private readonly Func<string, bool> _partial;

    /// <param name="matcher">What every NPC's filters read.</param>
    /// <param name="npc">The NPC as Edits and earlier frameworks leave it.</param>
    public SpidNpc(SpidMatcher matcher, IRecordContext npc)
    {
        _matcher = matcher;
        _npc = npc;
        _race = matcher.Race(npc);
        _keywords = [with(StringComparer.OrdinalIgnoreCase), .. KeywordIds(npc), .. _race is null ? [] : KeywordIds(_race)];
        _names = Names();
        _exact = Exact;
        _partial = Partial;
    }

    /// <summary>Whether the NPC or its race carries a keyword with this editor ID, in any case.</summary>
    public bool HasKeyword(string editorId) => _keywords.Contains(editorId);

    /// <summary>Tells the NPC has a keyword SPID gave it, which later lines see.</summary>
    public void Gained(string editorId) => _keywords.Add(editorId);

    // the cheapest and most telling filters first; any false ends it, else any undecided one makes it undecided
    public bool? Matches(SpidResolved entry)
    {
        if (!Strings(entry.Entry.Strings))
        {
            return false;
        }
        var undecided = entry.Entry.Chance < 1;
        foreach (var result in (ReadOnlySpan<bool?>)[Forms(entry), Levels(entry.Entry.Levels), Traits(entry.Entry.Traits)])
        {
            if (result == false)
            {
                return false;
            }
            undecided |= result is null;
        }
        return undecided ? null : true;
    }

    /// <summary>Whether the NPC already has what a change gives it.</summary>
    public bool Holds(Change change) => change switch
    {
        AddEntry add => Entries(add.List)?.Contains(add.Form) == true,
        SetLink set => _npc.Link(set.Link) == set.Value,
        _ => false,
    };

    /// <summary>Tells the NPC's lists changed, so they are read again.</summary>
    public void Changed() => _entries.Clear();

    /// <summary>Whether the NPC has a form, its type worked out once.</summary>
    public bool? Has(FormKey form) => Has(_matcher.Classify(form));

    /// <summary>Whether the NPC has the form, as SPID's form filters and exclusive groups see it (LookupNPC.cpp:126-182).</summary>
    public bool? Has(SpidFilterForm form) => form.Type switch
    {
        "Faction" => Entries(RecordList.Factions)?.Contains(form.Form),
        "Class" => _npc.Link(RecordLink.Class) == form.Form,
        "CombatStyle" => _npc.Link(RecordLink.CombatStyle) == form.Form,
        "Race" => _npc.Link(RecordLink.Race) == form.Form,
        "Outfit" => _npc.Link(RecordLink.DefaultOutfit) == form.Form,
        "Npc" => _npc.FormKey == form.Form || _npc.Link(RecordLink.Template) == form.Form,
        "VoiceType" => _npc.Link(RecordLink.VoiceType) == form.Form,
        "Spell" => Entries(RecordList.Spells)?.Contains(form.Form),
        "Armor" => _npc.Link(RecordLink.Skin) == form.Form,
        "Perk" => Entries(RecordList.Perks)?.Contains(form.Form),
        "FormList" => AnyMember(form.Form, []),
        "Keyword" => _matcher.Modlist.KeywordEditorId(form.Form) is { } id && HasKeyword(id),
        SpidFilterForm.PluginType => _npc.FormKey.ModKey.FileName.String.Equals(form.Plugin, StringComparison.OrdinalIgnoreCase)
            || _npc.Link(RecordLink.Template)?.ModKey.FileName.String.Equals(form.Plugin, StringComparison.OrdinalIgnoreCase) == true,
        // a placed actor, a location, or a form of a type not found here
        SpidFilterForm.PerActor => null,
        _ => false,
    };

    private IReadOnlySet<FormKey>? Entries(RecordList list)
    {
        if (!_entries.TryGetValue(list, out var entries))
        {
            _entries[list] = entries = _npc.Entries(list);
        }
        return entries;
    }

    private IEnumerable<string> KeywordIds(IRecordContext record) => (record is EffectiveContext effective
        ? effective.KeywordRefs.Select(k => k switch { KeywordForm f => _matcher.Modlist.KeywordEditorId(f.FormKey), RuntimeKeyword r => r.EditorId, _ => null })
        : record.Keywords.Select(_matcher.Modlist.KeywordEditorId)).OfType<string>();

    // the base's name and the editor IDs of its "IDs": itself and its template
    private List<string> Names()
    {
        List<string> names = [];
        if (_npc.Name is { } name)
        {
            names.Add(name);
        }
        if (_matcher.EditorIds)
        {
            if (_npc.EditorId is { } own)
            {
                names.Add(own);
            }
            if (_npc.Link(RecordLink.Template) is { } template
                && (_matcher.Modlist.Record(template, "Npc") ?? _matcher.Modlist.Record(template, "LeveledNpc"))?.EditorId is { } templateId)
            {
                names.Add(templateId);
            }
        }
        return names;
    }

    private bool Exact(string text)
    {
        if (_keywords.Contains(text))
        {
            return true;
        }
        foreach (var name in _names)
        {
            if (name.Equals(text, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    private bool Partial(string text)
    {
        foreach (var keyword in _keywords)
        {
            if (keyword.Contains(text, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        foreach (var name in _names)
        {
            if (name.Contains(text, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    private bool Strings(SpidStrings strings)
    {
        foreach (var text in strings.All)
        {
            if (!Exact(text))
            {
                return false;
            }
        }
        foreach (var text in strings.Not)
        {
            if (Exact(text))
            {
                return false;
            }
        }
        return (strings.Match.Count == 0 || Any(strings.Match, _exact)) && (strings.Any.Count == 0 || Any(strings.Any, _partial));
    }

    private static bool Any(IReadOnlyList<string> texts, Func<string, bool> test)
    {
        foreach (var text in texts)
        {
            if (test(text))
            {
                return true;
            }
        }
        return false;
    }

    private bool? Forms(SpidResolved entry)
    {
        var undecided = false;
        foreach (var form in entry.All)
        {
            var has = Has(form);
            if (has == false)
            {
                return false;
            }
            undecided |= has is null;
        }
        foreach (var form in entry.Not)
        {
            var has = Has(form);
            if (has == true)
            {
                return false;
            }
            undecided |= has is null;
        }
        if (entry.Match.Count > 0)
        {
            var unknown = false;
            foreach (var form in entry.Match)
            {
                var has = Has(form);
                if (has == true)
                {
                    return undecided ? null : true;
                }
                unknown |= has is null;
            }
            return unknown ? null : false;
        }
        return undecided ? null : true;
    }

    // any member of a form list, recursively
    private bool? AnyMember(FormKey list, HashSet<FormKey> seen)
    {
        if (!seen.Add(list))
        {
            return false;
        }
        bool? result = false;
        foreach (var member in _matcher.Members(list))
        {
            var has = member.Type == "FormList" ? AnyMember(member.Form, seen) : Has(member);
            if (has == true)
            {
                return true;
            }
            result = has is null ? null : result;
        }
        return result;
    }

    // a skill range comes from class and level at runtime; a player-level-relative NPC's level follows the player's
    private bool? Levels(SpidLevels levels)
    {
        if (levels.Skills)
        {
            return null;
        }
        if (levels.Min == 0 && levels.Max == ushort.MaxValue)
        {
            return true;
        }
        return _npc.Field(RecordField.Level) is { } level ? level >= levels.Min && level <= levels.Max : null;
    }

    private bool? Traits(SpidTraits traits)
    {
        if (traits == SpidTraits.None)
        {
            return true;
        }
        static bool? Is(bool? wanted, bool? actual) => wanted is not { } want ? true : actual is { } value ? value == want : null;
        bool? Trait(RecordTrait trait) => _npc.Trait(trait) is { } value ? value == "true" : null;
        bool? Child() => _race is null ? null : _race.Trait(RecordTrait.Child) == "true" || _race.EditorId?.Contains("RaceChild", StringComparison.Ordinal) == true;
        // a teammate by the follower faction is known; one by the player's doing is not
        bool? Teammate() => Entries(RecordList.Factions)?.Contains(PotentialFollowerFaction) == true ? true : null;
        var undecided = false;
        foreach (var result in (ReadOnlySpan<bool?>)
        [
            Is(traits.Female, traits.Female is null ? null : Trait(RecordTrait.Female)),
            Is(traits.Unique, traits.Unique is null ? null : Trait(RecordTrait.Unique)),
            Is(traits.Summonable, traits.Summonable is null ? null : Trait(RecordTrait.Summonable)),
            Is(traits.Child, traits.Child is null ? null : Child()),
            Is(traits.Teammate, traits.Teammate is null ? null : Teammate()),
            traits.Leveled is null ? true : null,
            traits.Dead is null ? true : null,
        ])
        {
            if (result == false)
            {
                return false;
            }
            undecided |= result is null;
        }
        return undecided ? null : true;
    }
}
