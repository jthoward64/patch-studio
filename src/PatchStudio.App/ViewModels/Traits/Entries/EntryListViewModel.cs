// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;
using System.Reactive;
using PatchStudio.Core.Patching;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Traits.Entries;

/// <summary>The selected NPCs' factions, perks, spells or inventory, and a search to add more.</summary>
/// <param name="kind">Which.</param>
/// <param name="name">What it is called.</param>
/// <param name="change">Gives the NPCs something or takes it out.</param>
internal sealed class EntryListViewModel(NpcEntryKind kind, string name, Func<EntryChange, Task> change) : ReactiveObject, ISkippable
{
    public NpcEntryKind Kind => kind;

    public string Name => name;

    /// <inheritdoc />
    public string? Skipped
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Updated in place, keeping rows that still match.</summary>
    public ObservableCollection<EntryRow> Rows { get; } = [];

    /// <summary>Everything that can be added, replaced whole when it changes.</summary>
    public IReadOnlyList<LinkChoice> Choices
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>Always none; picking a choice gives it to the NPCs.</summary>
    public LinkChoice? Adding
    {
        get => null;
        set
        {
            if (value?.Form is { } form)
            {
                Change.Run(new EntryChange(kind, form, true));
            }
            this.RaisePropertyChanged();
        }
    }

    /// <summary>Makes a row's <see cref="EntryRow.Remove"/> or <see cref="EntryRow.Fill"/>.</summary>
    public ReactiveCommand<EntryChange, Unit> Change { get; } = ReactiveCommand.CreateFromTask(change);

    public void Show(IReadOnlyList<EntryRow> rows, IReadOnlyList<LinkChoice> choices)
    {
        CollectionSync.To(Rows, CollectionSync.Kept(Rows, rows));
        Choices = choices;
    }
}
