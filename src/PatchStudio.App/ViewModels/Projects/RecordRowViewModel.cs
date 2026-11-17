// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.Core.Records;

namespace PatchStudio.ViewModels.Projects;

/// <summary>A record in a record list.</summary>
internal sealed class RecordRowViewModel(RecordSummary record)
{
    public RecordSummary Record => record;

    public string Name { get; } = record.Name ?? "";

    public string? EditorId => record.EditorId;

    public string FormId { get; } = record.FormKey.ID.ToString("X6", CultureInfo.InvariantCulture);

    public string Plugin { get; } = record.Plugin.FileName;

    public string Origin { get; } = record.Origin.FileName;

    /// <summary>Whether the search matches its name, form ID or plugins.</summary>
    public bool Matches(string search) =>
        Name.Contains(search, StringComparison.OrdinalIgnoreCase)
        || FormId.Contains(search, StringComparison.OrdinalIgnoreCase)
        || Plugin.Contains(search, StringComparison.OrdinalIgnoreCase)
        || Origin.Contains(search, StringComparison.OrdinalIgnoreCase);
}
