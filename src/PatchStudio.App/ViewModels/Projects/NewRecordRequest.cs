// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Records;

namespace PatchStudio.ViewModels.Projects;

/// <summary>A record of the project's own to ask for and create.</summary>
/// <param name="Kind">Its type.</param>
/// <param name="Cells">The cells to put in it, for a location; none otherwise.</param>
internal sealed record NewRecordRequest(RecordKind Kind, IReadOnlyList<RecordRowViewModel> Cells);
