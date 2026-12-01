// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using Avalonia;
using Avalonia.Controls;
using PatchStudio.ViewModels.Traits;
using PatchStudio.Views.Controls;

namespace PatchStudio.Views.Traits;

/// <summary>The presets to pick from and the button editing them; the editor opens over the window.</summary>
internal sealed partial class PresetsBar : UserControl
{
    private IDisposable? _editing;
    private IDisposable? _opening;

    public PresetsBar()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => Watch();
        AttachedToVisualTree += (_, _) => Watch();
        DetachedFromVisualTree += (_, _) =>
        {
            _editing?.Dispose();
            _opening?.Dispose();
        };
        Presets.GetObservable(SearchComboBox.IsDropDownOpenProperty).Where(open => !open).Subscribe(_ => (DataContext as PresetsViewModel)?.IsOpen = false);
    }

    // several views show the presets; asked to open them, only the one in sight does
    private void Watch()
    {
        _opening?.Dispose();
        if (DataContext is PresetsViewModel presets)
        {
            _opening = presets.WhenAnyValue(x => x.IsOpen).Where(open => open && IsEffectivelyVisible).Subscribe(_ => Presets.IsDropDownOpen = true);
        }
        _editing?.Dispose();
        _editing = (DataContext as PresetsViewModel)?.ShowEditor.RegisterHandler(async context =>
        {
            using var editor = context.Input;
            if (TopLevel.GetTopLevel(this) is Window owner)
            {
                await new PresetEditorWindow { DataContext = editor }.ShowDialog(owner).ConfigureAwait(true);
            }
            context.SetOutput(System.Reactive.Unit.Default);
        });
    }
}
