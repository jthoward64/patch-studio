// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;
using System.Globalization;
using System.Reactive;
using PatchStudio.Core.Patching;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Traits;

/// <summary>The biped slots the selected armors hold, as chips, and a search to add more.</summary>
/// <param name="set">Gives the selected armors a slot, or takes it off them.</param>
internal sealed class RecordSlotsViewModel(Func<SlotChange, Task> set) : ReactiveObject, ISkippable
{
    /// <summary>Gives the selected armors a slot, or takes it off them.</summary>
    public ReactiveCommand<SlotChange, Unit> Change { get; } = ReactiveCommand.CreateFromTask(set);

    /// <inheritdoc />
    public string? Skipped
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether any selected record takes biped slots.</summary>
    public bool Applies
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Updated in place, keeping chips that still match.</summary>
    public ObservableCollection<RecordSlotViewModel> Chips { get; } = [];

    /// <summary>Updated in place, keeping choices that still match.</summary>
    public ObservableCollection<SlotChoice> Choices { get; } = [];

    /// <summary>Always none; picking a choice adds its slot.</summary>
    public SlotChoice? Adding
    {
        get => null;
        set
        {
            if (value is not null)
            {
                Change.Execute(new SlotChange(value.Slot, true)).Subscribe(_ => { }, _ => { });
            }
            this.RaisePropertyChanged();
        }
    }

    public void Show(ManualState state)
    {
        Applies = state.SlotRecords > 0;
        CollectionSync.To(Chips, [.. state.Slots.Where(s => s.Holding > 0).Select(s =>
            Chips.FirstOrDefault(c => c.Slot == s.Slot && c.IsPartial == (s.Holding < state.SlotRecords))
            ?? new RecordSlotViewModel(s.Slot, Label(s), s.Holding < state.SlotRecords))]);
        CollectionSync.To(Choices, [.. state.Slots.Where(s => s.Holding == 0).Select(s => Choices.FirstOrDefault(c => c.Slot == s.Slot) ?? new SlotChoice(s.Slot, Label(s)))]);
    }

    private static string Label(SlotHolding slot) => $"{slot.Slot.ToString(CultureInfo.CurrentCulture)} {slot.Name}";
}
