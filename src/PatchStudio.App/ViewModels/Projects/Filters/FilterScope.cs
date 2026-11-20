// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Records;

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>What a filter's answer can turn on.</summary>
/// <param name="Listed">The records listed.</param>
/// <param name="Changes">Counts the project's changes, so an answer from before one is known to be out of date.</param>
/// <param name="OutfitChanges">Counts the project's changes that may change what outfits list.</param>
/// <param name="Textures">Whether records count as built from the same meshes only with the same texture overrides.</param>
/// <param name="Rows">The rows as they were marked when asked, a new list each time.</param>
internal sealed record FilterScope(RecordCatalog Listed, long Changes, long OutfitChanges, bool Textures, IReadOnlyList<RecordRowViewModel> Rows);
