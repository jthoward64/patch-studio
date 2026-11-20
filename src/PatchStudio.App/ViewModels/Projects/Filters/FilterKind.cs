// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Records;

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>What a filter chip narrows the record list by, such as a race or a keyword.</summary>
/// <param name="prefix">What a search names it by, typed as <c>prefix:value</c>; empty when it cannot be typed.</param>
/// <param name="name">What its chip and offers say, such as "Race"; empty when its values say it all.</param>
/// <param name="negatedName">What its chip says turned around, such as "Not Race"; null when it cannot be.</param>
/// <param name="appliesTo">Whether a type's records can be narrowed by it.</param>
internal sealed class FilterKind(string prefix, string name, string? negatedName, Func<RecordKind, bool> appliesTo)
{
    public string Prefix => prefix;

    public string Name => name;

    public string? NegatedName => negatedName;

    public bool Negatable => negatedName is not null;

    public bool AppliesTo(RecordKind kind) => appliesTo(kind);
}
