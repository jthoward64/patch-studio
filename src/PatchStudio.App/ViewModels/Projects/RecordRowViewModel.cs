// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>A record in a record list.</summary>
/// <param name="kind">The type the record was listed as.</param>
/// <param name="record">The record.</param>
/// <param name="slotNames">What the game's biped slots are for.</param>
internal sealed class RecordRowViewModel(RecordKind kind, RecordSummary record, IReadOnlyDictionary<int, string> slotNames) : ReactiveObject
{
    public RecordKind Kind => kind;

    /// <summary>The record's type as words.</summary>
    public string KindLabel => kind.Label;

    public RecordSummary Record => record;

    /// <summary>The name as runtime frameworks and the project leave it.</summary>
    public string Name
    {
        get;
        set
        {
            if (field != value)
            {
                this.RaiseAndSetIfChanged(ref field, value);
                this.RaisePropertyChanged(nameof(NameBefore));
                this.RaisePropertyChanged(nameof(NameTip));
            }
        }
    } = record.Name ?? "";

    /// <summary>The plugins' name, where the project or a framework gives it another; null otherwise and for a record the project creates.</summary>
    public string? NameBefore => record.Plugin != ProjectRecords.Plugin && Name != (record.Name ?? "")
        ? Formats.Format(Formats.RecordsNameBefore, record.Name ?? record.EditorId)
        : null;

    /// <summary>The whole name, which the list may cut, with <see cref="NameBefore"/> and why a record not matching is listed; null for a record with none.</summary>
    public string? NameTip => string.Join('\n', new[] { Name, NameBefore, IsKept ? Strings.RecordsKept : null }.Where(n => n is { Length: > 0 })) is { Length: > 0 } tip ? tip : null;

    public string? EditorId => record.EditorId;

    public string FormId { get; } = record.FormKey.ID.ToString("X6", CultureInfo.InvariantCulture);

    public string FormKey => record.FormKey.ToString();

    public string Plugin { get; } = record.Plugin.FileName;

    public string Origin { get; } = record.Origin.FileName;

    /// <summary>An armor's or weapon's type, such as heavy armor or a bow.</summary>
    public string? Type => ItemTypeText.Of(record.Type);

    /// <summary>Whether the project changes it, by a Trait or by hand.</summary>
    public bool Edited
    {
        get;
        set
        {
            if (field != value)
            {
                this.RaiseAndSetIfChanged(ref field, value);
                this.RaisePropertyChanged(nameof(Shade));
            }
        }
    }

    /// <summary>What <see cref="IsPossible"/> becomes, left by the filter on whichever thread it runs.</summary>
    public bool Rolled { get; set; }

    /// <summary>Whether it is listed only as a possible match of the filters, one a roll the game makes decides.</summary>
    public bool IsPossible
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>What <see cref="IsKept"/> becomes, left by the filter on whichever thread it runs.</summary>
    public bool Unmatched { get; set; }

    /// <summary>Whether it is listed though the filters no longer match it, as it was changed while selected.</summary>
    public bool IsKept
    {
        get;
        set
        {
            if (field != value)
            {
                this.RaiseAndSetIfChanged(ref field, value);
                this.RaisePropertyChanged(nameof(NameTip));
            }
        }
    }

    /// <summary>What the row's shading says.</summary>
    public RowShade Shade => Edited ? RowShade.Edited : RowShade.None;

    public FlagKind Flag
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether it is flagged playable; null until read, or for a record without the flag.</summary>
    public bool? Playable { get; set; }

    /// <summary>Its biped slots as runtime frameworks and the project leave them; null until read, or for a record without them.</summary>
    public IReadOnlySet<int>? BipedSlots
    {
        get;
        set
        {
            if (field == value || (field is not null && value is not null && field.SetEquals(value)))
            {
                return;
            }
            Slots = value is { Count: > 0 } slots ? Punctuation.List(slots.Order().Select(s => s.ToString(CultureInfo.CurrentCulture))) : null;
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(Slots));
            this.RaisePropertyChanged(nameof(SlotNames));
        }
    }

    /// <summary>The row of the stack it is folded into; null when it leads a stack or is in none.</summary>
    public RecordRowViewModel? StackedUnder { get; set; }

    /// <summary>The other records of the stack it leads, built from the same meshes.</summary>
    public IReadOnlyList<RecordRowViewModel> Stacked
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(StackCount));
            this.RaisePropertyChanged(nameof(StackNames));
        }
    } = [];

    /// <summary>How many records are folded into it, such as <c>(+3)</c>; null for none.</summary>
    public string? StackCount => Stacked.Count > 0 ? Formats.Format(Formats.RecordsStackCount, Stacked.Count) : null;

    /// <summary>The records folded into it, a line each.</summary>
    public string? StackNames => Stacked.Count > 0 ? string.Join(Environment.NewLine, Stacked.Select(r => r.Name.Length > 0 ? r.Name : r.EditorId)) : null;


    /// <summary>Its slot numbers in order; every slot has two digits, so these sort as text.</summary>
    public string? Slots { get; private set; }

    /// <summary>Each slot with what it is for, a line each.</summary>
    public string? SlotNames => BipedSlots is { Count: > 0 } slots
        ? string.Join(Environment.NewLine, slots.Order().Select(s => slotNames.TryGetValue(s, out var name) ? $"{s} {name}" : $"{s}"))
        : null;

    /// <summary>Whether the search matches its name, editor ID, form ID or plugins.</summary>
    public bool Matches(string search) =>
        Name.Contains(search, StringComparison.OrdinalIgnoreCase)
        || (record.Name?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false)
        || (EditorId?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false)
        || FormIdSearch.Matches(search, record.FormKey)
        || Plugin.Contains(search, StringComparison.OrdinalIgnoreCase)
        || Origin.Contains(search, StringComparison.OrdinalIgnoreCase);
}
