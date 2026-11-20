// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Traits.Layout;

/// <summary>Traits the records have, as chips, and a search to add more.</summary>
internal sealed class TraitListViewModel(string? name) : TraitNodeViewModel(name)
{
    private Action<string> _add = _ => { };

    /// <summary>The Traits some of the records have; updated in place.</summary>
    public ObservableCollection<TraitRowViewModel> Chips { get; } = [];

    /// <summary>The Traits none of them have, to add; updated in place.</summary>
    public ObservableCollection<TraitOptionViewModel> Choices { get; } = [];

    /// <summary>What is suggested of its Traits.</summary>
    public SuggestedLine Suggested { get; } = new();

    /// <summary>What the records' plugins gave that has been taken off, when it warns of that.</summary>
    public string? Warning
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Always none; picking a choice adds it.</summary>
    public TraitOptionViewModel? Adding
    {
        get => null;
        set
        {
            if (value?.Key is { } key)
            {
                _add(key);
            }
            this.RaisePropertyChanged();
        }
    }

    /// <param name="chips">The Traits some of the records have.</param>
    /// <param name="choices">The Traits to add, keyed by qualified name.</param>
    /// <param name="add">Adds a Trait by qualified name.</param>
    /// <param name="warning">What the records' plugins gave that has been taken off.</param>
    public TraitListViewModel Update(IReadOnlyList<TraitRowViewModel> chips, IReadOnlyList<TraitOptionViewModel> choices, Action<string> add, string? warning = null)
    {
        Warning = warning;
        CollectionSync.To(Chips, chips);
        CollectionSync.To(Choices, TraitOptionSameness.Kept(Choices, choices));
        _add = add;
        return this;
    }
}
