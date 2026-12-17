// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Linq;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Tools;

/// <summary>The worlds a layer makes something for: those something else tells, or the user's own.</summary>
internal sealed class WorldChoice : ReactiveObject
{
    /// <param name="worlds">The editor IDs of all it can be.</param>
    /// <param name="source">What tells them when the user does not.</param>
    /// <param name="told">Those it tells.</param>
    /// <param name="custom">The user's own; null for those told.</param>
    public WorldChoice(IReadOnlyList<string> worlds, string source, IEnumerable<string> told, IReadOnlyList<string>? custom)
    {
        var on = (custom ?? told).ToHashSet(StringComparer.OrdinalIgnoreCase);
        (Source, IsCustom) = (source, custom is not null);
        Worlds = [.. worlds.Select(w => new SwitchRow(w, null, on.Contains(w)))];
        All = ReactiveCommand.Create(() => Turn(true));
        None = ReactiveCommand.Create(() => Turn(false));
        Observable.Merge(Worlds.Select(w => w.WhenAnyValue(r => r.IsOn))).Subscribe(_ => this.RaisePropertyChanged(nameof(HasAny)));
    }

    public string Source { get; }

    public bool IsCustom
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(IsTold));
            this.RaisePropertyChanged(nameof(HasAny));
        }
    }

    public bool IsTold
    {
        get => !IsCustom;
        set => IsCustom = !value;
    }

    public IReadOnlyList<SwitchRow> Worlds { get; }

    public ReactiveCommand<Unit, Unit> All { get; }

    public ReactiveCommand<Unit, Unit> None { get; }

    /// <summary>Whether it is made for a world.</summary>
    public bool HasAny => IsTold || Worlds.Any(w => w.IsOn);

    /// <summary>The user's own; null for those told.</summary>
    public IReadOnlyList<string>? Custom => IsCustom ? [.. Worlds.Where(w => w.IsOn).Select(w => w.Name)] : null;

    private void Turn(bool on)
    {
        foreach (var world in Worlds)
        {
            world.IsOn = on;
        }
    }
}
