// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using PatchStudio.Contract.MeshShape;

namespace PatchStudio.Core.MeshShape;

/// <summary>The rays a check casts, in the space the game's skeletons stand in: up is +z, the body faces +y, its left is -x.</summary>
public static class MeshShapeRays
{
    private static readonly Vector3 Up = Vector3.UnitZ;
    private static readonly Vector3 Front = Vector3.UnitY;
    private static readonly Vector3 Left = -Vector3.UnitX;
    private static readonly float GoldenAngle = MathF.PI * (3 - MathF.Sqrt(5));

    /// <param name="check">The check.</param>
    /// <param name="origin">Where the rays start.</param>
    /// <param name="axis">The direction the origin's region runs, which the aim is framed on.</param>
    /// <param name="inset">How far back each ray starts behind the origin; it reaches as far past the origin as without.</param>
    /// <param name="normal">Whether the axis is a surface's outward normal, along which an elevation of 90 casts whichever way it points.</param>
    public static IReadOnlyList<MeshShapeRay> For(MeshShapeCheck check, Vector3 origin, Vector3 axis, float inset = 0, bool normal = false)
    {
        var frame = normal ? Frame.Normal(Vector3.Normalize(axis)) : Frame.Of(Vector3.Normalize(axis));
        var aim = frame.Direction(check.Aim);
        var directions = check.Pattern switch
        {
            Cone cone => ConeDirections(frame, aim, cone),
            Fan fan => FanDirections(frame, aim, fan),
            _ => throw new NotSupportedException(check.Pattern.GetType().Name),
        };
        return [.. directions.Select(d => new MeshShapeRay(origin - (d * inset), d, check.MinDistance, check.MaxDistance + inset, check.PastSkin))];
    }

    /// <summary>The rays a check casts from each of a region's or area's starts.</summary>
    /// <param name="check">The check.</param>
    /// <param name="origins">Where the rays start.</param>
    public static IReadOnlyList<MeshShapeRay> For(MeshShapeCheck check, RayOrigins origins) =>
        [.. origins.Starts.SelectMany(s => For(check, s.Point, s.Axis, origins.Inset, origins.Normal))];

    private static Vector3[] ConeDirections(Frame frame, Vector3 aim, Cone cone)
    {
        if (cone.HalfAngle <= 0)
        {
            return [aim];
        }
        var (first, second) = Square(frame, aim, frame.Front);
        var half = cone.HalfAngle * MathF.PI / 180;
        Vector3 Tilt(float angle, float around) =>
            Vector3.Normalize((MathF.Cos(angle) * aim) + (MathF.Sin(angle) * ((MathF.Cos(around) * first) + (MathF.Sin(around) * second))));
        var count = Math.Max(1, cone.Count);
        return cone.Ring
            ? [.. Enumerable.Range(0, count).Select(i => Tilt(half, i * 2 * MathF.PI / count))]
            : [aim, .. Enumerable.Range(1, count - 1).Select(i => Tilt(half * MathF.Sqrt(i / (float)(count - 1)), i * GoldenAngle))];
    }

    private static Vector3[] FanDirections(Frame frame, Vector3 aim, Fan fan)
    {
        var (across, other) = Square(frame, aim, frame.Side);
        var span = fan.Span * MathF.PI / 180;
        var count = Math.Max(1, fan.Count);
        return
        [
            .. Enumerable.Range(0, Math.Max(1, fan.Fans)).SelectMany(k =>
            {
                var roll = (fan.Roll * MathF.PI / 180) + (k * MathF.PI / Math.Max(1, fan.Fans));
                var plane = (MathF.Cos(roll) * across) + (MathF.Sin(roll) * other);
                return Enumerable.Range(0, count).Select(i =>
                {
                    var angle = count == 1 ? 0 : -span + (2 * span * i / (count - 1));
                    return Vector3.Normalize((MathF.Cos(angle) * aim) + (MathF.Sin(angle) * plane));
                });
            }),
        ];
    }

    // two directions square to the aim and each other, the first as near the preferred one as the aim allows
    private static (Vector3 First, Vector3 Second) Square(Frame frame, Vector3 aim, Vector3 preferred)
    {
        var reference = MathF.Abs(Vector3.Dot(aim, preferred)) < 0.99f ? preferred : frame.Along;
        var first = Vector3.Normalize(Flatten(reference, aim));
        return (first, Vector3.Normalize(Vector3.Cross(aim, first)));
    }

    private static Vector3 Flatten(Vector3 v, Vector3 axis) => v - (Vector3.Dot(v, axis) * axis);

    // front: azimuth 0; side: azimuth 90, the body's left or up for a bone running sideways; along: elevation 90
    private readonly record struct Frame(Vector3 Front, Vector3 Side, Vector3 Along)
    {
        public static Frame Of(Vector3 axis)
        {
            // a bone running forward, as breasts do: azimuth 0 straight along it
            if (MathF.Abs(Vector3.Dot(axis, MeshShapeRays.Front)) > MathF.Max(MathF.Abs(Vector3.Dot(axis, Left)), MathF.Abs(Vector3.Dot(axis, Up))))
            {
                var upward = Vector3.Normalize(Flatten(Up, axis));
                return new Frame(axis, Vector3.Normalize(Vector3.Cross(upward, axis)), upward);
            }
            var sideways = MathF.Abs(Vector3.Dot(axis, Left)) > MathF.Abs(Vector3.Dot(axis, Up));
            var front = Vector3.Normalize(Flatten(MeshShapeRays.Front, axis));
            var second = sideways ? Up : Left;
            var side = Vector3.Normalize(Flatten(second, axis) - (Vector3.Dot(second, front) * front));
            var along = sideways ? axis : axis * MathF.Sign(Vector3.Dot(axis, Up));
            return new Frame(front, side, along);
        }

        // elevation 90 straight out; azimuth 0 as near the body's front as the normal allows
        public static Frame Normal(Vector3 normal)
        {
            var front = Vector3.Normalize(Flatten(MathF.Abs(Vector3.Dot(normal, MeshShapeRays.Front)) < 0.99f ? MeshShapeRays.Front : Up, normal));
            return new Frame(front, Vector3.Cross(normal, front), normal);
        }

        public Vector3 Direction(Aim aim)
        {
            var (az, el) = (aim.Azimuth * MathF.PI / 180, aim.Elevation * MathF.PI / 180);
            return Vector3.Normalize((MathF.Cos(el) * ((MathF.Cos(az) * Front) + (MathF.Sin(az) * Side))) + (MathF.Sin(el) * Along));
        }
    }
}
