// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.ViewModels;
using ReactiveUI.Avalonia.Reactive;

namespace PatchStudio.Views;

internal sealed partial class MainWindow : ReactiveWindow<MainWindowViewModel>
{
    public MainWindow() => InitializeComponent();
}
