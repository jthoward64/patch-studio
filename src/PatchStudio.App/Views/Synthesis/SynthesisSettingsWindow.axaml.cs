// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using PatchStudio.ViewModels.Synthesis;
using PatchStudio.Views.Controls;
using PatchStudio.Views.Projects;

namespace PatchStudio.Views.Synthesis;

/// <summary>Edits a Synthesis patcher's settings before it runs: true to run.</summary>
internal sealed partial class SynthesisSettingsWindow : Window
{
    public SynthesisSettingsWindow() => InitializeComponent();

    public SynthesisSettingsWindow(SynthesisSettingsViewModel settings)
        : this()
    {
        DataContext = settings;
        var asking = settings.Modlist.AskRecord.RegisterHandler(async context =>
            context.SetOutput(await new PickRecordWindow(context.Input).ShowDialog<bool>(this).ConfigureAwait(true)));
        Closed += (_, _) => asking.Dispose();
    }

    private void Use(object? sender, RoutedEventArgs e)
    {
        if (DataContext is SynthesisSettingsViewModel settings && settings.Check())
        {
            Close(true);
        }
    }

    // the switch stays on JSON that does not read, which its binding does not see
    private void Switched(object? sender, RoutedEventArgs e)
    {
        if (sender is SegmentedSwitch json && DataContext is SynthesisSettingsViewModel settings)
        {
            json.SetCurrentValue(SegmentedSwitch.SelectedValueProperty, settings.IsJson);
        }
    }

    private void Cancel(object? sender, RoutedEventArgs e) => Close(false);
}
