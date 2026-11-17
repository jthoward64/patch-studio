// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;
using Avalonia.Controls;

namespace PatchStudio.Views.Editing;

[SuppressMessage("Performance", "CA1812", Justification = "Created by the data template in ProjectView.axaml")]
internal sealed partial class ManualEditView : UserControl
{
    public ManualEditView() => InitializeComponent();
}
