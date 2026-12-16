// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Edits;

/// <summary>
/// An entry a Fallout 4 instance naming rule gives items carrying keywords, in one of the rule sets placed before the rule's own.
/// Entries for the same set share it, and the game takes the first in each set whose keywords the item has all of.
/// </summary>
/// <param name="Set">Which added rule set, from 0, the first in the name.</param>
/// <param name="Text">The entry's text, such as <c>[Pistol]</c>.</param>
/// <param name="Keywords">The keywords an item needs, all of them; none for every item.</param>
/// <param name="Order">Its place among the set's entries, lower first; entries of the same order keep the order they are given in.</param>
public sealed record AddNamingRuleEntry(int Set, string Text, IReadOnlyList<KeywordRef> Keywords, int Order = 0) : Change
{
    /// <summary>Whether the other entry is the same, keywords compared in order.</summary>
    /// <param name="other">The other entry.</param>
    public bool Equals(AddNamingRuleEntry? other) =>
        other is not null && Set == other.Set && Text == other.Text && Order == other.Order && Keywords.SequenceEqual(other.Keywords);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Set, Text, Order, Keywords.Count);

    /// <summary>Prints the keywords themselves rather than the list's type.</summary>
    /// <param name="builder">Where the members are printed.</param>
    /// <returns>Always true.</returns>
    protected override bool PrintMembers(System.Text.StringBuilder builder)
    {
        builder.Append(System.Globalization.CultureInfo.InvariantCulture, $"Set = {Set}, Text = {Text}, Keywords = [{string.Join(", ", Keywords)}], Order = {Order}");
        return true;
    }
}

/// <summary>Naming rule entries as the rule sets they make.</summary>
public static class NamingRuleNames
{
    /// <summary>The entries' sets, lowest first, each set's names in order.</summary>
    public static IReadOnlyList<IReadOnlyList<NamingRuleName>> Sets(IEnumerable<AddNamingRuleEntry> entries) =>
    [
        .. entries.GroupBy(e => e.Set).OrderBy(g => g.Key)
            .Select(g => (IReadOnlyList<NamingRuleName>)[.. g.OrderBy(e => e.Order).Select(e => new NamingRuleName(e.Text, e.Keywords))]),
    ];
}
