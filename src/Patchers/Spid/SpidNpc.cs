// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Spid;

/// <summary>Whether an entry's filters pass for one NPC's base as the game has it at actor load (LookupFilters.cpp, LookupNPC.cpp): unknown where
/// that is decided per actor or by data only the game works out, possible where a roll decides it.</summary>
internal sealed class SpidNpc
{
    private static readonly FormKey PotentialFollowerFaction = new(ModKey.FromFileName("Skyrim.esm"), 0x05C84D);

    private readonly SpidMatcher _matcher;
    private readonly IRecordContext _npc;
    private readonly IRecordContext? _race;
    private readonly View _now;
    private readonly List<string> _names;
    private readonly Func<string, Verdict> _exact;
    private readonly Func<string, Verdict> _partial;
    private readonly Func<SpidFilterForm, Verdict> _has;

    private View? _possible;

    /// <param name="matcher">What every NPC's filters read.</param>
    /// <param name="npc">The NPC as Edits and earlier frameworks leave it.</param>
    public SpidNpc(SpidMatcher matcher, IRecordContext npc)
    {
        _matcher = matcher;
        _npc = npc;
        _race = matcher.Race(npc);
        _now = new View(npc, Carried(npc, _race));
        _names = Names();
        _exact = Exact;
        _partial = Partial;
        _has = Has;
    }

    /// <summary>Tells the NPC has a keyword SPID gave it, which later lines see.</summary>
    public void Gained(string editorId)
    {
        _now.Keywords.Add(editorId);
        Possible?.Keywords.Add(editorId);
    }

    /// <summary>Tells a roll may give the NPC a keyword, which later lines see.</summary>
    public void MayGain(string editorId) => Possible?.Keywords.Add(editorId);

    // the NPC and its race if every roll comes out right; null while none is made
    private View? Possible
    {
        get
        {
            var npc = _npc.Possible ?? (_race?.Possible is null ? null : _npc);
            return npc is null ? null : ReferenceEquals(_possible?.Npc, npc) ? _possible : _possible = new View(npc, Carried(npc, _race?.Possible ?? _race));
        }
    }

    /// <summary>Whether a line gives the NPC what it distributes; possible at best for one with a chance.</summary>
    // the cheapest and most telling filters first
    public Verdict Matches(SpidResolved entry)
    {
        var strings = entry.Entry.Chance > 0 ? Strings(entry.Entry.Strings) : Verdict.No;
        if (strings == Verdict.No)
        {
            return strings;
        }
        var verdict = entry.Entry.Chance < 1 ? strings.And(Verdict.Possible) : strings;
        verdict = verdict.And(Forms(entry));
        if (verdict == Verdict.No)
        {
            return verdict;
        }
        verdict = verdict.And(Verdicts.Of(Levels, entry.Entry.Levels, _now, Possible));
        return verdict == Verdict.No ? verdict : verdict.And(Verdicts.Of(Traits(entry.Entry.Traits)));
    }

    /// <summary>Whether a change gives the NPC anything it lacks.</summary>
    public Verdict Lacks(Change change) => Verdicts.Lacks(static (v, c) => v.Holds(c), change, _now, Possible);

    /// <summary>Whether giving the NPC a keyword does anything, as neither it nor its race carries one with this editor ID, in any case.</summary>
    public Verdict Lacks(string editorId) => Verdicts.Lacks(static (v, id) => v.Keywords.Contains(id), editorId, _now, Possible);

    /// <summary>Whether the NPC wears an outfit.</summary>
    public Verdict Dressed => Linked(RecordLink.DefaultOutfit, null).Not();

    /// <summary>Tells the NPC's lists changed, so they are read again.</summary>
    public void Changed()
    {
        _now.Changed();
        _possible?.Changed();
    }

    /// <summary>Whether the NPC has a form, its type worked out once.</summary>
    public Verdict Has(FormKey form) => Has(_matcher.Classify(form));

    /// <summary>Whether the NPC has the form, as SPID's form filters and exclusive groups see it (LookupNPC.cpp:126-182).</summary>
    public Verdict Has(SpidFilterForm form) => form.Type switch
    {
        "Faction" => Listed(RecordList.Factions, form.Form),
        "Class" => Linked(RecordLink.Class, form.Form),
        "CombatStyle" => Linked(RecordLink.CombatStyle, form.Form),
        "Race" => Linked(RecordLink.Race, form.Form),
        "Outfit" => Linked(RecordLink.DefaultOutfit, form.Form),
        "Npc" => Verdicts.Of(_npc.FormKey == form.Form || _npc.Link(RecordLink.Template) == form.Form),
        "VoiceType" => Linked(RecordLink.VoiceType, form.Form),
        "Spell" => Listed(RecordList.Spells, form.Form),
        "Armor" => Linked(RecordLink.Skin, form.Form),
        "Perk" => Listed(RecordList.Perks, form.Form),
        "FormList" => AnyMember(form.Form, []),
        "Keyword" => _matcher.Modlist.KeywordEditorId(form.Form) is { } id ? Keyword(id) : Verdict.No,
        SpidFilterForm.PluginType => Verdicts.Of(_npc.FormKey.ModKey.FileName.String.Equals(form.Plugin, StringComparison.OrdinalIgnoreCase)
            || _npc.Link(RecordLink.Template)?.ModKey.FileName.String.Equals(form.Plugin, StringComparison.OrdinalIgnoreCase) == true),
        // a placed actor, a location, or a form of a type not found here
        SpidFilterForm.PerActor => Verdict.Unknown,
        _ => Verdict.No,
    };

