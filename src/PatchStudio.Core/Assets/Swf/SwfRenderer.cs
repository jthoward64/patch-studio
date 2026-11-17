// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;

namespace PatchStudio.Core.Assets.Swf;

/// <summary>Flattens a display list into paths, each placed and coloured as every timeline above it places and colours it.</summary>
internal static class SwfRenderer
{
    private const int MaxNesting = 32;

    /// <param name="timeline">The timeline drawn.</param>
    /// <param name="frame">Its frame, from 0; sprites inside show their first.</param>
    /// <param name="characters">The movie's characters, by ID.</param>
    /// <param name="matrix">Where the timeline is placed.</param>
    /// <param name="color">How the timeline is coloured.</param>
    /// <param name="paths">Receives the paths, bottom first.</param>
    /// <param name="nesting">How many sprites deep the timeline is, so that a sprite holding itself ends.</param>
    public static void Draw(
        SwfTimeline timeline, int frame, IReadOnlyDictionary<ushort, SwfCharacter> characters, Matrix3x2 matrix, SwfColorTransform color, List<SwfPath> paths, int nesting = 0)
    {
        if (nesting > MaxNesting)
        {
            return;
        }
        // masks are left out rather than drawn, so masked layers show whole
        foreach (var placement in timeline.DisplayAt(frame).Values.Where(p => !p.IsMask))
        {
            var (placed, colored) = (placement.Matrix * matrix, placement.ColorTransform.Then(color));
            switch (characters.GetValueOrDefault(placement.Character))
            {
                case SwfShape shape:
                    paths.AddRange(shape.Paths.Select(p => Place(p, placed, colored)));
                    break;
                case SwfSprite sprite:
                    Draw(sprite.Timeline, 0, characters, placed, colored, paths, nesting + 1);
                    break;
                default:
                    break;
            }
        }
    }

    private static SwfPath Place(SwfPath path, Matrix3x2 matrix, SwfColorTransform color) => new(
        [.. path.Contours.Select(c => new SwfContour(
            Vector2.Transform(c.Start, matrix),
            [.. c.Segments.Select(s => new SwfSegment(s.Control is { } control ? Vector2.Transform(control, matrix) : null, Vector2.Transform(s.To, matrix)))]))],
        path.Paint switch
        {
            SolidPaint solid => new SolidPaint(color.Apply(solid.Color)),
            GradientPaint gradient => gradient with { Stops = [.. gradient.Stops.Select(s => s with { Color = color.Apply(s.Color) })], Transform = gradient.Transform * matrix },
            BitmapPaint bitmap => bitmap with { Transform = bitmap.Transform * matrix, Tint = bitmap.Tint.Then(color) },
        },
        path.StrokeWidth * MathF.Sqrt(MathF.Abs(matrix.GetDeterminant())),
        path.NonZero);
}
