// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Controls;
using Avalonia.Data.Converters;
using Avalonia.Interactivity;
using PatchStudio.ViewModels.Health;

namespace PatchStudio.Views.Health;

/// <summary>The project's health checks: what they found on the left, the one selected on the right.</summary>
internal sealed partial class HealthWindow : Window
{
    /// <summary>How far in a finding's line starts: past its check's, and past its kind's when one heads it.</summary>
    public static readonly IValueConverter Indent = new FuncValueConverter<bool, Thickness>(underKind => new Thickness(underKind ? 36 : 18, 0, 0, 0));

    public HealthWindow() => InitializeComponent();

    public HealthWindow(HealthViewModel health)
        : this() => DataContext = health;

    private void CloseClicked(object? sender, RoutedEventArgs e) => Close();
}
