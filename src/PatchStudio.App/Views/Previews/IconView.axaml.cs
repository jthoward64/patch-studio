// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;
using Avalonia.Controls;

namespace PatchStudio.Views.Previews;

[SuppressMessage("Performance", "CA1812", Justification = "Created by PreviewsView.axaml and TraitsView.axaml")]
internal sealed partial class IconView : UserControl
{
    public IconView() => InitializeComponent();
}
