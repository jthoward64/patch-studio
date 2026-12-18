// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using PatchStudio.ViewModels.Projects.Proposals;

namespace PatchStudio.Views.Projects;

/// <summary>Shows the outfits proposed from the selected armors: true to make those taken.</summary>
internal sealed partial class CreateOutfitsWindow : Window
{
    public CreateOutfitsWindow() => InitializeComponent();

    public CreateOutfitsWindow(CreateOutfitsViewModel outfits)
        : this() => DataContext = outfits;

    private void FocusCard(object? sender, RoutedEventArgs e)
    {
        if (DataContext is CreateOutfitsViewModel outfits && sender is Control { DataContext: OutfitCardViewModel card })
        {
            outfits.Focused = card;
        }
    }

    private void PreviewVariant(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { DataContext: OutfitVariantViewModel variant } line && line.FindAncestorOfType<ItemsControl>()?.DataContext is OutfitCardViewModel card)
        {
            card.Previewed = variant;
        }
    }

    private void Create(object? sender, RoutedEventArgs e) => Close(true);

    private void Cancel(object? sender, RoutedEventArgs e) => Close(false);
}
