// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Linq;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.DynDolod;

/// <summary>The worlds something for far away can be made for.</summary>
internal sealed class LodWorldList : ReactiveObject
{
    /// <param name="worlds">Their editor IDs.</param>
    /// <param name="on">Those that start on.</param>
    public LodWorldList(IReadOnlyList<string> worlds, IEnumerable<string> on)
    {
        var chosen = on.ToHashSet(StringComparer.OrdinalIgnoreCase);
        Worlds = [.. worlds.Select(w => new LodSwitchRow(w, null, chosen.Contains(w)))];
        All = ReactiveCommand.Create(() => Turn(true));
        None = ReactiveCommand.Create(() => Turn(false));
        Observable.Merge(Worlds.Select(w => w.WhenAnyValue(r => r.IsOn))).Subscribe(_ => this.RaisePropertyChanged(nameof(HasAny)));
    }

    public IReadOnlyList<LodSwitchRow> Worlds { get; }

    public ReactiveCommand<Unit, Unit> All { get; }

    public ReactiveCommand<Unit, Unit> None { get; }

    /// <summary>Whether it is made for a world.</summary>
    public bool HasAny => Worlds.Any(w => w.IsOn);

    /// <summary>Those that are on.</summary>
    public IReadOnlyList<string> On => [.. Worlds.Where(w => w.IsOn).Select(w => w.Name)];

    private void Turn(bool on)
    {
        foreach (var world in Worlds)
        {
            world.IsOn = on;
        }
    }
}
