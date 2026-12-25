// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;

namespace PatchStudio.Views.Projects;

/// <summary>The saved filters, each to apply or delete, and a box to save the current ones by name.</summary>
internal sealed partial class SavedFiltersView : UserControl
{
    public SavedFiltersView() => InitializeComponent();
}
