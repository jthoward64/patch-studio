// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Subjects;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Traits.Layout;

/// <summary>Two dropdowns filling an ordered pair's slots, the first slot's on the left, with a button swapping the lists between them.</summary>
internal sealed class TraitPairViewModel : TraitNodeViewModel, IDisposable
{
    private readonly BehaviorSubject<bool> _canSwap = new(false);
    private Action? _swap;

    /// <param name="name">Shown as the label; "Slots" when null.</param>
    public TraitPairViewModel(string? name)
        : base(name) => Swap = ReactiveCommand.Create(() => _swap?.Invoke(), _canSwap);

    public string Label => Name ?? Strings.TraitsSlots;

    /// <summary>The first list's dropdown.</summary>
    public TraitDropdownViewModel First { get; } = new();

    /// <summary>The second list's dropdown.</summary>
    public TraitDropdownViewModel Second { get; } = new();

    /// <summary>The list filling the first slot.</summary>
    public TraitSlotViewModel? Left
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>The list filling the second slot.</summary>
    public TraitSlotViewModel? Right
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public ReactiveCommand<Unit, Unit> Swap { get; }

    /// <param name="firstName">The first list's name.</param>
    /// <param name="secondName">The second list's name.</param>
    /// <param name="swapped">Whether the second list fills the first slot.</param>
    /// <param name="swap">Swaps them; null when it cannot.</param>
    public TraitPairViewModel Update(string firstName, string secondName, bool swapped, Action? swap)
    {
        (Left, Right) = swapped ? (new TraitSlotViewModel(secondName, Second), new TraitSlotViewModel(firstName, First)) : (new(firstName, First), new(secondName, Second));
        _swap = swap;
        _canSwap.OnNext(swap is not null);
        return this;
    }

    public void Dispose() => _canSwap.Dispose();
}
