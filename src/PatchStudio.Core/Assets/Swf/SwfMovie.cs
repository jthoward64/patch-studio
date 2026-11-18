// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;

namespace PatchStudio.Core.Assets.Swf;

/// <summary>A SWF's shapes, sprites and bitmaps and its timeline's frames, enough to draw a still frame such as an icon.</summary>
public sealed class SwfMovie
{
    private readonly IReadOnlyDictionary<ushort, SwfCharacter> _characters;
    private readonly SwfTimeline _timeline;
    private readonly IReadOnlyDictionary<string, ushort> _classes;

    internal SwfMovie(IReadOnlyDictionary<ushort, SwfCharacter> characters, SwfTimeline timeline, IReadOnlyDictionary<string, ushort> classes, long bytes) =>
        (_characters, _timeline, _classes, Bytes) = (characters, timeline, classes, bytes);

    /// <summary>The SWF's length uncompressed, as its header gives it: about what it holds in memory.</summary>
    public long Bytes { get; }

    /// <summary>The main timeline's frame labels.</summary>
    public IEnumerable<string> Labels => _timeline.Labels.Keys;

    /// <summary>The ActionScript classes the SWF exports for its characters.</summary>
    public IEnumerable<string> Classes => _classes.Keys;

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

    /// <summary>The paths the character exported as this class draws at the origin, bottom first, in pixels; null when no character is.</summary>
    /// <param name="className">Compared with case, as ActionScript compares class names.</param>
    /// <param name="childColors">
    /// Colour transforms for a sprite's direct children in depth order, each replacing that child's own as setting
    /// <c>transform.colorTransform</c> does; children past the list keep theirs.
    /// </param>
    public IReadOnlyList<SwfPath>? Symbol(string className, IReadOnlyList<SwfColorTransform>? childColors = null)
    {
        if (!_classes.TryGetValue(className, out var id) || !_characters.TryGetValue(id, out var character))
        {
            return null;
        }
        var paths = new List<SwfPath>();
        SwfRenderer.Draw(character, _characters, childColors ?? [], paths);
        return paths;
    }

    /// <summary>How many direct children the character exported as this class has on its first frame; null when no character is.</summary>
    public int? ChildCount(string className) =>
        !_classes.TryGetValue(className, out var id) || !_characters.TryGetValue(id, out var character) ? null
        : character is SwfSprite sprite ? sprite.Timeline.DisplayAt(0).Count
        : 0;
}
