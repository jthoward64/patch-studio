// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.ViewModels.Projects;
using ReactiveUI.Avalonia.Reactive;
using ReactiveUI.Reactive;

namespace PatchStudio.Views.Projects;

internal sealed partial class ModlistPickerWindow : ReactiveWindow<ModlistPickerViewModel>
{
    public ModlistPickerWindow()
    {
        InitializeComponent();
        this.WhenActivated(disposables =>
        {
            disposables(ViewModel!.Choose.Subscribe(Close));
            disposables(ViewModel.Cancel.Subscribe(Close));
            disposables(ViewModel.Add.Subscribe(Close));
        });
    }
}
