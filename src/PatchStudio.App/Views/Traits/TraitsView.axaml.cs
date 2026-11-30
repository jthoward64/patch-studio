// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using PatchStudio.ViewModels;
using PatchStudio.ViewModels.Traits;

namespace PatchStudio.Views.Traits;

internal sealed partial class TraitsView : UserControl
{
    private IDisposable? _revealing;
    private IDisposable? _editing;

    public TraitsView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => Watch();
        AttachedToVisualTree += (_, _) => Watch();
        DetachedFromVisualTree += (_, _) =>
        {
            _revealing?.Dispose();
            _editing?.Dispose();
        };
        // a field set by hand takes what was typed once the user leaves it, as well as on Enter
        AddHandler(LostFocusEvent, (_, e) =>
        {
            if (e.Source is TextBox { DataContext: RecordFieldViewModel field })
            {
                field.Commit.Run();
            }
        }, RoutingStrategies.Bubble);
    }

    // a section asked for is scrolled to once it is drawn; the preset editor opens over the window
    private void Watch()
    {
        _editing?.Dispose();
        _editing = (DataContext as TraitsViewModel)?.Presets.ShowEditor.RegisterHandler(async context =>
        {
            using var editor = context.Input;
            if (TopLevel.GetTopLevel(this) is Window owner)
            {
                await new PresetEditorWindow { DataContext = editor }.ShowDialog(owner).ConfigureAwait(true);
            }
            context.SetOutput(System.Reactive.Unit.Default);
        });
        _revealing?.Dispose();
        _revealing = (DataContext as TraitsViewModel)?.Revealing.Subscribe(layout => Dispatcher.UIThread.Post(
            () => this.GetVisualDescendants().OfType<StackPanel>().FirstOrDefault(p => p.DataContext == layout)?.BringIntoView(), DispatcherPriority.Background));
    }
}
