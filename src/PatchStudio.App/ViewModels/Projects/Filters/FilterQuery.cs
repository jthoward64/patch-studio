// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>A filter typed into the search as <c>kind:value</c>, such as <c>race:nord</c>, or <c>-kw:ArmorHeavy</c> turned around.</summary>
internal static class FilterQuery
{
    /// <summary>Whether the text starts with a kind's prefix, so it is a filter being typed rather than a search.</summary>
    public static bool Prefixed(string text) => Split(text) is not null;

    /// <returns>
    /// The values of the kind on offer the text names: every one a name or editor ID equals, else the one whose name starts with it, else the one holding it; a
    /// problem when it names none or several, turns around a kind that cannot be, or has a mistyped prefix. Null for any other text that is no filter.
    /// </returns>
    /// <param name="text">What was typed.</param>
    /// <param name="offers">Every value on offer.</param>
    public static TypedFilter? Parse(string text, IReadOnlyList<FilterOffer> offers)
    {
        if (Split(text) is not var (kind, value, negated))
        {
            return Nearest(text) is var (typed, meant) ? new TypedFilter([], false, Formats.Format(Formats.ChipTypedUnknown, typed, meant)) : null;
        }
        if (negated && !kind.Negatable)
        {
            return new TypedFilter([], false, Formats.Format(Formats.ChipTypedNotNegatable, text.Trim()));
        }
        List<FilterOffer> ofKind = [.. offers.Where(o => o.Kind == kind)];
        if (ofKind.Where(o => o.Terms.Any(t => string.Equals(t, value, StringComparison.OrdinalIgnoreCase))).ToList() is { Count: > 0 } named)
        {
            return new TypedFilter(named, negated);
        }
        // a looser match is tried only while none is found
        var loose = new Func<string, bool>[] { t => t.StartsWith(value, StringComparison.OrdinalIgnoreCase), t => t.Contains(value, StringComparison.OrdinalIgnoreCase) }
            .Select(m => ofKind.Where(o => o.Terms.Any(m)).ToList())
            .FirstOrDefault(found => found.Count > 0) ?? [];
        return loose switch
        {
            [var only] => new TypedFilter([only], negated),
            [] => new TypedFilter([], false, Formats.Format(Formats.ChipTypedNone, text.Trim())),
            _ => new TypedFilter([], false, Formats.Format(Formats.ChipTypedMany, text.Trim(), loose.Count)),
        };
    }

    /// <returns>The kind the text names by its prefix; null for text that is no filter.</returns>
    public static FilterKind? KindOf(string text) => Split(text)?.Kind;

    /// <returns>The kind the text names by its prefix, what follows it and whether it is turned around; null for text that is no filter.</returns>
    public static (FilterKind Kind, string Value, bool Negated)? Split(string text) =>
        Parts(text) is var (prefix, value, negated) && FilterKinds.All.FirstOrDefault(k => k.Prefixes.Contains(prefix, StringComparer.OrdinalIgnoreCase)) is { } kind
            ? (kind, value, negated)
            : null;

    private static (string Prefix, string Value, bool Negated)? Parts(string text)
    {
        var trimmed = text.Trim();
        var negated = trimmed.StartsWith('-', StringComparison.Ordinal);
        var body = negated ? trimmed[1..] : trimmed;
        var colon = body.IndexOf(':', StringComparison.Ordinal);
        return colon <= 0 ? null : (body[..colon], body[(colon + 1)..].Trim(), negated);
    }

    // the prefix one letter off the one typed, else one it starts; shorter ones are too close to others to say
    private static (string Typed, string Meant)? Nearest(string text)
    {
        if (Parts(text) is not var (typed, _, _) || typed.Length < 3)
        {
            return null;
        }
        List<string> prefixes = [.. FilterKinds.All.SelectMany(k => k.Prefixes)];
        return (prefixes.FirstOrDefault(p => OneOff(typed.ToUpperInvariant(), p.ToUpperInvariant())) ?? prefixes.FirstOrDefault(p => p.StartsWith(typed, StringComparison.OrdinalIgnoreCase))) is { } meant
            ? (typed, meant)
            : null;
    }

    // whether one letter changed, added or left out makes one the other
    private static bool OneOff(string a, string b)
    {
        if (Math.Abs(a.Length - b.Length) > 1)
        {
            return false;
        }
        var same = a.AsSpan().CommonPrefixLength(b);
        return a.AsSpan(Math.Min(a.Length, same + (a.Length >= b.Length ? 1 : 0))).SequenceEqual(b.AsSpan(Math.Min(b.Length, same + (b.Length >= a.Length ? 1 : 0))));
    }
}
