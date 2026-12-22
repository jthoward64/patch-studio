// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Bos;

/// <summary>What a version of BOS reads in a properties field.</summary>
/// <param name="Absolute">Whether an <c>A</c> in a scale sets it; otherwise every scale multiplies.</param>
/// <param name="ClearFlags">The text in a flags segment that clears its flags instead of setting them; null when flags are not read.</param>
internal sealed record BosPropertyRules(bool Absolute, string? ClearFlags);

/// <summary>A properties field as BOS applies it (ObjectProperties.cpp:7-178).</summary>
internal sealed partial class BosProperties
{
    private const uint InitiallyDisabled = 0x800;
    private const float TwoPi = 2 * MathF.PI;

    private Point? _position;
    private Point? _rotation;
    private Scaling? _scale;
    private List<Change> _flags = [];

    private BosProperties()
    {
    }

    public static BosProperties None { get; } = new();

    /// <summary>Whether it gives any position, rotation, scale or flags, which makes it count.</summary>
    public bool Valid { get; private set; }

    /// <summary>Whether a value is no number, which throws out of BOS.</summary>
    public bool Throws { get; private set; }

    /// <summary>Whether a value is drawn from a range.</summary>
    public bool Ranged => _position is { Exact: false } || _rotation is { Exact: false } || _scale is { Value.Exact: false };

    /// <summary>What it does to the reference, in the order BOS applies it.</summary>
    /// <param name="dice">Draws values from ranges, in BOS's order.</param>
    /// <returns>Null when it has a range and nothing to draw with.</returns>
    public IReadOnlyList<Change>? Changes(BosDice? dice)
    {
        if (Ranged && dice is null)
        {
            return null;
        }
        List<Change> changes = [];
        if (_position is { } position)
        {
            position.Add(changes, [RecordField.PositionX, RecordField.PositionY, RecordField.PositionZ], rotation: false, dice);
        }
        if (_rotation is { } rotation)
        {
            rotation.Add(changes, [RecordField.RotationX, RecordField.RotationY, RecordField.RotationZ], rotation: true, dice);
        }
        if (_scale is { } scale)
        {
            // the reference's scale is a whole percent, clamped to 0-1000
            var value = Math.Clamp(scale.Value.Exact ? scale.Value.Min : dice!.Real((float)scale.Value.Min, (float)scale.Value.Max), 0, 1000);
            changes.Add(scale.Absolute ? new SetField(RecordField.Scale, Math.Truncate(value) / 100) : new MultiplyField(RecordField.Scale, value));
        }
        return [.. changes, .. _flags];
    }

    /// <param name="field">The field as written; empty or <c>NONE</c> gives none.</param>
    /// <param name="rules">What the version reads.</param>
    public static BosProperties Parse(string? field, BosPropertyRules rules)
    {
        if (field is null || field.Length == 0 || field.Equals("NONE", StringComparison.OrdinalIgnoreCase))
        {
            return None;
        }
        var properties = new BosProperties();
        uint set = 0, clear = 0;
        // a kind given again replaces the one before, but flags add up
        foreach (var segment in Segments().Split(field))
        {
            if (segment.Contains("pos", StringComparison.Ordinal))
            {
                properties._position = properties.PointOf(segment);
            }
            else if (segment.Contains("rot", StringComparison.Ordinal))
            {
                properties._rotation = properties.PointOf(segment);
            }
            else if (segment.Contains("scale", StringComparison.Ordinal))
            {
                var match = Generic().Match(segment);
                properties._scale = new Scaling(rules.Absolute && segment.Contains('A', StringComparison.Ordinal), match.Success ? properties.RangeOf(match.Groups[1].Value) : new Range(0, 0));
            }
            else if (rules.ClearFlags is { } clears && segment.Contains("flags", StringComparison.Ordinal))
            {
                var cleared = segment.Contains(clears, StringComparison.Ordinal);
                foreach (var hex in Generic().Match(segment).Groups[1].Value.Split(','))
                {
                    if (CNumbers.Stoul(hex, 16).Value is not { } bits)
                    {
                        properties.Throws = true;
                        continue;
                    }
                    if (cleared)
                    {
                        clear |= (uint)bits;
                    }
                    else
                    {
                        set |= (uint)bits;
                    }
                }
            }
        }
        properties._flags = Flags(field, set, clear);
        properties.Valid = properties._position is not null || properties._rotation is not null || properties._scale is not null || (set | clear) != 0;
        return properties;
    }

    // flags are cleared, then set; only starting disabled is a flag of the model
    private static List<Change> Flags(string field, uint set, uint clear)
    {
        List<Change> flags = [];
        if (((set | clear) & InitiallyDisabled) != 0)
        {
            flags.Add(new SetRecordFlag(RecordFlagKind.InitiallyDisabled, (set & InitiallyDisabled) != 0));
        }
        if (((set | clear) & ~InitiallyDisabled) != 0)
        {
            flags.Add(new FrameworkAction(BosFramework.Id, "flags", field));
        }
        return flags;
    }

    // no three values leaves each at 0 (ObjectProperties.h:30-31)
    private Point PointOf(string segment)
    {
        var match = Transform().Match(segment);
        return new Point(segment.Contains('R', StringComparison.Ordinal),
            match.Success ? [RangeOf(match.Groups[1].Value), RangeOf(match.Groups[2].Value), RangeOf(match.Groups[3].Value)] : [new(0, 0), new(0, 0), new(0, 0)]);
    }

    // N, or MIN/MAX
    private Range RangeOf(string text)
    {
        var bounds = text.Split('/');
        var min = CNumbers.Stof(bounds[0]).Value;
        var max = bounds.Length > 1 ? CNumbers.Stof(bounds[1]).Value : min;
        Throws |= min is null || max is null;
        return new Range(min ?? 0, max ?? 0);
    }

    [GeneratedRegex(@",\s*(?![^()]*\))")]
    private static partial Regex Segments();

    [GeneratedRegex(@"\((.*?),(.*?),(.*?)\)")]
    private static partial Regex Transform();

    [GeneratedRegex(@"\((.*?)\)")]
    private static partial Regex Generic();

    private readonly record struct Range(double Min, double Max)
    {
        public bool Exact => Min.Equals(Max);
    }

    private sealed record Scaling(bool Absolute, Range Value);

    private sealed record Point(bool Relative, IReadOnlyList<Range> Axes)
    {
        public bool Exact => Axes.All(a => a.Exact);

        // degrees to radians; a drawn rotation is kept within a turn either way
        public void Add(List<Change> changes, RecordField[] fields, bool rotation, BosDice? dice)
        {
            for (var i = 0; i < fields.Length; i++)
            {
                var value = Axes[i].Exact ? rotation ? Axes[i].Min * Math.PI / 180 : Axes[i].Min : Drawn(Axes[i], rotation, dice!);
                changes.Add(Relative ? new AddToField(fields[i], value) : new SetField(fields[i], value));
            }
        }

        private static double Drawn(Range range, bool rotation, BosDice dice)
        {
            const float Degree = MathF.PI / 180;
            var (min, max) = ((float)range.Min, (float)range.Max);
            return rotation ? Math.Clamp(dice.Real(min * Degree, max * Degree), -TwoPi, TwoPi) : dice.Real(min, max);
        }
    }
}
