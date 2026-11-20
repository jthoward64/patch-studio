// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>One value a filter chip can narrow by, such as one race; equal to another of its kind with the same key.</summary>
/// <param name="kind">Its kind.</param>
/// <param name="name">What it is, such as "Nord"; empty when its kind says it all.</param>
/// <param name="key">What it stands for, the same each time it is offered.</param>
/// <param name="test">Picks the rows with it.</param>
/// <param name="count">How many listed records have it, where known.</param>
/// <param name="tip">More about it.</param>
/// <param name="terms">What a search can name it by, such as a race's name and its editor ID; its name when null.</param>
internal sealed class FilterOffer(FilterKind kind, string name, object key, IRowTest test, int? count = null, string? tip = null, IReadOnlyList<string>? terms = null)
    : IEquatable<FilterOffer>
{
    public FilterKind Kind => kind;

    public string Name => name;

    public object Key => key;

    public IRowTest Test => test;

    public string? Tip => tip;

    public IReadOnlyList<string> Terms { get; } = terms ?? [name];

    /// <summary>What it says on its own, such as "Race: Nord".</summary>
    public string Text => ChipText.Of(kind.Name, [name]);

    /// <summary>What the Add Filter list says, with its count.</summary>
    public string Label => count is { } n ? Formats.Format(Formats.RecordsPluginChoice, Text, n) : Text;

    /// <summary>What a chip's list of values says, with its count.</summary>
    public string ValueLabel => count is { } n ? Formats.Format(Formats.RecordsPluginChoice, name, n) : name;

    public bool Equals(FilterOffer? other) => other is not null && other.Kind == kind && Equals(other.Key, key);

    public override bool Equals(object? obj) => Equals(obj as FilterOffer);

    public override int GetHashCode() => HashCode.Combine(kind, key);

    public override string ToString() => Label;
}
