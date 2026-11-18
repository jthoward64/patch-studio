// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.ComponentModel;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>Biped slots the record list is narrowed by together, such as the limbs.</summary>
internal sealed class SlotGroupChoice : ReactiveObject
{
    private readonly IReadOnlyList<SlotChoice> _slots;

    /// <param name="name">What the slots cover.</param>
    /// <param name="slots">The choices of its slots; it lives as long as they do.</param>
    public SlotGroupChoice(string name, IReadOnlyList<SlotChoice> slots)
    {
        Label = name;
        _slots = slots;
        foreach (var slot in slots)
        {
            slot.PropertyChanged += SlotChanged;
        }
    }

    public string Label { get; }

    /// <summary>What every slot in it is used for; any when they differ.</summary>
    public SlotUse Use => _slots.Select(s => s.Use).Distinct().ToList() is [var only] ? only : SlotUse.Any;

    /// <summary><c>+</c> when every slot is included, <c>-</c> when every one is excluded.</summary>
    public string Mark => Use switch
    {
        SlotUse.Include => "+",
        SlotUse.Exclude => "-",
        _ => "",
    };

    /// <summary>Steps every slot together from any to included to excluded and back; mixed slots become included.</summary>
    public void Cycle()
    {
        var next = Use switch
        {
            SlotUse.Include => SlotUse.Exclude,
            SlotUse.Exclude => SlotUse.Any,
            _ => SlotUse.Include,
        };
        foreach (var slot in _slots)
        {
            slot.Use = next;
        }
    }

    private void SlotChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SlotChoice.Use))
        {
            this.RaisePropertyChanged(nameof(Use));
            this.RaisePropertyChanged(nameof(Mark));
        }
    }
}
