// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Records;

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>What has been read of the filters' values for the records listed.</summary>
/// <param name="Listed">The records listed; null when none are.</param>
/// <param name="Kinds">The kinds whose values were read, each with why its read failed when it did.</param>
/// <param name="Failure">Why counting the values failed, when it did.</param>
internal sealed record FilterReads(RecordCatalog? Listed, IReadOnlyDictionary<FilterKind, string?> Kinds, string? Failure = null);
