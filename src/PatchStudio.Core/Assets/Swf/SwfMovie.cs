// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;

namespace PatchStudio.Core.Assets.Swf;

/// <summary>A SWF's shapes, sprites and bitmaps and its timeline's frames, enough to draw a still frame such as an icon.</summary>
public sealed class SwfMovie
{
    private readonly IReadOnlyDictionary<ushort, SwfCharacter> _characters;
    private readonly SwfTimeline _timeline;

    internal SwfMovie(IReadOnlyDictionary<ushort, SwfCharacter> characters, SwfTimeline timeline) => (_characters, _timeline) = (characters, timeline);

    /// <summary>The main timeline's frame labels.</summary>
    public IEnumerable<string> Labels => _timeline.Labels.Keys;

    /// <exception cref="InvalidDataException">The file is not a SWF or does not parse.</exception>
    /// <exception cref="NotSupportedException">The SWF is LZMA-compressed.</exception>
    public static SwfMovie Read(Stream swf)
    {
        ArgumentNullException.ThrowIfNull(swf);
        return SwfReader.Read(swf);
    }

    /// <summary>The paths the frame with this label draws, bottom first, in pixels; null when no frame has it.</summary>
    /// <param name="label">Compared without case.</param>
    /// <param name="tint">A colour transform over the whole frame.</param>
    public IReadOnlyList<SwfPath>? Frame(string label, SwfColorTransform? tint = null)
    {
        if (!_timeline.Labels.TryGetValue(label, out var frame))
        {
            return null;
        }
        var paths = new List<SwfPath>();
        SwfRenderer.Draw(_timeline, frame, _characters, Matrix3x2.Identity, tint ?? SwfColorTransform.Identity, paths);
        return paths;
    }
}
