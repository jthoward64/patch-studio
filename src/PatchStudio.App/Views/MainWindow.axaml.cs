// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using PatchStudio.ViewModels;
using PatchStudio.Views.Modlists;
using ReactiveUI.Avalonia.Reactive;
using ReactiveUI.Reactive;

namespace PatchStudio.Views;

internal sealed partial class MainWindow : ReactiveWindow<MainWindowViewModel>
{
    public MainWindow()
    {
        InitializeComponent();
        this.WhenActivated(disposables => disposables(ViewModel!.ShowModlists.RegisterHandler(async context =>
        {
            await new ModlistsWindow { ViewModel = context.Input }.ShowDialog(this).ConfigureAwait(true);
            context.SetOutput(Unit.Default);
        })));
    }
}
