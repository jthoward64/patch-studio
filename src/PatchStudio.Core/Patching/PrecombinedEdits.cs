// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Patching;

/// <summary>Edits to how placed references look that may not show in game, as the references are built into their cells' precombined meshes.</summary>
/// <param name="References">The references.</param>
/// <param name="Cells">How many cells they are in.</param>
public sealed record PrecombinedEdits(IReadOnlyList<FormKey> References, int Cells) : Problem
{
    /// <returns>Null when the project makes no such Edits.</returns>
    internal static PrecombinedEdits? Of(ProjectSession session)
    {
        var references = session.PrecombinedOf([.. session.Replay.Edits.Where(e => ChangesLook(e.Edit.Change)).Select(e => e.Edit.Target).Distinct()]);
        return references.Count == 0 ? null : new([.. references.Select(r => r.Reference)], references.Select(r => r.Cell).Distinct().Count());
    }

    public bool Equals(PrecombinedEdits? other) => base.Equals(other) && Cells == other.Cells && References.SequenceEqual(other.References);

    public override int GetHashCode() => HashCode.Combine(Cells, References.Count);

    /// <summary>Whether a change shows on a placed reference.</summary>
    internal static bool ChangesLook(Change change) => change switch
    {
        SetField set => Places(set.Field),
        AddToField add => Places(add.Field),
        MultiplyField multiply => Places(multiply.Field),
        SetLink link => link.Link == RecordLink.BaseObject,
        SetRecordFlag flag => flag.Flag == RecordFlagKind.InitiallyDisabled,
        CarryField carried => carried.Field is "Base" or "Position" or "Rotation" or "Scale",
        _ => false,
    };

    private static bool Places(RecordField field) => field is RecordField.PositionX or RecordField.PositionY or RecordField.PositionZ
        or RecordField.RotationX or RecordField.RotationY or RecordField.RotationZ or RecordField.Scale;
}
