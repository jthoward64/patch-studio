// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Linq;
using PatchStudio.Resources;
using PatchStudio.Settings;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>The record list's saved filters: the current chips saved by name, and each saved one applied in their place or deleted.</summary>
internal sealed class SavedFiltersViewModel : ReactiveObject, IDisposable
{
    private readonly IDisposable _rows;

    public SavedFiltersViewModel(SavedFilters store, RecordFilters filters)
    {
        _rows = store.WhenAnyValue(s => s.All).Subscribe(all => Rows = [.. all.Select(f => new SavedFilterRow(f, () => filters.Apply(f), () => store.Delete(f.Name)))]);
        Save = ReactiveCommand.Create(
            () =>
            {
                store.Save(filters.Snapshot(Name.Trim()));
                Name = "";
            },
            this.WhenAnyValue(s => s.Name).CombineLatest(filters.WhenAnyValue(f => f.HasChips), (name, chips) => chips && !string.IsNullOrWhiteSpace(name)));
    }

    public IReadOnlyList<SavedFilterRow> Rows
    {
        get;
        private set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(None));
        }
    } = [];

    /// <summary>Whether nothing is saved yet.</summary>
    public bool None => Rows.Count == 0;

    /// <summary>What the current chips are saved as.</summary>
    public string Name
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    /// <summary>Saves the chips under <see cref="Name"/>, in place of a filter of that name.</summary>
    public ReactiveCommand<Unit, Unit> Save { get; }

    public void Dispose() => _rows.Dispose();
}

/// <summary>A saved filter, to apply or delete.</summary>
internal sealed class SavedFilterRow(SavedFilter filter, Action apply, Action delete)
{
    public string Name => filter.Name;

    public string ApplyName => Formats.Format(Formats.SavedFilterApply, filter.Name);

    public string DeleteName => Formats.Format(Formats.SavedFilterDelete, filter.Name);

    public ReactiveCommand<Unit, Unit> Apply { get; } = ReactiveCommand.Create(apply);

    public ReactiveCommand<Unit, Unit> Delete { get; } = ReactiveCommand.Create(delete);
}
