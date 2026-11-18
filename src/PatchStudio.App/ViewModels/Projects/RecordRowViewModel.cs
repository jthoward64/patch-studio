// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>A record in a record list.</summary>
internal sealed class RecordRowViewModel(RecordSummary record) : ReactiveObject
{
    public RecordSummary Record => record;

    public string Name { get; } = record.Name ?? "";

    public string? EditorId => record.EditorId;

    public string FormId { get; } = record.FormKey.ID.ToString("X6", CultureInfo.InvariantCulture);

    public string FormKey => record.FormKey.ToString();

    public string Plugin { get; } = record.Plugin.FileName;

    public string Origin { get; } = record.Origin.FileName;

    /// <summary>What the project changes on it, such as the Traits applied.</summary>
    public string? Changes
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public FlagKind Flag
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Its biped slots as runtime frameworks and the project leave them; null until read, or for a record without them.</summary>
    public IReadOnlySet<int>? BipedSlots
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether the search matches its name, editor ID, form ID or plugins.</summary>
    public bool Matches(string search) =>
        Name.Contains(search, StringComparison.OrdinalIgnoreCase)
        || (EditorId?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false)
        || FormIdSearch.Matches(search, record.FormKey)
        || Plugin.Contains(search, StringComparison.OrdinalIgnoreCase)
        || Origin.Contains(search, StringComparison.OrdinalIgnoreCase);
}
