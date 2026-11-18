// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;
using System.Reactive;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Traits;

/// <summary>The attach parent slots the selected weapons, armor or object mods offer, as chips, and a search to add more.</summary>
/// <param name="set">Gives the selected records a slot, or takes it off them.</param>
internal sealed class RecordAttachSlotsViewModel(Func<AttachSlotChange, Task> set) : ReactiveObject, ISkippable
{
    public ReactiveCommand<AttachSlotChange, Unit> Change { get; } = ReactiveCommand.CreateFromTask(set);

    /// <inheritdoc />
    public string? Skipped
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether any selected record offers attach parent slots.</summary>
    public bool Applies
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Updated in place, keeping chips that still match.</summary>
    public ObservableCollection<RecordAttachSlotViewModel> Chips { get; } = [];

    /// <summary>Updated in place, keeping choices that still match.</summary>
    public ObservableCollection<AttachSlotChoice> Choices { get; } = [];

    /// <summary>Always none; picking a choice adds its slot.</summary>
    public AttachSlotChoice? Adding
    {
        get => null;
        set
        {
            if (value is not null)
            {
                Change.Execute(new AttachSlotChange(value.Slot, true)).Subscribe(_ => { }, _ => { });
            }
            this.RaisePropertyChanged();
        }
    }

    /// <param name="state">What the selected records hold.</param>
    /// <param name="attachPoints">The load order's attach point keywords.</param>
    public void Show(ManualState state, IReadOnlyList<RecordSummary> attachPoints)
    {
        Applies = state.AttachSlotRecords > 0;
        var labels = attachPoints.ToDictionary(a => a.FormKey, a => a.EditorId ?? a.FormKey.ToString());
        string Label(Mutagen.Bethesda.Plugins.FormKey slot) => labels.GetValueOrDefault(slot) ?? slot.ToString();
        CollectionSync.To(Chips, [.. state.AttachParentSlots.OrderBy(s => Label(s.Key), StringComparer.OrdinalIgnoreCase).Select(s =>
            Chips.FirstOrDefault(c => c.Slot == s.Key && c.IsPartial == (s.Value < state.AttachSlotRecords))
            ?? new RecordAttachSlotViewModel(s.Key, Label(s.Key), s.Value < state.AttachSlotRecords))]);
        CollectionSync.To(Choices, [.. attachPoints.Where(a => !state.AttachParentSlots.ContainsKey(a.FormKey)).OrderBy(a => Label(a.FormKey), StringComparer.OrdinalIgnoreCase)
            .Select(a => Choices.FirstOrDefault(c => c.Slot == a.FormKey) ?? new AttachSlotChoice(a.FormKey, Label(a.FormKey)))]);
    }
}
