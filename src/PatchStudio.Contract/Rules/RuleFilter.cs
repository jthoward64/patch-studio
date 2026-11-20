// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.Contract.Rules;

/// <summary>A filter compiled against one modlist: whether a record matches; null when that cannot be told.</summary>
/// <param name="record">The record as the rules before this one leave it.</param>
public delegate bool? RecordMatch(EffectiveContext record);

/// <summary>Which records a rule changes, with the exact meaning of the framework it was read from.</summary>
/// <remarks>Matching is three-valued: null where a record cannot be told apart without running the game, such as a chance roll.</remarks>
public closed record RuleFilter
{
    /// <summary>Whether the record matches; null when that cannot be told.</summary>
    /// <param name="record">The record as the rules before this one leave it.</param>
    /// <param name="modlist">Resolves keywords' editor IDs.</param>
    /// <remarks>Compiles the filter each time; a layer matching many records compiles it once through <see cref="Compile"/>.</remarks>
    public bool? Matches(IRecordContext record, IModlistContext modlist) =>
        Compile(modlist)(EffectiveContext.From(record, modlist));

    /// <summary>The filter as a function of the record, its names resolved in the modlist once.</summary>
    public abstract RecordMatch Compile(IModlistContext modlist);

    /// <summary>Whether any record can match; false for a filter that is never decided true, such as one only the game can tell.</summary>
    public bool CanMatch => Outcomes().True;

    /// <summary>Roughly how much a match costs, so cheaper filters run first where order cannot change the result.</summary>
    internal abstract int Cost();

    /// <summary>Whether matching can ever give true, and whether it can ever give false.</summary>
    internal virtual (bool True, bool False) Outcomes() => (true, true);
}

/// <summary>Every filter matches; with none, every record does.</summary>
public sealed record AllOf(IReadOnlyList<RuleFilter> Filters) : RuleFilter
{
    // worked out on first use; a copy leaves it behind, as `with` can change what it is worked out from
    private int _hash;

    private AllOf(AllOf original) : base(original) => Filters = original.Filters;

    /// <inheritdoc/>
    public override RecordMatch Compile(IModlistContext modlist)
    {
        // false wins over null whichever comes first, so order changes only the time taken
        var filters = Flat(this).OrderBy(f => f.Cost()).Select(f => f.Compile(modlist)).ToArray();
        return filters.Length switch
        {
            0 => static _ => true,
            1 => filters[0],
            _ => record => All(filters, record),
        };
    }

    internal override int Cost() => Filters.Sum(f => f.Cost());

    internal override (bool True, bool False) Outcomes() =>
        (Filters.All(f => f.Outcomes().True), Filters.Any(f => f.Outcomes().False));

    /// <inheritdoc/>
    public bool Equals(AllOf? other) =>
        ReferenceEquals(this, other) || (other is not null && GetHashCode() == other.GetHashCode() && Filters.SequenceEqual(other.Filters));

    /// <inheritdoc/>
    public override int GetHashCode() =>
        _hash != 0 ? _hash : _hash = Filters.Aggregate(Filters.Count, (hash, filter) => HashCode.Combine(hash, filter));

    // nested ones joined into one, as they mean the same
    private static IEnumerable<RuleFilter> Flat(AllOf all) => all.Filters.SelectMany(f => f is AllOf inner ? Flat(inner) : [f]);

    private static bool? All(RecordMatch[] filters, EffectiveContext record)
    {
        bool? result = true;
        foreach (var filter in filters)
        {
            switch (filter(record))
            {
                case false:
                    return false;
                case null:
                    result = null;
                    break;
                case true:
                    break;
            }
        }
        return result;
    }
}

/// <summary>At least one filter matches; with none, no record does.</summary>
public sealed record AnyOf(IReadOnlyList<RuleFilter> Filters) : RuleFilter
{
    // worked out on first use; a copy leaves it behind, as `with` can change what it is worked out from
    private int _hash;

    private AnyOf(AnyOf original) : base(original) => Filters = original.Filters;

