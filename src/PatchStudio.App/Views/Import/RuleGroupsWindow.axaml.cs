// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.ViewModels.Import;
using ReactiveUI.Avalonia.Reactive;
using ReactiveUI.Reactive;

namespace PatchStudio.Views.Import;

internal sealed partial class RuleGroupsWindow : ReactiveWindow<RuleGroupsViewModel>
{
    public RuleGroupsWindow()
    {
        InitializeComponent();
        this.WhenActivated(disposables =>
        {
            disposables(ViewModel!.Choose.Subscribe(Close));
            disposables(ViewModel.Cancel.Subscribe(Close));
        });
    }
}
