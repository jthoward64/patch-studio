// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.MeshShape;

/// <summary>A part of the body's skin, by the bones it is weighted to.</summary>
/// <remarks>Bodies that weight the buttocks or genitals to the pelvis have their pelvis's skin facing back, or down, stand in.</remarks>
public enum BodyPart
{
    /// <summary>The neck.</summary>
    Neck,

    /// <summary>The shoulders, over the collarbones.</summary>
    Shoulder,

    /// <summary>The upper chest, above and between the breasts, and the upper back.</summary>
    Chest,

    /// <summary>The breasts.</summary>
    Breast,

    /// <summary>The belly and lower back.</summary>
    Belly,

    /// <summary>The pelvis: the hips and lower belly.</summary>
    Pelvis,

    /// <summary>The genitals.</summary>
    Groin,

    /// <summary>The buttocks.</summary>
    Butt,

    /// <summary>The upper arms.</summary>
    UpperArm,

    /// <summary>The forearms and hands.</summary>
    Forearm,

    /// <summary>The thighs.</summary>
    Thigh,

    /// <summary>The calves.</summary>
    Calf,

    /// <summary>The feet.</summary>
    Foot,
}
