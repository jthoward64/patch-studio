// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;

namespace PatchStudio.Previsibine;

/// <summary>A placed reference, as the load order has it.</summary>
/// <param name="FormId">Its form id.</param>
/// <param name="Kind">Its base's kind.</param>
/// <param name="Model">The base's model, data-relative below <c>meshes\</c>.</param>
/// <param name="Swap">The reference's material swap, else its base's.</param>
/// <param name="Remap">The base model's colour remapping index.</param>
/// <param name="Leaf">A static's leaf amplitude and frequency, 1 and 1 when its record has none; null for a static collection.</param>
/// <param name="Position">Its position.</param>
/// <param name="Rotation">As the record stores it, in radians.</param>
/// <param name="Scale">Its scale.</param>
/// <param name="Bounds">Its base's bounds; null for none.</param>
/// <param name="RefFlags">Its record flags.</param>
/// <param name="BaseFlags">Its base's record flags.</param>
/// <param name="Facts">What else its record says.</param>
/// <param name="Linked">Keyword of each linked reference, 0 for none; those without one that lead to mere scenery are left out.</param>
/// <param name="Room">The room its XMBR names, 0 for none.</param>
public sealed record PrevisRef(
    uint FormId, PrevisBaseKind Kind, string Model, IReadOnlyList<PrevisSubstitution> Swap, float? Remap, Vector2? Leaf,
    Vector3 Position, Vector3 Rotation, float Scale, PrevisBounds? Bounds, uint RefFlags, uint BaseFlags, PrevisFacts Facts,
    IReadOnlyList<uint> Linked, uint Room)
{
    /// <summary>A static collection's parts, one list for all its references; none for another base, or when a part has no model.</summary>
    public IReadOnlyList<PrevisPart> Parts { get; init; } = [];

    /// <summary>Its own alpha test reference, from its XALP; null for none.</summary>
    public byte? AlphaCutoff { get; init; }
}
