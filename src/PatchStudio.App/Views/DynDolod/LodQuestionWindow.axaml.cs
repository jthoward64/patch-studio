// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using PatchStudio.DynDolod;
using PatchStudio.Resources;

namespace PatchStudio.Views.DynDolod;

/// <summary>Shows a message of TexGen or DynDOLOD with the answers it offers: the text of the one the user picks, null to stop the run.</summary>
internal sealed partial class LodQuestionWindow : Window
{
    public LodQuestionWindow() => InitializeComponent();

    public LodQuestionWindow(LodQuestion question)
        : this() => (DataContext, Title) = (question, Formats.Format(Formats.LodQuestionTitle, question.Program));

    private void Answer(object? sender, RoutedEventArgs e) => Close(((Control)sender!).DataContext);

    private void End(object? sender, RoutedEventArgs e) => Close(null);
}
