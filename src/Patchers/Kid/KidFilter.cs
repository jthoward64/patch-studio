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

    public override bool Matches(KidRecord record) =>
        record.EditorId.Contains(_lowered, StringComparison.Ordinal)
        || record.Name.Contains(_lowered, StringComparison.Ordinal)
        || record.KeywordEditorIds.Any(k => k.Contains(_lowered, StringComparison.Ordinal));
}

/// <summary>A filter entry, negated when it starts with <c>-</c>.</summary>
internal sealed record KidEntry(KidFilter Filter, bool Negated, bool Partial)
{
    public bool Holds(KidRecord record) => Filter.Matches(record) != Negated;
}

/// <summary>A filter field: AND groups, then the rest, which KID combines with AND.</summary>
internal sealed class KidFilters(IReadOnlyList<IReadOnlyList<KidEntry>> andGroups, IReadOnlyList<KidEntry> any)
{
    public static readonly KidFilters None = new([], []);

    private readonly KidFilter[] _excluded = [.. any.Where(e => e.Negated).Select(e => e.Filter)];
    private readonly KidFilter[] _exact = [.. any.Where(e => !e.Negated && !e.Partial).Select(e => e.Filter)];
    private readonly KidFilter[] _partial = [.. any.Where(e => !e.Negated && e.Partial).Select(e => e.Filter)];

    public bool Matches(KidRecord record) =>
        (andGroups.Count == 0 || andGroups.Any(g => g.All(e => e.Holds(record))))
        && !_excluded.Any(f => f.Matches(record))
        && (_exact.Length == 0 || _exact.Any(f => f.Matches(record)))
        && (_partial.Length == 0 || _partial.Any(f => f.Matches(record)));
}