    /// <summary>Whether the NPC or its race carries a keyword with this editor ID, in any case.</summary>
    public Verdict Keyword(string editorId) => Verdicts.Of(static (v, id) => v.Keywords.Contains(id), editorId, _now, Possible);

    private Verdict Listed(RecordList list, FormKey form) => Verdicts.Of(static (v, asked) => v.Entries(asked.list)?.Contains(asked.form), (list, form), _now, Possible);

    private Verdict Linked(RecordLink link, FormKey? form) => Verdicts.Of(static (v, asked) => v.Npc.Link(asked.link) == asked.form, (link, form), _now, Possible);

    private HashSet<string> Carried(IRecordContext npc, IRecordContext? race) =>
        [with(StringComparer.OrdinalIgnoreCase), .. KeywordIds(npc), .. race is null ? [] : KeywordIds(race)];

    private IEnumerable<string> KeywordIds(IRecordContext record) =>
        record.Keywords.Select(_matcher.Modlist.KeywordEditorId).OfType<string>().Concat(record.KeywordRefs.OfType<RuntimeKeyword>().Select(k => k.EditorId));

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

    private Verdict Exact(string text)
    {
        foreach (var name in _names)
        {
            if (name.Equals(text, StringComparison.OrdinalIgnoreCase))
            {
                return Verdict.Yes;
            }
        }
        return Keyword(text);
    }

    private Verdict Partial(string text)
    {
        foreach (var name in _names)
        {
            if (name.Contains(text, StringComparison.OrdinalIgnoreCase))
            {
                return Verdict.Yes;
            }
        }
        return Verdicts.Of(static (v, part) => v.CarriesPart(part), text, _now, Possible);
    }

    private Verdict Strings(SpidStrings strings)
    {
        var verdict = All(strings.All, strings.Not, _exact);
        if (verdict != Verdict.No && strings.Match.Count > 0)
        {
            verdict = verdict.And(Any(strings.Match, _exact));
        }
        return verdict != Verdict.No && strings.Any.Count > 0 ? verdict.And(Any(strings.Any, _partial)) : verdict;
    }

    private static Verdict All<T>(IReadOnlyList<T> all, IReadOnlyList<T> not, Func<T, Verdict> test)
    {
        var verdict = Verdict.Yes;
        for (var i = 0; i < all.Count && verdict != Verdict.No; i++)
        {
            verdict = verdict.And(test(all[i]));
        }
        for (var i = 0; i < not.Count && verdict != Verdict.No; i++)
        {
            verdict = verdict.And(test(not[i]).Not());
        }
        return verdict;
    }

    private static Verdict Any<T>(IReadOnlyList<T> any, Func<T, Verdict> test)
    {
        var verdict = Verdict.No;
        for (var i = 0; i < any.Count && verdict != Verdict.Yes; i++)
        {
            verdict = verdict.Or(test(any[i]));
        }
        return verdict;
    }

    private Verdict Forms(SpidResolved entry)
    {
        var verdict = All(entry.All, entry.Not, _has);
        return verdict != Verdict.No && entry.Match.Count > 0 ? verdict.And(Any(entry.Match, _has)) : verdict;
    }

    // any member of a form list, recursively
    private Verdict AnyMember(FormKey list, HashSet<FormKey> seen) =>
        seen.Add(list) ? Any(_matcher.Members(list), m => m.Type == "FormList" ? AnyMember(m.Form, seen) : Has(m)) : Verdict.No;

    // a value range is worked out at runtime; a player-level-relative NPC's level follows the player's
    private static bool? Levels(View view, SpidLevels levels)
    {
        if (levels.Values)
        {
            return null;
        }
        if (levels.Min == 0 && levels.Max == ushort.MaxValue)
        {
            return true;
        }
        return view.Npc.Field(RecordField.Level) is { } level ? level >= levels.Min && level <= levels.Max : null;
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
        bool? Teammate() => _now.Entries(RecordList.Factions)?.Contains(PotentialFollowerFaction) == true ? true : null;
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

    // the NPC in one state, its lists read once until they change
    private sealed class View(IRecordContext npc, HashSet<string> keywords)
    {
        private readonly Dictionary<RecordList, IReadOnlySet<FormKey>?> _entries = [];

        public IRecordContext Npc => npc;

        public HashSet<string> Keywords => keywords;

        public void Changed() => _entries.Clear();

        public IReadOnlySet<FormKey>? Entries(RecordList list)
        {
            if (!_entries.TryGetValue(list, out var entries))
            {
                _entries[list] = entries = npc.Entries(list);
            }
            return entries;
        }

        public bool Holds(Change change) => change switch
        {
            AddEntry add => Entries(add.List)?.Contains(add.Form) == true,
            SetLink set => npc.Link(set.Link) == set.Value,
            _ => false,
        };

        public bool CarriesPart(string text)
        {
            foreach (var keyword in keywords)
            {
                if (keyword.Contains(text, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
