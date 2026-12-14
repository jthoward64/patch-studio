// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;
using System.Reactive;
using System.Reactive.Linq;
using PatchStudio.Contract;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>A setting taking an ordered table of rows: rows added, removed, moved and edited cell by cell.</summary>
internal sealed class TableSettingViewModel : RecipeSettingViewModel
{
    private readonly TableSetting _setting;

    /// <param name="setting">The setting.</param>
    /// <param name="remembered">The rows it was last run with; null for its default.</param>
    public TableSettingViewModel(TableSetting setting, IReadOnlyList<TableRow>? remembered = null)
        : base(setting)
    {
        _setting = setting;
        Fill(remembered ?? setting.Default);
        var selected = this.WhenAnyValue(t => t.Selected);
        Add = ReactiveCommand.Create(() =>
        {
            var row = Row(new TableRow([]));
            Rows.Insert(Selected is { } at ? Rows.IndexOf(at) + 1 : Rows.Count, row);
            Selected = row;
        });
        Remove = ReactiveCommand.Create(() =>
        {
            var at = Rows.IndexOf(Selected!);
            Rows.RemoveAt(at);
            Selected = Rows.Count == 0 ? null : Rows[Math.Min(at, Rows.Count - 1)];
        }, selected.Select(s => s is not null));
        MoveUp = ReactiveCommand.Create(() => Move(-1), selected.Select(s => s is not null && Rows.IndexOf(s) > 0));
        MoveDown = ReactiveCommand.Create(() => Move(1), selected.Select(s => s is not null && Rows.IndexOf(s) < Rows.Count - 1));
        Reset = ReactiveCommand.Create(() => Fill(setting.Default));
    }

    public IReadOnlyList<TableColumn> Columns => _setting.Columns;

    public ObservableCollection<TableRowViewModel> Rows { get; } = [];

    public TableRowViewModel? Selected
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Adds an empty row after the selected one, or at the end.</summary>
    public ReactiveCommand<Unit, Unit> Add { get; }

    public ReactiveCommand<Unit, Unit> Remove { get; }

    public ReactiveCommand<Unit, Unit> MoveUp { get; }

    public ReactiveCommand<Unit, Unit> MoveDown { get; }

    /// <summary>Puts the setting's own rows back.</summary>
    public ReactiveCommand<Unit, Unit> Reset { get; }

    public override object Value => (IReadOnlyList<TableRow>)[.. Rows.Select(r => r.Row)];

    private void Fill(IReadOnlyList<TableRow> rows)
    {
        Selected = null;
        Rows.Clear();
        foreach (var row in rows)
        {
            Rows.Add(Row(row));
        }
    }

    private TableRowViewModel Row(TableRow row) => new([.. _setting.Columns.Select((c, i) => TableCellViewModel.For(c, i < row.Cells.Count ? row.Cells[i] : null))]);

    private void Move(int by)
    {
        var at = Rows.IndexOf(Selected!);
        Rows.Move(at, at + by);
        this.RaisePropertyChanged(nameof(Selected));
    }
}

/// <summary>A row of a table setting.</summary>
/// <param name="cells">A cell per column.</param>
internal sealed class TableRowViewModel(IReadOnlyList<TableCellViewModel> cells)
{
    public IReadOnlyList<TableCellViewModel> Cells => cells;

    public TableRow Row => new([.. cells.Select(c => c.Text)]);
}

/// <summary>A cell of a table setting's row, as <see cref="TableRow.Cells"/> holds it.</summary>
internal abstract class TableCellViewModel(TableColumn column) : ReactiveObject
{
    public string Label => column.Label;

    public abstract string Text { get; }

    /// <param name="column">Its column.</param>
    /// <param name="text">What the row holds; null for a new row's.</param>
    public static TableCellViewModel For(TableColumn column, string? text) => column switch
    {
        TextColumn => new TextCellViewModel(column, text ?? ""),
        ChoiceColumn choice => new ChoiceCellViewModel(choice, text),
        ToggleColumn => new ToggleCellViewModel(column, bool.TryParse(text, out var on) && on),
        _ => throw new ArgumentOutOfRangeException(nameof(column), column.GetType().Name, null),
    };
}

internal sealed class TextCellViewModel(TableColumn column, string text) : TableCellViewModel(column)
{
    public string Value
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value ?? "");
    } = text;

    public override string Text => Value;
}

internal sealed class ChoiceCellViewModel(ChoiceColumn column, string? text) : TableCellViewModel(column)
{
    public IReadOnlyList<SettingChoice> Choices => column.Choices;

    public SettingChoice Selected
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value ?? field);
    } = column.Choices.FirstOrDefault(c => c.Id == text) ?? column.Choices[0];

    public override string Text => Selected.Id;
}

internal sealed class ToggleCellViewModel(TableColumn column, bool on) : TableCellViewModel(column)
{
    public bool IsOn
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = on;

    public override string Text => IsOn ? "true" : "false";
}
