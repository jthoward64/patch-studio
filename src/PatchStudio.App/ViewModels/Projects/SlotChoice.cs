// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>How a biped slot narrows the record list.</summary>
internal enum SlotUse
{
    Any,
    Include,
    Exclude,
}

/// <summary>A biped slot the record list can be narrowed by.</summary>
/// <param name="slot">The slot's number.</param>
/// <param name="name">What it is for.</param>
internal sealed class SlotChoice(int slot, string name) : ReactiveObject
{
    public int Slot => slot;

    public string Label { get; } = $"{slot} {name}";

    public SlotUse Use
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(Mark));
        }
    }

    /// <summary><c>+</c> when included, <c>-</c> when excluded.</summary>
    public string Mark => Use switch
    {
        SlotUse.Include => "+",
        SlotUse.Exclude => "-",
        _ => "",
    };

    /// <summary>Steps from any to included to excluded and back.</summary>
    public void Cycle() => Use = Use switch
    {
        SlotUse.Any => SlotUse.Include,
        SlotUse.Include => SlotUse.Exclude,
        _ => SlotUse.Any,
    };
}
