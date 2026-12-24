// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using PatchStudio.Core.Patchers;
using PatchStudio.Logging;
using PatchStudio.Resources;
using PatchStudio.ViewModels;
using PatchStudio.Views;

namespace PatchStudio;

internal sealed partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
        DockStrings.AddTo(Resources);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        AppLogging.Start();
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), UserData.Default);
            UnwatchedFailures.Handler.Show = main.ShowFailure;
            // Needs the xdg-session-management fork of Avalonia.Wayland
            // using (WaylandSession.Name(WindowSession.MainWindow))
            desktop.MainWindow = new MainWindow { ViewModel = main };
            ((System.Windows.Input.ICommand)main.ReopenLast).Execute(null);
        }
        base.OnFrameworkInitializationCompleted();
    }
}
