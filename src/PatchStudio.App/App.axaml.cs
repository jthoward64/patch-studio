// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using PatchStudio.Core.Patchers;
using PatchStudio.ViewModels;
using PatchStudio.Views;

namespace PatchStudio;

internal sealed partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var patchers = PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers"));
            using (WaylandSession.Name(WindowSession.MainWindow))
            {
                desktop.MainWindow = new MainWindow { ViewModel = new MainWindowViewModel(patchers, UserData.Default) };
            }
        }
        base.OnFrameworkInitializationCompleted();
    }
}
