// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Traits.Layout;

/// <summary>A dropdown of branches showing the chosen one, whose content is made only once it is chosen.</summary>
internal sealed class TraitChoiceViewModel(string? name) : TraitNodeViewModel(name)
{
    private Func<string, TraitNodeViewModel?> _content = _ => null;

    public TraitDropdownViewModel Dropdown { get; } = new();

    /// <summary>The chosen branch's content.</summary>
    public TraitNodeViewModel? Content
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <param name="options">An entry for none, keyed null, and one per branch, keyed by its name.</param>
    /// <param name="chosen">The branch shown; null for none.</param>
    /// <param name="content">Makes or updates a branch's content, by name.</param>
    /// <param name="choose">Called with the branch the user chooses, or null for none.</param>
    /// <param name="sidecar">Makes a button beside the dropdown from a way to choose a branch.</param>
    /// <param name="own">Whether the project set what the chosen branch holds.</param>
    public TraitChoiceViewModel Update(
        IReadOnlyList<TraitOptionViewModel> options,
        string? chosen,
        Func<string, TraitNodeViewModel?> content,
        Action<string?> choose,
        Func<Action<string>, TraitSidecarViewModel>? sidecar,
        bool own)
    {
        _content = content;
        Dropdown.Update(
            options,
            options.FirstOrDefault(o => o.Key == chosen),
            o =>
            {
                choose(o.Key);
                Content = o.Key is null ? null : _content(o.Key);
            },
            sidecar: sidecar?.Invoke(Pick),
            own: own);
        Content = chosen is null ? null : content(chosen);
        return this;
    }

    private void Pick(string branch)
    {
        if (Dropdown.Options.FirstOrDefault(o => o.Key == branch) is { } option)
        {
            Dropdown.Selected = option;
        }
    }
}
