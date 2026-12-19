// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using PatchStudio.Core.NpcAppearance;
using PatchStudio.ViewModels.NpcAppearance;

namespace PatchStudio.Views.NpcAppearance;

/// <summary>Asks which other NPC's face an NPC takes: the face picked, or null for none.</summary>
internal sealed partial class NpcDonorWindow : Window
{
    public NpcDonorWindow() => InitializeComponent();

    public NpcDonorWindow(NpcDonorPickerViewModel picker)
        : this()
    {
        DataContext = picker;
        Opened += (_, _) => Search.Focus();
    }

    private NpcDonor? Picked => (DataContext as NpcDonorPickerViewModel)?.Selected?.Face;

    private void Choose(object? sender, RoutedEventArgs e) => Close(Picked);

    private void ChooseRow(object? sender, TappedEventArgs e)
    {
        if (Picked is { } picked)
        {
            Close(picked);
        }
    }

    private void Cancel(object? sender, RoutedEventArgs e) => Close(null);
}
