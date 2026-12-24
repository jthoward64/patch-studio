// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Linq;
using PatchStudio.Resources;
using PatchStudio.Settings;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects.Filters;

/// <summary>
/// The record list's saved filters: the current chips and how records sharing meshes show saved by name, and each saved one applied in their place
/// or deleted.
/// </summary>
internal sealed class SavedFiltersViewModel : ReactiveObject, IDisposable
{
    private readonly IDisposable _rows;
    private readonly ObservableAsPropertyHelper<bool> _replaces;

    /// <param name="store">Where the filters are kept.</param>
    /// <param name="filters">The chips.</param>
    /// <param name="list">The list whose grouping by meshes is saved with them.</param>
    public SavedFiltersViewModel(SavedFilters store, RecordFilters filters, RecordListViewModel list)
    {
        _rows = store.WhenAnyValue(s => s.All).Subscribe(all => Rows = [.. all.Select(f => new SavedFilterRow(f, () => Apply(f, filters, list), () => store.Delete(f.Name)))]);
        _replaces = this.WhenAnyValue(s => s.Name, s => s.Rows, (name, rows) => rows.Any(r => r.Name == name.Trim())).ToProperty(this, nameof(Replaces));
        Save = ReactiveCommand.Create(
            () =>
            {
                store.Save(filters.Snapshot(Name.Trim(), list.StackSameMeshes, list.MatchTextures));
                Name = "";
            },
            this.WhenAnyValue(s => s.Name).CombineLatest(filters.WhenAnyValue(f => f.HasChips), list.WhenAnyValue(l => l.StackSameMeshes), (name, chips, group) => (chips || group) && !string.IsNullOrWhiteSpace(name)));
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

    /// <summary>Whether saving takes the place of a filter already saved under <see cref="Name"/>.</summary>
    public bool Replaces => _replaces.Value;

    public void Dispose()
    {
        _rows.Dispose();
        _replaces.Dispose();
    }

    private static void Apply(SavedFilter filter, RecordFilters filters, RecordListViewModel list)
    {
        (list.StackSameMeshes, list.MatchTextures) = (filter.Group, filter.Textures);
        filters.Apply(filter);
    }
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
