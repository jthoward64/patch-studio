// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Resources;
using PatchStudio.ViewModels.Traits;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>One list of a rule being written, such as keywords it tests, as chips with a search over what is left to pick.</summary>
internal sealed class RulePicks<T> : ReactiveObject
    where T : notnull
{
    private readonly IReadOnlyList<(T Item, string Label)> _choices;

    /// <param name="name">What the list is called.</param>
    /// <param name="choices">What can be picked, in order, with what it is listed as.</param>
    /// <param name="chosen">What the rule holds already.</param>
    public RulePicks(string name, IEnumerable<(T Item, string Label)> choices, IEnumerable<T> chosen)
    {
        _choices = [.. choices];
        Chosen = [.. chosen];
        Chips = new RecordChips<T>(name, Strings.RuleEditorTakeOut, Strings.RuleEditorTakeOut, Change);
        Show();
    }

    public RecordChips<T> Chips { get; }

    /// <summary>What is picked, in the order picked.</summary>
    public IReadOnlyList<T> Chosen
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Picks something, whether it is among the choices or not.</summary>
    public void Pick(T item)
    {
        if (!Chosen.Contains(item))
        {
            Chosen = [.. Chosen, item];
            Show();
        }
    }

    private Task Change(ChipChange<T> change)
    {
        if (change.Held)
        {
            Pick(change.Slot);
        }
        else
        {
            Chosen = [.. Chosen.Where(c => !EqualityComparer<T>.Default.Equals(c, change.Slot))];
            Show();
        }
        return Task.CompletedTask;
    }

    private void Show() => Chips.Show(
        true,
        Chosen.Select(c => (c, _choices.FirstOrDefault(o => EqualityComparer<T>.Default.Equals(o.Item, c)).Label ?? c.ToString()!, false)),
        _choices.Where(o => !Chosen.Contains(o.Item)));
}