    /// <inheritdoc/>
    public override RecordMatch Compile(IModlistContext modlist)
    {
        var flat = Flat(this).ToList();
        var filters = new List<RecordMatch>();
        // forms, loaded keywords and effects' loaded keywords each checked as one set
        var forms = flat.OfType<FormIs>().Select(f => f.Form).ToHashSet();
        if (forms.Count > 0)
        {
            filters.Add(record => forms.Contains(record.FormKey));
        }
        var keywords = flat.OfType<HasKeyword>().Select(f => f.Keyword).OfType<KeywordForm>().Select(k => k.FormKey).ToHashSet();
        if (keywords.Count > 0)
        {
            filters.Add(record => record.HasAnyKeyword(keywords));
        }
        var effects = flat.OfType<EffectHasKeyword>().Select(f => f.Keyword).OfType<KeywordForm>().Select(k => k.FormKey).ToArray();
        if (effects.Length > 0)
        {
            filters.Add(record => record.EffectKeywords is { } carried ? Carries(carried, effects) : null);
        }
        // true wins over null whichever comes first, so order changes only the time taken
        filters.AddRange(flat.Where(f => f is not (FormIs or HasKeyword { Keyword: KeywordForm } or EffectHasKeyword { Keyword: KeywordForm }))
            .OrderBy(f => f.Cost())
            .Select(f => f.Compile(modlist)));
        var compiled = filters.ToArray();
        return compiled.Length switch
        {
            0 => static _ => false,
            1 => compiled[0],
            _ => record => Any(compiled, record),
        };
    }

    internal override int Cost() => Filters.Sum(f => f.Cost());

    internal override (bool True, bool False) Outcomes() =>
        (Filters.Any(f => f.Outcomes().True), Filters.All(f => f.Outcomes().False));

    /// <inheritdoc/>
    public bool Equals(AnyOf? other) =>
        ReferenceEquals(this, other) || (other is not null && GetHashCode() == other.GetHashCode() && Filters.SequenceEqual(other.Filters));

    /// <inheritdoc/>
    public override int GetHashCode() =>
        _hash != 0 ? _hash : _hash = Filters.Aggregate(Filters.Count, (hash, filter) => HashCode.Combine(hash, filter));

    private static bool Carries(IReadOnlySet<Mutagen.Bethesda.Plugins.FormKey> carried, Mutagen.Bethesda.Plugins.FormKey[] keywords)
    {
        if (carried.Count > 0)
        {
            foreach (var keyword in keywords)
            {
                if (carried.Contains(keyword))
                {
                    return true;
                }
            }
        }
        return false;
    }

    // nested ones joined into one, as they mean the same
    private static IEnumerable<RuleFilter> Flat(AnyOf any) => any.Filters.SelectMany(f => f is AnyOf inner ? Flat(inner) : [f]);

    private static bool? Any(RecordMatch[] filters, EffectiveContext record)
    {
        bool? result = false;
        foreach (var filter in filters)
        {
            switch (filter(record))
            {
                case true:
                    return true;
                case null:
                    result = null;
                    break;
                case false:
                    break;
            }
        }
        return result;
    }
}

/// <summary>The filter does not match.</summary>
public sealed record Negated(RuleFilter Filter) : RuleFilter
{
    /// <inheritdoc/>
    public override RecordMatch Compile(IModlistContext modlist)
    {
        var filter = Filter.Compile(modlist);
        return record => !filter(record);
    }

    internal override int Cost() => Filter.Cost();

    internal override (bool True, bool False) Outcomes()
    {
        var (canBeTrue, canBeFalse) = Filter.Outcomes();
        return (canBeFalse, canBeTrue);
    }
}

/// <summary>What leaf filters cost to match, cheapest first.</summary>
internal static class FilterCost
{
    public const int Identity = 0;
    public const int Lookup = 1;
    public const int Derived = 2;
    public const int Text = 3;

    // undecided ones come last, so a decided false or true ends the match before them
    public const int Undecided = 4;
}
