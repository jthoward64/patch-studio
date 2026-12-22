// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Markup.Xaml.MarkupExtensions;

namespace PatchStudio.Views.Health;

/// <summary>A small ring turning while something runs, the size of the glyph it stands in for.</summary>
internal sealed class RunningRing : ProgressBar
{
    public RunningRing()
    {
        (IsIndeterminate, Width, Height, MinWidth, MinHeight) = (true, 14, 14, 0, 0);
        this[!ThemeProperty] = new DynamicResourceExtension("ProgressRing");
    }

    protected override Type StyleKeyOverride => typeof(ProgressBar);
}
