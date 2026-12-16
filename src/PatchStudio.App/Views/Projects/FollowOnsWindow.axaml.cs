// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.Views.Projects;

/// <summary>Asks which Trait groups a pass of a run's follow-ons reaches to apply: true to go on.</summary>
internal sealed partial class FollowOnsWindow : Window
{
    public FollowOnsWindow() => InitializeComponent();

    public FollowOnsWindow(FollowOnsViewModel followOns)
        : this() => DataContext = followOns;

    private void Apply(object? sender, RoutedEventArgs e) => Close(true);

    private void Cancel(object? sender, RoutedEventArgs e) => Close(false);
}
