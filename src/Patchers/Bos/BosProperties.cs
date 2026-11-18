// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Bos;

/// <summary>A properties field as BOS applies it (ObjectProperties.cpp:7-178).</summary>
/// <param name="Changes">What it does to the reference, in the order BOS applies it.</param>
/// <param name="Valid">Whether it gives any position, rotation, scale or flags, which makes it count.</param>
/// <param name="Undecided">Whether a value is drawn from a range, per reference in game.</param>
/// <param name="Throws">Whether a value is no number, which throws out of BOS.</param>
internal sealed partial record BosProperties(IReadOnlyList<Change> Changes, bool Valid, bool Undecided, bool Throws)
{
    private const uint InitiallyDisabled = 0x800;

    public static BosProperties None { get; } = new([], false, false, false);

    /// <param name="field">The field as written; empty or <c>NONE</c> gives none.</param>
    public static BosProperties Parse(string? field)
    {
        if (field is null || field.Length == 0 || field.Equals("NONE", StringComparison.OrdinalIgnoreCase))
        {
            return None;
        }
        List<Change> transforms = [];
        List<Change> flags = [];
        bool valid = false, undecided = false, throws = false;
        uint set = 0, clear = 0;
        foreach (var segment in Segments().Split(field))
        {
            if (segment.Contains("pos", StringComparison.Ordinal) || segment.Contains("rot", StringComparison.Ordinal))
            {
                var rotation = !segment.Contains("pos", StringComparison.Ordinal);
                var relative = segment.Contains('R', StringComparison.Ordinal);
                // no three values leaves each at 0 (ObjectProperties.h:30-31)
                var match = Transform().Match(segment);
                string[] values = match.Success ? [match.Groups[1].Value, match.Groups[2].Value, match.Groups[3].Value] : ["0", "0", "0"];
                RecordField[] axes = rotation
                    ? [RecordField.RotationX, RecordField.RotationY, RecordField.RotationZ]
                    : [RecordField.PositionX, RecordField.PositionY, RecordField.PositionZ];
                for (var i = 0; i < 3; i++)
                {
                    if (Exact(values[i], ref throws, ref undecided) is { } v)
                    {
                        var value = rotation ? v * Math.PI / 180 : v;
                        transforms.Add(relative ? new AddToField(axes[i], value) : new SetField(axes[i], value));
                    }
                }
                valid = true;
            }
            else if (segment.Contains("scale", StringComparison.Ordinal))
            {
                var absolute = segment.Contains('A', StringComparison.Ordinal);
                if (Exact(Generic().Match(segment).Groups[1].Value, ref throws, ref undecided) is { } v)
                {
                    // the reference's scale is a whole percent, clamped to 0-1000
                    var clamped = Math.Clamp(v, 0, 1000);
                    transforms.Add(absolute ? new SetField(RecordField.Scale, Math.Truncate(clamped) / 100) : new MultiplyField(RecordField.Scale, clamped));
                }
                valid = true;
            }
            else if (segment.Contains("flags", StringComparison.Ordinal))
            {
                foreach (var hex in Generic().Match(segment).Groups[1].Value.Split(','))
                {
                    if (CNumbers.Stoul(hex, 16).Value is not { } bits)
                    {
                        throws = true;
                        continue;
                    }
                    if (segment.Contains('C', StringComparison.Ordinal))
                    {
                        clear |= (uint)bits;
                    }
                    else
                    {
                        set |= (uint)bits;
                    }
                }
                valid = true;
            }
        }
        // flags are cleared, then set; only starting disabled is a flag of the model
        if ((clear & InitiallyDisabled) != 0 && (set & InitiallyDisabled) == 0)
        {
            flags.Add(new SetRecordFlag(RecordFlagKind.InitiallyDisabled, false));
        }
        if ((set & InitiallyDisabled) != 0)
        {
            flags.Add(new SetRecordFlag(RecordFlagKind.InitiallyDisabled, true));
        }
        if (((set | clear) & ~InitiallyDisabled) != 0)
        {
            flags.Add(new FrameworkAction(BosConfig.Framework, "flags", field));
        }
        return new BosProperties([.. transforms, .. flags], valid, undecided, throws);
    }

    // a value that is one number; a range, drawn per reference, is undecided, and no number throws
    private static double? Exact(string text, ref bool throws, ref bool undecided)
    {
        var value = Value(text);
        throws |= value is null;
        undecided |= value?.Max is not null;
        return value is { Max: null } exact ? exact.Min : null;
    }

    // N, or MIN/MAX drawn per reference; null for no number
    private static (double Min, double? Max)? Value(string text)
    {
        var bounds = text.Split('/');
        if (CNumbers.Stof(bounds[0]).Value is not { } min)
        {
            return null;
        }
        if (bounds.Length < 2)
        {
            return (min, null);
        }
        return CNumbers.Stof(bounds[1]).Value is { } max ? (min, max) : null;
    }

    [GeneratedRegex(@",\s*(?![^()]*\))")]
    private static partial Regex Segments();

    [GeneratedRegex(@"\((.*?),(.*?),(.*?)\)")]
    private static partial Regex Transform();

    [GeneratedRegex(@"\((.*?)\)")]
    private static partial Regex Generic();
}
