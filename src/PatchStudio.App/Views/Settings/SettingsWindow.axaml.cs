// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using PatchStudio.ViewModels.Settings;
using ReactiveUI.Avalonia.Reactive;
using ReactiveUI.Reactive;

namespace PatchStudio.Views.Settings;

internal sealed partial class SettingsWindow : ReactiveWindow<SettingsViewModel>
{
    public SettingsWindow()
    {
        InitializeComponent();
        CloseGuard.Attach(this, () => ViewModel?.IsDirty == true, () => ViewModel!.ResolveUnappliedAsync());
        this.WhenActivated(disposables =>
        {
            disposables(ViewModel!.Ok.Where(applied => applied).Subscribe(_ => Close()));
            disposables(ViewModel.Cancel.Subscribe(_ => Close()));
            disposables(ViewModel.AskToApply.RegisterHandler(async context =>
                context.SetOutput(await new SaveChangesWindow(context.Input).ShowDialog<bool?>(this).ConfigureAwait(true))));
            disposables(ViewModel.AskFirst.RegisterHandler(async context =>
                context.SetOutput(await new ConfirmWindow(context.Input).ShowDialog<bool>(this).ConfigureAwait(true))));
        });
    }
}
