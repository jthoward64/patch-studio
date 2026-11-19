// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.Views.Projects;

/// <summary>Writes one of the project's own rules: true once saved.</summary>
internal sealed partial class RuleEditorWindow : Window
{
    private readonly IDisposable? _saved;

    public RuleEditorWindow() => InitializeComponent();

    public RuleEditorWindow(RuleEditorViewModel editor)
        : this()
    {
        DataContext = editor;
        _saved = editor.Save.Subscribe(rule => Close(rule is not null));
        Closed += (_, _) => _saved.Dispose();
    }

    private void Cancel(object? sender, RoutedEventArgs e) => Close(false);
}
