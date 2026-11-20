// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Records;

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>What a filter's answer can turn on.</summary>
/// <param name="Listed">The records listed.</param>
/// <param name="Changes">Counts the project's changes, so an answer from before one is known to be out of date.</param>
/// <param name="Textures">Whether records count as built from the same meshes only with the same texture overrides.</param>
internal sealed record FilterScope(RecordCatalog Listed, long Changes, bool Textures);
