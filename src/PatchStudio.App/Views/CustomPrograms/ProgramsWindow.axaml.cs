// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using PatchStudio.Resources;
using PatchStudio.ViewModels.CustomPrograms;

namespace PatchStudio.Views.CustomPrograms;

/// <summary>Sets up the user's programs: true to run the picked one, false to only keep them, null for neither.</summary>
internal sealed partial class ProgramsWindow : Window
{
    public ProgramsWindow() => InitializeComponent();

    public ProgramsWindow(ProgramsViewModel programs)
        : this() => DataContext = programs;

    private void RunPicked(object? sender, RoutedEventArgs e) => Done(run: true);

    private void Save(object? sender, RoutedEventArgs e) => Done(run: false);

    private void Done(bool run)
    {
        if (DataContext is ProgramsViewModel programs && programs.Check(run))
        {
            Close((bool?)run);
        }
    }

    private void Cancel(object? sender, RoutedEventArgs e) => Close(null);

    private async void Browse(object? sender, RoutedEventArgs e)
    {
        if (DataContext is ProgramsViewModel { Selected: { } row }
            && await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = Strings.ProgramsPick }).ConfigureAwait(true) is [var file, ..]
            && file.TryGetLocalPath() is { } path)
        {
            row.Path = path;
        }
    }
}
