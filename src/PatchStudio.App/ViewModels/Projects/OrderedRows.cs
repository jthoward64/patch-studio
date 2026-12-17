// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;
using System.Reactive;
using System.Reactive.Linq;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>What changes the rows of an ordered list, acting on the one selected.</summary>
internal abstract class OrderedRows : ReactiveObject
{
    /// <summary>Adds a new row after the selected one, or at the end.</summary>
    public abstract ReactiveCommand<Unit, Unit> Add { get; }

    public abstract ReactiveCommand<Unit, Unit> Remove { get; }

    public abstract ReactiveCommand<Unit, Unit> MoveUp { get; }

    public abstract ReactiveCommand<Unit, Unit> MoveDown { get; }
}

/// <summary>An ordered list of rows the user adds to, removes from and moves.</summary>
internal sealed class OrderedRows<T> : OrderedRows
    where T : class
{
    /// <param name="make">Makes a new row; null to add none.</param>
    public OrderedRows(Func<Task<T?>> make)
    {
        var selected = this.WhenAnyValue(t => t.Selected);
        Add = ReactiveCommand.CreateFromTask(async () =>
        {
            if (await make().ConfigureAwait(true) is { } row)
            {
                Rows.Insert(Selected is { } at ? Rows.IndexOf(at) + 1 : Rows.Count, row);
                Selected = row;
            }
        });
        Remove = ReactiveCommand.Create(() =>
        {
            var at = Rows.IndexOf(Selected!);
            Rows.RemoveAt(at);
            Selected = Rows.Count == 0 ? null : Rows[Math.Min(at, Rows.Count - 1)];
        }, selected.Select(s => s is not null));
        MoveUp = ReactiveCommand.Create(() => Move(-1), selected.Select(s => s is not null && Rows.IndexOf(s) > 0));
        MoveDown = ReactiveCommand.Create(() => Move(1), selected.Select(s => s is not null && Rows.IndexOf(s) < Rows.Count - 1));
    }

    public ObservableCollection<T> Rows { get; } = [];

    public T? Selected
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public override ReactiveCommand<Unit, Unit> Add { get; }

    public override ReactiveCommand<Unit, Unit> Remove { get; }

    public override ReactiveCommand<Unit, Unit> MoveUp { get; }

    public override ReactiveCommand<Unit, Unit> MoveDown { get; }

    /// <summary>Puts other rows in place of these, none selected.</summary>
    public void Fill(IEnumerable<T> rows)
    {
        Selected = null;
        Rows.Clear();
        foreach (var row in rows)
        {
            Rows.Add(row);
        }
    }

    private void Move(int by)
    {
        var moved = Selected!;
        var at = Rows.IndexOf(moved);
        Rows.Move(at, at + by);
        // a list showing them lets go of a row it moves
        Selected = moved;
        this.RaisePropertyChanged(nameof(Selected));
    }
}
