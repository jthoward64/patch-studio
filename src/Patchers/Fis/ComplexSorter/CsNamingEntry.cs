// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>An entry Complex Sorter puts in a naming rule's added rule set.</summary>
/// <param name="Keywords">The editor IDs of the keywords an item needs, all of them; none for every item.</param>
/// <param name="Text">The entry's text, the tag set's final tag, such as <c>[Pistol]</c>.</param>
internal sealed record CsNamingEntry(IReadOnlyList<string> Keywords, string Text);
