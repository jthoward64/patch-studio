// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Patchers.SkyUI;

namespace PatchStudio.Patchers.InventoryInjector;

/// <summary>A test on one entry member, as <c>Property.cpp</c> defines them.</summary>
internal interface IMatch
{
    bool Match(InventoryEntry entry, string member);
}

/// <summary>The value of a match that names no value, such as an enum's <c>Other</c>; it matches null or undefined.</summary>
internal sealed class Undefined
{
    public static readonly Undefined Value = new();
}

/// <summary><c>MatchProperty</c>: Scaleform equality, where null also matches undefined.</summary>
internal sealed record EqualsMatch(object? Expected) : IMatch
{
    public bool Match(InventoryEntry entry, string member)
    {
        if (!entry.Members.TryGetValue(member, out var value))
        {
            return Expected is Undefined;
        }
        return value is null ? Expected is null or Undefined : Equals(value, Expected);
    }
}

internal sealed record AnyOfMatch(IReadOnlyList<IMatch> Matches) : IMatch
{
    public bool Match(InventoryEntry entry, string member) => Matches.Any(m => m.Match(entry, member));
}

internal sealed record RangeMatch(double? Min, double? Max) : IMatch
{
    public bool Match(InventoryEntry entry, string member) =>
        entry.Members.GetValueOrDefault(member) is double value && !(value < Min) && !(value > Max);
}

internal sealed record BitfieldMatch(uint Flags) : IMatch
{
    public bool Match(InventoryEntry entry, string member) =>
        entry.Members.GetValueOrDefault(member) is double value && ((uint)value & Flags) != 0;
}

/// <summary><c>KeywordsProperty</c>: the entry's keywords object has a member of this name.</summary>
internal sealed record KeywordMatch(string Keyword) : IMatch
{
    public bool Match(InventoryEntry entry, string member) => member == "keywords" && entry.Keywords.Contains(Keyword);
}

/// <summary><c>MainPartProperty</c>: the slot is the first of the part mask in precedence order.</summary>
internal sealed record MainPartMatch(uint Slot) : IMatch
{
    public bool Match(InventoryEntry entry, string member) =>
        entry.Members.GetValueOrDefault(member) is double value && ((uint)value & Slot) != 0 && Lookups.MainPart((uint)value) == Slot;
}

/// <summary><c>FormIDParser</c>: a <c>Plugin|0xID</c> form, compared with the entry's record.</summary>
internal sealed record FormMatch(FormKey? Form) : IMatch
{
    public bool Match(InventoryEntry entry, string member) => Form == entry.FormKey;
}

/// <summary>A form ID given as a number: a runtime ID, which depends on the load order's indices.</summary>
internal sealed record RuntimeIdMatch(double Id) : IMatch
{
    public bool Match(InventoryEntry entry, string member) => false;
}
