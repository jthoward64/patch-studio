// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using PatchStudio.ViewModels.Inspection;

namespace PatchStudio.Views.Inspection;

/// <summary>A record's versions side by side, its fields staying put as the plugins scroll sideways.</summary>
internal sealed partial class CompareWindow : Window
{
    private readonly IDisposable? _columns;

    public CompareWindow() => InitializeComponent();

    public CompareWindow(CompareViewModel compare)
        : this()
    {
        DataContext = compare;
        _columns = compare.WhenAnyValue(c => c.Columns).Subscribe(Lay);
    }

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        _columns?.Dispose();
    }

    private void Lay(IReadOnlyList<CompareColumn> columns)
    {
        while (Fields.Columns.Count > 1)
        {
            Fields.Columns.RemoveAt(Fields.Columns.Count - 1);
        }
        for (var i = 0; i < columns.Count; i++)
        {
            Fields.Columns.Add(Column(columns[i], i));
        }
    }

    private static DataGridTemplateColumn Column(CompareColumn column, int index)
    {
        var header = new TextBlock { Text = column.Name, TextTrimming = TextTrimming.CharacterEllipsis };
        header.Classes.Set("secondary", column.Offered);
        ToolTip.SetTip(header, column.Name);
        return new()
        {
            Header = header,
            Width = new DataGridLength(180),
            MinWidth = 60,
            // rows swapped while columns are laid anew may still hold the last record's
            CellTemplate = new FuncDataTemplate<CompareRowViewModel>((row, _) => Cell(row?.Cells.ElementAtOrDefault(index))),
        };
    }

    private static TextBlock Cell(CompareCell? cell)
    {
        var text = new TextBlock
        {
            Text = cell?.Text,
            Margin = new(4, 0),
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
            FontWeight = cell is { Changed: true } ? FontWeight.Bold : FontWeight.Normal,
        };
        text.Classes.Set("danger", cell is { Lost: true });
        ToolTip.SetTip(text, cell?.Text);
        return text;
    }

    private void CloseClicked(object? sender, RoutedEventArgs e) => Close();
}
