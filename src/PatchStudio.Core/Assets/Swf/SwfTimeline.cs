// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;

namespace PatchStudio.Core.Assets.Swf;

/// <summary>A movie's or sprite's frames, as the display list changes each makes.</summary>
/// <param name="Frames">Each frame's display list changes.</param>
/// <param name="Labels">Each label's frame, from 0; labels compare without case, as ActionScript 2 compares them.</param>
internal sealed record SwfTimeline(IReadOnlyList<IReadOnlyList<SwfDisplayOp>> Frames, IReadOnlyDictionary<string, int> Labels)
{
    /// <summary>The display list once the frames up to <paramref name="frame"/> have played, by depth.</summary>
    public SortedDictionary<int, SwfPlacement> DisplayAt(int frame)
    {
        var list = new SortedDictionary<int, SwfPlacement>();
        foreach (var op in Frames.Take(frame + 1).SelectMany(f => f))
        {
            switch (op)
            {
                case SwfRemove remove:
                    list.Remove(remove.Depth);
                    break;
                case SwfPlace { Move: true } place when list.TryGetValue(place.Depth, out var placed):
                    list[place.Depth] = placed with
                    {
                        Character = place.Character ?? placed.Character,
                        Matrix = place.Matrix ?? placed.Matrix,
                        ColorTransform = place.ColorTransform ?? placed.ColorTransform,
                        IsMask = place.ClipDepth is not null || placed.IsMask,
                    };
                    break;
                case SwfPlace { Character: { } character } place:
                    list[place.Depth] = new SwfPlacement(
                        character, place.Matrix ?? Matrix3x2.Identity, place.ColorTransform ?? SwfColorTransform.Identity, place.ClipDepth is not null);
                    break;
                default:
                    break;
            }
        }
        return list;
    }
}
