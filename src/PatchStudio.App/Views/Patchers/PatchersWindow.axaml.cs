// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.ViewModels.Patchers;
using ReactiveUI.Avalonia.Reactive;
using ReactiveUI.Reactive;

namespace PatchStudio.Views.Patchers;

internal sealed partial class PatchersWindow : ReactiveWindow<PatchersViewModel>
{
    public PatchersWindow()
    {
        InitializeComponent();
        this.WhenActivated(disposables => disposables(ViewModel!.Close.Subscribe(_ => Close())));
    }
}
