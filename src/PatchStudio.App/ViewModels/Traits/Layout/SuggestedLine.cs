// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Traits.Layout;

/// <summary>What is suggested of a select's or list's Traits, shown as lines under it.</summary>
internal sealed class SuggestedLine : ReactiveObject
{
    private IReadOnlyList<string> _traits = [];

    /// <summary>In the order of its Traits; updated as the Traits or the suggestions change.</summary>
    public IReadOnlyList<SuggestionViewModel> Suggestions
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <param name="traits">Its Traits, by qualified name.</param>
    /// <param name="suggested">What is suggested, by qualified name.</param>
    public void Show(IReadOnlyList<string> traits, IReadOnlyDictionary<string, SuggestionViewModel> suggested)
    {
        _traits = traits;
        Show(suggested);
    }

    /// <param name="suggested">What is suggested, by qualified name.</param>
    public void Show(IReadOnlyDictionary<string, SuggestionViewModel> suggested)
    {
        List<SuggestionViewModel> shown = [.. _traits.Select(suggested.GetValueOrDefault).OfType<SuggestionViewModel>()];
        if (!shown.SequenceEqual(Suggestions))
        {
            Suggestions = shown;
        }
    }
}
