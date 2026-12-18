// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.Views.Projects;

/// <summary>Lists what a piece of work left to know about, under its title and what the rows are, then what each part of it left.</summary>
internal sealed partial class NoticeListWindow : Window
{
    public NoticeListWindow() => InitializeComponent();

    public NoticeListWindow(NoticeList notice)
        : this()
    {
        Title = notice.Title;
        Intro.Text = notice.Intro;
        List.ItemsSource = notice.Rows;
        Sections.ItemsSource = notice.Sections;
        if (notice.Link is { } link)
        {
            (Link.Content, Link.Tag, Link.IsVisible) = (link.Label, link.Target, true);
        }
    }

    private async void OpenLink(object? sender, RoutedEventArgs e)
    {
        if (Link.Tag is Uri target)
        {
            await Launcher.LaunchUriAsync(target).ConfigureAwait(true);
        }
    }

    private async void OpenSectionLink(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { DataContext: NoticeLink link })
        {
            await Launcher.LaunchUriAsync(link.Target).ConfigureAwait(true);
        }
    }

    private async void OpenPage(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { DataContext: NoticeRow { Page: { } page } })
        {
            await Launcher.LaunchUriAsync(page).ConfigureAwait(true);
        }
    }

    private void Dismiss(object? sender, RoutedEventArgs e) => Close();
}
