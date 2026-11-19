// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;
using Avalonia.Controls;

namespace PatchStudio.Views.Settings;

[SuppressMessage("Performance", "CA1812", Justification = "Created by the data templates in SettingsWindow.axaml")]
internal sealed partial class ProjectSettingsView : UserControl
{
    public ProjectSettingsView() => InitializeComponent();
}
