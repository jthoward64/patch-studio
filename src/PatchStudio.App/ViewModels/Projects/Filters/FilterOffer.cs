// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>One value a filter can narrow by, such as one race; equal to another of its kind with the same key.</summary>
/// <param name="kind">Its kind.</param>
/// <param name="name">What it is, such as "Nord"; empty when its kind says it all.</param>
/// <param name="key">What it stands for, the same each time it is offered.</param>
/// <param name="tip">More about it.</param>
/// <param name="terms">What a search can name it by, such as a race's name and its editor ID; its name when null.</param>
/// <param name="section">The section of its kind it is offered in, such as a Trait's group; null for a kind without sections.</param>
/// <param name="counted">Whether how many records have it is known without filtering by it.</param>
internal class FilterOffer(
    FilterKind kind, string name, object key, string? tip = null, IReadOnlyList<string>? terms = null, string? section = null, bool counted = true)
    : IEquatable<FilterOffer>
{
    public FilterKind Kind => kind;

    public string Name => name;

    public object Key => key;

    public string? Tip => tip;

    public string? Section => section;

    public bool Counted => counted;

    public IReadOnlyList<string> Terms { get; } = terms ?? [name];

    /// <summary>For a value a saved filter names that is not on offer, what it saved; null for a value on offer.</summary>
    public SavedValue? Saved { get; protected init; }

    /// <summary>Whether it is a saved value the records listed were read for and found without, so it matches none of them.</summary>
    public bool IsMissing { get; protected init; }

    /// <summary>Whether it is a saved value still to be looked for, so which records it matches is not known.</summary>
    public bool IsUnread => Saved is not null && !IsMissing;

    /// <summary>What a saved filter keeps of it.</summary>
    public SavedValue ToSaved() => Saved ?? new(KeyText(key), Label);

    /// <returns>A value's key as saved, the same in every project.</returns>
    public static string KeyText(object key) => Convert.ToString(key, System.Globalization.CultureInfo.InvariantCulture) ?? "";

    /// <summary>What it says on its own, such as "Fits Race: Nord".</summary>
    public string Text => ChipText.Of(kind.Name, [name]);

    /// <summary>What it says among the values of its kind: its name, or its kind's when it has none.</summary>
    public string Label => name.Length > 0 ? name : kind.Name;

    /// <returns>Whether what it is called holds the text, as any does an empty one.</returns>
    public bool Holds(string text) => Terms.Append(Label).Any(t => t.Contains(text, StringComparison.CurrentCultureIgnoreCase));

    public bool Equals(FilterOffer? other) => other is not null && other.Kind == kind && Equals(other.Key, key);

    public override bool Equals(object? obj) => Equals(obj as FilterOffer);

    public override int GetHashCode() => HashCode.Combine(kind, key);

    public override string ToString() => Text;
}
