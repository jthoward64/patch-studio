// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Media;
using Avalonia.Media.Immutable;
using PatchStudio.Core.MeshShape;

namespace PatchStudio.ViewModels.Models;

/// <summary>The colour each kind of mesh shape ray is drawn in, in the 3D view and in its legend.</summary>
internal static class RayColours
{
    public static Color Of(RayKind kind) => kind switch
    {
        RayKind.Blocked => Color.FromRgb(80, 200, 110),
        RayKind.SeeThrough => Color.FromRgb(230, 200, 60),
        _ => Color.FromRgb(220, 70, 70),
    };

    public static IBrush Covered { get; } = new ImmutableSolidColorBrush(Of(RayKind.Blocked));

    public static IBrush SeeThrough { get; } = new ImmutableSolidColorBrush(Of(RayKind.SeeThrough));

    public static IBrush Open { get; } = new ImmutableSolidColorBrush(Of(RayKind.Open));
}
