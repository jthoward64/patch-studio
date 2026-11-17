// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.ViewModels.Projects;
using ReactiveUI.Avalonia.Reactive;
using ReactiveUI.Reactive;

namespace PatchStudio.Views.Projects;

internal sealed partial class LayoutsWindow : ReactiveWindow<LayoutsViewModel>
{
    public LayoutsWindow()
    {
        InitializeComponent();
        this.WhenActivated(disposables => disposables(ViewModel!.Close.Subscribe(_ => Close())));
    }
}
