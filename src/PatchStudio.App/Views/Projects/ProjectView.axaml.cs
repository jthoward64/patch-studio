// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;
using Avalonia.Controls;

namespace PatchStudio.Views.Projects;

[SuppressMessage("Performance", "CA1812", Justification = "Created by the data template in MainWindow.axaml")]
internal sealed partial class ProjectView : UserControl
{
    public ProjectView() => InitializeComponent();
}
