// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.PgPatcher;

/// <summary>A way to treat a mod.</summary>
internal sealed record PlaceRow(ModPlace Place, string Name);

/// <summary>A mod PGPatcher takes otherwise than the mod order has it.</summary>
internal sealed class PlacedModRow : ReactiveObject
{
    /// <param name="mods">The mods to pick from.</param>
    /// <param name="placed">What it starts as; null for nothing picked.</param>
    /// <param name="remove">Takes the row out.</param>
    public PlacedModRow(IReadOnlyList<string> mods, PlacedMod? placed, Action<PlacedModRow> remove)
    {
        (Mods, Mod, Other) = (mods, placed?.Mod, placed?.Other);
        Place = Places.First(p => p.Place == (placed?.Place ?? ModPlace.Above));
        Remove = ReactiveCommand.Create(() => remove(this));
    }

    public IReadOnlyList<string> Mods { get; }

    public IReadOnlyList<PlaceRow> Places { get; } =
        [new(ModPlace.Above, Strings.PgPatcherWins), new(ModPlace.Below, Strings.PgPatcherLoses), new(ModPlace.Ignored, Strings.PgPatcherIgnored)];

    public string? Mod
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public PlaceRow Place
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(NeedsOther));
        }
    }

    public string? Other
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public bool NeedsOther => Place.Place != ModPlace.Ignored;

    public ReactiveCommand<Unit, Unit> Remove { get; }

    /// <summary>What it comes to; null while something is left to pick.</summary>
    public PlacedMod? Placed =>
        Mod is not { } mod ? null
        : !NeedsOther ? new(mod, ModPlace.Ignored)
        : Other is { } other && other != mod ? new(mod, Place.Place, other) : null;
}
