// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.Views.Projects;

/// <summary>Lists what a piece of work left to know about, under its title and what the lines are.</summary>
internal sealed partial class NoticeListWindow : Window
{
    public NoticeListWindow() => InitializeComponent();

    public NoticeListWindow(NoticeList notice)
        : this()
    {
        Title = notice.Title;
        Intro.Text = notice.Intro;
        List.ItemsSource = notice.Lines;
    }

    private void Dismiss(object? sender, RoutedEventArgs e) => Close();
}
