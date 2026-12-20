// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.ViewModels.Import;
using ReactiveUI.Reactive;
using ReactiveUI.Avalonia.Reactive;

namespace PatchStudio.Views.Import;

internal sealed partial class NpcChoicesImportWindow : ReactiveWindow<NpcChoicesImportViewModel>
{
    public NpcChoicesImportWindow()
    {
        InitializeComponent();
        this.WhenActivated(disposables => disposables(ViewModel!.Close.Subscribe(_ => Close())));
    }
}
