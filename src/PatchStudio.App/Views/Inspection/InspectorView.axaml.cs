// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Layout;
using Avalonia.Media;
using PatchStudio.ViewModels.Inspection;

namespace PatchStudio.Views.Inspection;

[SuppressMessage("Performance", "CA1812", Justification = "Created by the data template in ProjectView.axaml")]
internal sealed partial class InspectorView : UserControl
{
    private const int FixedColumns = 2;

    private static readonly FuncValueConverter<bool, FontWeight> Bold = new(changed => changed ? FontWeight.Bold : FontWeight.Normal);

    private InspectorViewModel? _viewModel;

    public InspectorView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => Attach(DataContext as InspectorViewModel);
    }

    private void Attach(InspectorViewModel? viewModel)
    {
        _viewModel?.PropertyChanged -= PluginsChanged;
        _viewModel = viewModel;
        _viewModel?.PropertyChanged += PluginsChanged;
        BuildPluginColumns();
    }

    private void PluginsChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(InspectorViewModel.Plugins))
        {
            BuildPluginColumns();
        }
    }

    // one column per plugin in the record's chain, which varies by record
    private void BuildPluginColumns()
    {
        while (Fields.Columns.Count > FixedColumns)
        {
            Fields.Columns.RemoveAt(FixedColumns);
        }
        var plugins = _viewModel?.Plugins ?? [];
        for (var i = 0; i < plugins.Count; i++)
        {
            var index = i;
            Fields.Columns.Add(new DataGridTemplateColumn
            {
                Header = plugins[i],
                Width = new DataGridLength(160),
                CellTemplate = new FuncDataTemplate<InspectorRowViewModel>((_, _) => new TextBlock
                {
                    VerticalAlignment = VerticalAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    Margin = new Avalonia.Thickness(4, 0),
                    [!TextBlock.TextProperty] = new Binding($"Cells[{index}].Text"),
                    [!TextBlock.FontWeightProperty] = new Binding($"Cells[{index}].Changed") { Converter = Bold },
                    [!ToolTip.TipProperty] = new Binding($"Cells[{index}].Text"),
                }),
            });
        }
    }
}
