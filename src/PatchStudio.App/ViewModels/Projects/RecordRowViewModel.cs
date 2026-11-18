// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>A record in a record list.</summary>
/// <param name="record">The record.</param>
/// <param name="slotNames">What the game's biped slots are for.</param>
internal sealed class RecordRowViewModel(RecordSummary record, IReadOnlyDictionary<int, string> slotNames) : ReactiveObject
{
    public RecordSummary Record => record;

    public string Name { get; } = record.Name ?? "";

    public string? EditorId => record.EditorId;

    public string FormId { get; } = record.FormKey.ID.ToString("X6", CultureInfo.InvariantCulture);

    public string FormKey => record.FormKey.ToString();

    public string Plugin { get; } = record.Plugin.FileName;

    public string Origin { get; } = record.Origin.FileName;

    /// <summary>An armor's or weapon's type, such as heavy armor or a bow.</summary>
    public string? Type => record.Type;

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
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(Slots));
            this.RaisePropertyChanged(nameof(SlotNames));
        }
    }

    /// <summary>The races it is built for; null until read, or for a record not built for races.</summary>
    public IReadOnlySet<FormKey>? Races { get; set; }

    /// <summary>Its slot numbers in order; every slot has two digits, so these sort as text.</summary>
    public string? Slots => BipedSlots is { Count: > 0 } slots ? string.Join(", ", slots.Order()) : null;

    /// <summary>Each slot with what it is for, a line each.</summary>
    public string? SlotNames => BipedSlots is { Count: > 0 } slots
        ? string.Join(Environment.NewLine, slots.Order().Select(s => slotNames.TryGetValue(s, out var name) ? $"{s} {name}" : $"{s}"))
        : null;

    /// <summary>Whether the search matches its name, editor ID, form ID or plugins.</summary>
    public bool Matches(string search) =>
        Name.Contains(search, StringComparison.OrdinalIgnoreCase)
        || (EditorId?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false)
        || FormIdSearch.Matches(search, record.FormKey)
        || Plugin.Contains(search, StringComparison.OrdinalIgnoreCase)
        || Origin.Contains(search, StringComparison.OrdinalIgnoreCase);
}
