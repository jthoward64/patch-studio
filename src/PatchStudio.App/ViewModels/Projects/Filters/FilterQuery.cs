// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>A filter typed into the search as <c>kind:value</c>, such as <c>race:nord</c>, or <c>-kw:ArmorHeavy</c> turned around.</summary>
internal static class FilterQuery
{
    /// <summary>Whether the text starts with a kind's prefix, so it is a filter being typed rather than a search.</summary>
    public static bool Prefixed(string text) => Split(text) is not null;

    /// <returns>The one value on offer the text names, matched by whole name, else by the start of one, else by a part of one; null when none or several do.</returns>
    /// <param name="text">What was typed.</param>
    /// <param name="offers">Every value on offer.</param>
    public static (FilterOffer Offer, bool Negated)? Parse(string text, IReadOnlyList<FilterOffer> offers)
    {
        if (Split(text) is not var (kind, value, negated))
        {
            return null;
        }
        List<FilterOffer> ofKind = [.. offers.Where(o => o.Kind == kind)];
        Func<FilterOffer, bool>[] matches =
        [
            o => string.Equals(o.Name, value, StringComparison.OrdinalIgnoreCase),
            o => o.Name.StartsWith(value, StringComparison.OrdinalIgnoreCase),
            o => o.Name.Contains(value, StringComparison.OrdinalIgnoreCase),
        ];
        // a looser match is tried only while none is found
        return matches.Select(m => ofKind.Where(m).ToList()).FirstOrDefault(found => found.Count > 0) is [var only] ? (only, negated && kind.Negatable) : null;
    }

    private static (FilterKind Kind, string Value, bool Negated)? Split(string text)
    {
        var trimmed = text.Trim();
        var negated = trimmed.StartsWith('-', StringComparison.Ordinal);
        var body = negated ? trimmed[1..] : trimmed;
        var colon = body.IndexOf(':', StringComparison.Ordinal);
        if (colon <= 0)
        {
            return null;
        }
        var prefix = body[..colon];
        return FilterKinds.All.FirstOrDefault(k => k.Prefix.Length > 0 && k.Prefix.Equals(prefix, StringComparison.OrdinalIgnoreCase)) is { } kind
            ? (kind, body[(colon + 1)..].Trim(), negated)
            : null;
    }
}
