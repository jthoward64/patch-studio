// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Rules;

/// <summary>Which records a rule changes, with the exact meaning of the framework it was read from.</summary>
/// <remarks>Matching is three-valued: null where a record cannot be told apart without running the game, such as a chance roll.</remarks>
public closed record RuleFilter
{
    /// <summary>Whether the record matches; null when that cannot be told.</summary>
    /// <param name="record">The record as the rules before this one leave it.</param>
    /// <param name="modlist">Resolves keywords' editor IDs.</param>
    public abstract bool? Matches(IRecordContext record, IModlistContext modlist);
}

/// <summary>Every filter matches; with none, every record does.</summary>
public sealed record AllOf(IReadOnlyList<RuleFilter> Filters) : RuleFilter
{
    private readonly RuleFilter[] _filters = [.. Filters];

    /// <inheritdoc/>
    public override bool? Matches(IRecordContext record, IModlistContext modlist)
    {
        bool? result = true;
        foreach (var filter in _filters)
        {
            switch (filter.Matches(record, modlist))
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

    /// <inheritdoc/>
    public bool Equals(AllOf? other) => other is not null && Filters.SequenceEqual(other.Filters);

    /// <inheritdoc/>
    public override int GetHashCode() => Filters.Count;
}

/// <summary>At least one filter matches; with none, no record does.</summary>
public sealed record AnyOf(IReadOnlyList<RuleFilter> Filters) : RuleFilter
{
    private readonly RuleFilter[] _filters = [.. Filters];

    /// <inheritdoc/>
    public override bool? Matches(IRecordContext record, IModlistContext modlist)
    {
        bool? result = false;
        foreach (var filter in _filters)
        {
            switch (filter.Matches(record, modlist))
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

    /// <inheritdoc/>
    public bool Equals(AnyOf? other) => other is not null && Filters.SequenceEqual(other.Filters);

    /// <inheritdoc/>
    public override int GetHashCode() => Filters.Count;
}

/// <summary>The filter does not match.</summary>
public sealed record Negated(RuleFilter Filter) : RuleFilter
{
    /// <inheritdoc/>
    public override bool? Matches(IRecordContext record, IModlistContext modlist) => !Filter.Matches(record, modlist);
}
