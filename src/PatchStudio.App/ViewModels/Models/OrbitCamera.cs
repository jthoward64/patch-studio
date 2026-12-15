// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;

namespace PatchStudio.ViewModels.Models;

/// <summary>Where an <see cref="Orbit"/> puts a y-up camera, and how dragging pans it.</summary>
internal static class OrbitCamera
{
    /// <summary>Where the camera sits and the point it looks at, orbiting a centre from the distance that frames what is drawn.</summary>
    public static (Vector3 Eye, Vector3 Target) Place(Orbit orbit, Vector3 centre, float distance)
    {
        var (yaw, pitch) = (orbit.Yaw * MathF.PI / 180, orbit.Pitch * MathF.PI / 180);
        var back = new Vector3(MathF.Cos(pitch) * MathF.Sin(yaw), MathF.Sin(pitch), MathF.Cos(pitch) * MathF.Cos(yaw));
        var right = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, back));
        var up = Vector3.Cross(back, right);
        var target = centre + (((right * orbit.Pan.X) + (up * orbit.Pan.Y)) * distance);
        return (target + (back * distance * orbit.Zoom), target);
    }

    /// <summary>The pan that keeps the point looked at under the pointer as it moves by a delta, in a view that many pixels high seeing that many degrees top to bottom.</summary>
    public static Vector2 Pan(Orbit orbit, Vector2 delta, float height, float fieldOfView)
    {
        var perPixel = 2 * orbit.Zoom * MathF.Tan(fieldOfView * MathF.PI / 360) / height;
        return orbit.Pan + (new Vector2(-delta.X, delta.Y) * perPixel);
    }
}
