// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using PatchStudio.ViewModels.Projects.Proposals;

namespace PatchStudio.Views.Projects;

/// <summary>Shows the outfits proposed from the selected armors: true to make those taken.</summary>
internal sealed partial class CreateOutfitsWindow : Window
{
    public CreateOutfitsWindow() => InitializeComponent();

    public CreateOutfitsWindow(CreateOutfitsViewModel outfits)
        : this() => DataContext = outfits;

    private void Create(object? sender, RoutedEventArgs e) => Close(true);

    private void Cancel(object? sender, RoutedEventArgs e) => Close(false);
}
