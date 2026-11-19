// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.Views;

/// <summary>Lists a project's problems, each with the rule it is with to open or take back.</summary>
internal sealed partial class ProblemsWindow : Window
{
    public ProblemsWindow() => InitializeComponent();

    public ProblemsWindow(IProblemList problems)
        : this() => DataContext = problems;

    private async void OpenFileClicked(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { DataContext: ProblemRowViewModel { File: { } file } })
        {
            await Launcher.LaunchFileInfoAsync(new FileInfo(file)).ConfigureAwait(true);
        }
    }

    private void CloseClicked(object? sender, RoutedEventArgs e) => Close();
}
