// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;

namespace PatchStudio.Views.Models;

internal sealed partial class TextureView : UserControl
{
    public TextureView()
    {
        InitializeComponent();
        Image.ZoomLevels = [.. ZoomSteps(Image.MinZoom, Image.MaxZoom)];
    }

    /// <summary>Zoom percentages from <paramref name="min"/> to <paramref name="max"/>, three to a doubling about 100, so a wheel notch scales alike at any zoom.</summary>
    internal static IEnumerable<int> ZoomSteps(int min, int max)
    {
        var last = min - 1;
        for (var step = (int)Math.Floor(3 * Math.Log2(min / 100.0)); last < max; step++)
        {
            var zoom = Math.Clamp((int)Math.Round(100 * Math.Pow(2, step / 3.0)), min, max);
            if (zoom > last)
            {
                last = zoom;
                yield return zoom;
            }
        }
    }
}
