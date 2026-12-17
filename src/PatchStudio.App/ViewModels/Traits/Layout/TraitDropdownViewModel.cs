// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Traits.Layout;

/// <summary>A dropdown whose value comes from the records and whose picks are handed on; kept across selections and updated in place.</summary>
internal sealed class TraitDropdownViewModel : ReactiveObject
{
    private Action<TraitOptionViewModel> _pick = _ => { };
    private TraitOptionViewModel? _selected;

    /// <summary>Updated in place; an entry standing for the same thing keeps its place and icon.</summary>
    public ObservableCollection<TraitOptionViewModel> Options { get; } = [];

    public bool IsEnabled
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public TraitSidecarViewModel? Sidecar
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>The entry shown; setting it is the user picking one.</summary>
    public TraitOptionViewModel? Selected
    {
        get => _selected;
        set
        {
            if (value is null || ReferenceEquals(value, _selected) || !value.IsEnabled)
            {
                // a bound list sets null while its items change; show the value again
                this.RaisePropertyChanged();
                return;
            }
            this.RaiseAndSetIfChanged(ref _selected, value);
            IsOwn = !value.IsNone;
            this.RaisePropertyChanged(nameof(IsSet));
            this.RaisePropertyChanged(nameof(IsOwn));
            _pick(value);
        }
    }

    /// <summary>Whether the entry shown is something other than none.</summary>
    public bool IsSet => _selected is { IsNone: false };

    /// <summary>Whether what it shows is something the project set.</summary>
    public bool IsOwn
    {
        get => IsSet && field;
        private set;
    }

    /// <param name="options">Its entries.</param>
    /// <param name="value">The entry the records have, one of <paramref name="options"/>.</param>
    /// <param name="pick">Called when the user picks another entry.</param>
    /// <param name="enabled">Whether it can be changed.</param>
    /// <param name="sidecar">A button beside it.</param>
    /// <param name="own">Whether the project set <paramref name="value"/>.</param>
    public TraitDropdownViewModel Update(
        IReadOnlyList<TraitOptionViewModel> options, TraitOptionViewModel? value, Action<TraitOptionViewModel> pick, bool enabled = true, TraitSidecarViewModel? sidecar = null, bool own = false)
    {
        var kept = TraitOptionSameness.Kept(Options, options);
        CollectionSync.To(Options, kept);
        (_pick, IsEnabled, Sidecar, IsOwn) = (pick, enabled, sidecar, own);
        var shown = value is null ? null : kept[IndexOf(options, value)];
        // an entry in several sections stays shown in the one it was picked from
        Show(_selected is { Key: not null } && _selected.Key == shown?.Key && kept.Exists(o => ReferenceEquals(o, _selected)) ? _selected : shown);
        return this;
    }

    /// <summary>Shows an entry without handing it on.</summary>
    public void Show(TraitOptionViewModel? value)
    {
        _selected = value;
        this.RaisePropertyChanged(nameof(Selected));
        this.RaisePropertyChanged(nameof(IsSet));
        this.RaisePropertyChanged(nameof(IsOwn));
    }

    private static int IndexOf(IReadOnlyList<TraitOptionViewModel> options, TraitOptionViewModel value)
    {
        for (var i = 0; i < options.Count; i++)
        {
            if (ReferenceEquals(options[i], value))
            {
                return i;
            }
        }
        throw new ArgumentException("The value is not one of the options.", nameof(value));
    }
}
