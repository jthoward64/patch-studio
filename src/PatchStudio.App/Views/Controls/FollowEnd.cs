// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia;
using Avalonia.Controls;

namespace PatchStudio.Views.Controls;

/// <summary>Keeps a scroll viewer at its end as what it shows grows, while it was there.</summary>
internal static class FollowEnd
{
    public static readonly AttachedProperty<bool> IsOnProperty = AvaloniaProperty.RegisterAttached<ScrollViewer, bool>("IsOn", typeof(FollowEnd));

    static FollowEnd() => IsOnProperty.Changed.AddClassHandler<ScrollViewer>((viewer, e) =>
    {
        if (e.NewValue is true)
        {
            Follow(viewer);
        }
    });

    public static bool GetIsOn(ScrollViewer viewer) => viewer.GetValue(IsOnProperty);

    public static void SetIsOn(ScrollViewer viewer, bool value) => viewer.SetValue(IsOnProperty, value);

    private static void Follow(ScrollViewer viewer)
    {
        var atEnd = true;
        viewer.ScrollChanged += (_, e) =>
        {
            if (e.ExtentDelta.Y > 0 && atEnd)
            {
                viewer.ScrollToEnd();
                return;
            }
            atEnd = viewer.Offset.Y >= viewer.Extent.Height - viewer.Viewport.Height - 1;
        };
    }
}
