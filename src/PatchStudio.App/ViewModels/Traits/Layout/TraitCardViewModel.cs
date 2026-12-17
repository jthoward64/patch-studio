// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.ComponentModel;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Traits.Layout;

/// <summary>Nodes on a card of their own, titled by its name when it has one.</summary>
internal sealed class TraitCardViewModel : TraitSectionViewModel
{
    private List<TraitDropdownViewModel> _titled = [];

    public TraitCardViewModel(string? name)
        : base(name) => Children.CollectionChanged += (_, _) => Follow();

    /// <summary>Whether a dropdown its title names shows something other than none.</summary>
    public bool IsSet => _titled.Any(d => d.IsSet);

    /// <summary>Whether a dropdown its title names shows something the project set.</summary>
    public bool IsOwn => _titled.Any(d => d.IsOwn);

    // the title names the dropdowns before the first child with a name of its own
    private void Follow()
    {
        foreach (var dropdown in _titled)
        {
            dropdown.PropertyChanged -= DropdownChanged;
        }
        _titled = [.. Children.TakeWhile(c => c.Name is null).Select(Dropdown).OfType<TraitDropdownViewModel>()];
        foreach (var dropdown in _titled)
        {
            dropdown.PropertyChanged += DropdownChanged;
        }
        Raise();
    }

    private static TraitDropdownViewModel? Dropdown(TraitNodeViewModel node) => node switch
    {
        TraitSelectViewModel select => select.Dropdown,
        TraitChoiceViewModel choice => choice.Dropdown,
        _ => null,
    };

    private void DropdownChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(TraitDropdownViewModel.IsSet) or nameof(TraitDropdownViewModel.IsOwn))
        {
            Raise();
        }
    }

    private void Raise()
    {
        this.RaisePropertyChanged(nameof(IsSet));
        this.RaisePropertyChanged(nameof(IsOwn));
    }
}
