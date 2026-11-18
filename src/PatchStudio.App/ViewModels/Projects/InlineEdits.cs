// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Traits;

namespace PatchStudio.ViewModels.Projects;

/// <summary>Edits made by hand whose value is one plain thing, changed in place in the Edits view through the record panel's own changes.</summary>
internal static class InlineEdits
{
    /// <summary>Whether the change's value is typed in place: a name, a name tag or a number.</summary>
    public static bool Typed(Change change) => change is SetName or AddNameTag or SetField;

    /// <summary>Whether the change is flipped in place: a flag.</summary>
    public static bool Flipped(Change change) => change is SetRecordFlag;

    /// <summary>The change giving a typed change the text; empty text takes it back.</summary>
    /// <exception cref="FormatException">A number that cannot be read.</exception>
    public static ManualChange Typing(Change change, string text)
    {
        var given = text.Trim();
        return change switch
        {
            SetName => (r, p, _, w) => ManualEdits.SetName(r, p, given.Length == 0 ? null : given, w),
            AddNameTag tag => (r, p, _, w) => ManualEdits.SetTag(r, p, tag.Position, given.Length == 0 ? null : given, w),
            SetField set => Number(set.Field, given) is var value ? (r, p, _, w) => ManualEdits.SetField(r, p, set.Field, value, w) : throw new System.Diagnostics.UnreachableException(),
            _ => throw new ArgumentException("Only names, name tags and numbers are typed in place", nameof(change)),
        };
    }

    /// <summary>The change setting a flag the other way.</summary>
    public static ManualChange Flipping(SetRecordFlag flag) => (r, p, m, w) => ManualEdits.SetRecordFlag(r, p, flag.Flag, !flag.On, m, w);

    // rotations are read in degrees and kept in radians
    private static double? Number(RecordField field, string text)
    {
        if (text.Length == 0)
        {
            return null;
        }
        if (!double.TryParse(text.TrimEnd('°'), NumberStyles.Float, CultureInfo.CurrentCulture, out var value))
        {
            throw new FormatException(Formats.Format(Formats.EditInvalidNumber, RecordLabels.Field(field)));
        }
        return field is RecordField.RotationX or RecordField.RotationY or RecordField.RotationZ ? value * Math.PI / 180 : value;
    }
}
