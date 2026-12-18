// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using PatchStudio.ViewModels.Projects.Placement;

namespace PatchStudio.Views.Projects;

/// <summary>Asks what the new list of the selected items is called and which loot lists it goes in: true to make it.</summary>
internal sealed partial class AddToLootListsWindow : Window
{
    public AddToLootListsWindow() => InitializeComponent();

    public AddToLootListsWindow(AddToLootListsViewModel lists)
        : this() => DataContext = lists;

    private void Add(object? sender, RoutedEventArgs e) => Close(true);

    private void Cancel(object? sender, RoutedEventArgs e) => Close(false);
}
