// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Patchers.Kid;

/// <summary>One entry of a KID filter field.</summary>
internal abstract record KidFilter
{
    public abstract bool Matches(KidRecord record);
}

/// <summary>A form: the record itself, or a keyword it carries.</summary>
internal sealed record FormFilter(FormKey Form) : KidFilter
{
    public override bool Matches(KidRecord record) => record.Record.FormKey == Form || record.Has(Form);
}

/// <summary>A keyword KID created, by editor ID.</summary>
internal sealed record RuntimeKeywordFilter(string EditorId) : KidFilter
{
    public override bool Matches(KidRecord record) => record.HasRuntime(EditorId);
}

/// <summary>Any form a plugin defines, by file name.</summary>
internal sealed record PluginFilter(string Plugin) : KidFilter
{
    public override bool Matches(KidRecord record) => record.Record.FormKey.ModKey.FileName.String.Equals(Plugin, StringComparison.OrdinalIgnoreCase);
}

/// <summary>The editor ID or name, whole and case-insensitive.</summary>
internal sealed record ExactString(string Text) : KidFilter
{
    private readonly string _lowered = KidText.Lower(Text);

    public override bool Matches(KidRecord record) => record.EditorId == _lowered || record.Name == _lowered;
}

/// <summary>Part of the editor ID, the name, or a keyword's editor ID.</summary>
/// <remarks>KID lowercases the text but not keyword editor IDs, so a keyword matches only through its lower-case part.</remarks>
internal sealed record PartialString(string Text) : KidFilter
{
    private readonly string _lowered = KidText.Lower(Text);

    public override bool Matches(KidRecord record) => record.SearchText().Contains(_lowered, StringComparison.Ordinal);
}

/// <summary>A filter entry, negated when it starts with <c>-</c>.</summary>
internal sealed record KidEntry(KidFilter Filter, bool Negated, bool Partial)
{
    public bool Holds(KidRecord record) => Filter.Matches(record) != Negated;
}

/// <summary>A filter field: AND groups, then the rest, which KID combines with AND.</summary>
internal sealed class KidFilters(IReadOnlyList<IReadOnlyList<KidEntry>> andGroups, IReadOnlyList<KidEntry> any)
{
    /// <summary>Whether matching can change as keywords are added: a keyword or a keyword editor ID is looked at.</summary>
    /// <param name="isKeyword">Whether a form is a keyword.</param>
    public bool WatchesKeywords(Func<FormKey, bool> isKeyword) =>
        andGroups.SelectMany(g => g).Concat(any).Any(e => e.Filter switch
        {
            FormFilter form => isKeyword(form.Form),
            RuntimeKeywordFilter or PartialString => true,
            _ => false,
        });

    /// <summary>When the filters only name records by form, those records; no other record can match.</summary>
    /// <param name="isKeyword">Whether a form is a keyword, which a record carries rather than is.</param>
    public IReadOnlyList<FormKey>? OnlyRecords(Func<FormKey, bool> isKeyword) =>
        andGroups.Count == 0 && any.Count > 0 && any.All(e => !e.Negated && !e.Partial && e.Filter is FormFilter form && !isKeyword(form.Form))
            ? [.. any.Select(e => ((FormFilter)e.Filter).Form)]
            : null;

    public static readonly KidFilters None = new([], []);

    /// <summary>Exact entries, one of which must hold for a match; empty when there are none.</summary>
    public IReadOnlyList<KidFilter> Required => _exact;

    private readonly KidEntry[][] _andGroups = [.. andGroups.Select(g => g.ToArray())];
    private readonly KidFilter[] _excluded = [.. any.Where(e => e.Negated).Select(e => e.Filter)];
    private readonly KidFilter[] _exact = [.. any.Where(e => !e.Negated && !e.Partial).Select(e => e.Filter)];
    private readonly KidFilter[] _partial = [.. any.Where(e => !e.Negated && e.Partial).Select(e => e.Filter)];

    // loops rather than LINQ: this runs for every candidate rule on every record
    public bool Matches(KidRecord record)
    {
        if (_andGroups.Length > 0 && !AnyGroupHolds(record))
        {
            return false;
        }
        foreach (var filter in _excluded)
        {
            if (filter.Matches(record))
            {
                return false;
            }
        }
        return (_exact.Length == 0 || AnyMatches(_exact, record)) && (_partial.Length == 0 || AnyMatches(_partial, record));
    }

    private bool AnyGroupHolds(KidRecord record)
    {
        foreach (var group in _andGroups)
        {
            var holds = true;
            foreach (var entry in group)
            {
                if (!entry.Holds(record))
                {
                    holds = false;
                    break;
                }
            }
            if (holds)
            {
                return true;
            }
        }
        return false;
    }

    private static bool AnyMatches(KidFilter[] filters, KidRecord record)
    {
        foreach (var filter in filters)
        {
            if (filter.Matches(record))
            {
                return true;
            }
        }
        return false;
    }
}
