// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Records;

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>What a filter chip narrows the record list by, such as a race or a keyword.</summary>
/// <param name="id">Names it in saved filters; the same in every language and release.</param>
/// <param name="prefixes">What a search names it by, typed as <c>prefix:value</c>; none when it cannot be typed.</param>
/// <param name="name">What its chip and offers say, such as "Race", read in the language of the moment; empty when its values say it all.</param>
/// <param name="negatedName">What its chip says turned around, such as "Not Race"; null when it cannot be.</param>
/// <param name="appliesTo">Whether a type's records can be narrowed by it.</param>
/// <param name="together">Makes one test of a chip's values taken together; null for a chip taking any of its values.</param>
/// <param name="several">Whether a record can have more than one of its values, so a chip can ask for all of them.</param>
/// <param name="title">What its section of the Filters flyout is called, a section's name in place of <c>{0}</c> where values come in sections; its name when null.</param>
internal sealed class FilterKind(
    string id,
    IReadOnlyList<string> prefixes, Func<string> name, Func<string>? negatedName, Func<RecordKind, bool> appliesTo, Func<IReadOnlyList<IRowTest>, IRowTest>? together = null,
    bool several = false, Func<string>? title = null)
{
    public string Id => id;

    public IReadOnlyList<string> Prefixes => prefixes;

    public string Name => name();

    public string? NegatedName => negatedName?.Invoke();

    public bool Negatable => negatedName is not null;

    /// <summary>Whether a chip can ask for all of its values.</summary>
    public bool Several => several;

    /// <returns>What its section of the Filters flyout is called, for values of the named section or of none.</returns>
    public string TitleOf(string? section) => section is null ? title?.Invoke() ?? Name : string.Format(System.Globalization.CultureInfo.CurrentCulture, title?.Invoke() ?? Name, section);

    /// <summary>Whether the listed records can be narrowed by it: whether any of their types can.</summary>
    public bool AppliesTo(RecordCatalog listed) => listed.Kinds.Any(appliesTo);

    /// <summary>Whether records of the type can be narrowed by it.</summary>
    public bool AppliesTo(RecordKind kind) => appliesTo(kind);

    /// <returns>The one test a chip's values make together; null for a kind whose chip takes any of them.</returns>
    public IRowTest? Together(IReadOnlyList<IRowTest> values) => together?.Invoke(values);

    /// <summary>Whether a chip's values are taken together rather than any of them.</summary>
    public bool TakesAll => together is not null;
}
