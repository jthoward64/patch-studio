// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>The rule that gave a record its tag ident.</summary>
/// <param name="Ident">The ident it gave, before the tag set resolves it.</param>
/// <param name="File">Its file, relative to the data folder, or to xEdit's <c>Edit Scripts</c> for one of Complex Sorter's own.</param>
/// <param name="Section">Its section's name, without brackets.</param>
/// <param name="Line">Its line in the file, from 1.</param>
internal sealed record CsSource(string Ident, string File, string Section, int Line);
