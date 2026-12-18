// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using PatchStudio.ViewModels.Synthesis;

namespace PatchStudio.Views.Synthesis;

/// <summary>Says which programs Synthesis patchers need are missing and where to get them: true to go on.</summary>
internal sealed partial class SynthesisToolsWindow : Window
{
    public SynthesisToolsWindow() => InitializeComponent();

    public SynthesisToolsWindow(SynthesisToolsViewModel tools)
        : this() => DataContext = tools;

    private async void OpenDotnet(object? sender, RoutedEventArgs e) => await Launcher.LaunchUriAsync(SynthesisToolsViewModel.DotnetPage).ConfigureAwait(true);

    private async void OpenGit(object? sender, RoutedEventArgs e) => await Launcher.LaunchUriAsync(SynthesisToolsViewModel.GitPage).ConfigureAwait(true);

    private async void OpenWinFsp(object? sender, RoutedEventArgs e) => await Launcher.LaunchUriAsync(SynthesisToolsViewModel.WinFspPage).ConfigureAwait(true);

    private async void OpenSoftwareCenter(object? sender, RoutedEventArgs e) => await Launcher.LaunchUriAsync(SynthesisToolsViewModel.SoftwareCenterPage).ConfigureAwait(true);

    private async void CopyCommand(object? sender, RoutedEventArgs e)
    {
        if (Clipboard is { } clipboard)
        {
            await clipboard.SetTextAsync(SynthesisToolsViewModel.InstallCommand).ConfigureAwait(true);
        }
    }

    private void Go(object? sender, RoutedEventArgs e) => Close(true);

    private void Cancel(object? sender, RoutedEventArgs e) => Close(false);
}
