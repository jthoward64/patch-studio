// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;

namespace PatchStudio.Views.Controls;

/// <summary>A form's settings, one row each.</summary>
internal sealed partial class SettingRows : ItemsControl
{
    public SettingRows() => InitializeComponent();

    protected override Type StyleKeyOverride => typeof(ItemsControl);
}
