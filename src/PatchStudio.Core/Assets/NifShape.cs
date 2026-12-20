// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Assets;

/// <param name="Name">The shape's name in the mesh.</param>
/// <param name="Textures">Its texture set, diffuse then normal map and the rest, relative to <c>Textures</c>; empty when it has none.</param>
/// <param name="Material">A Fallout 4 material file (<c>.bgsm</c> or <c>.bgem</c>) the shader names, which may hold its textures.</param>
/// <param name="Alpha">Its alpha property, if it has one.</param>
/// <param name="Skin">Drawn with the skin tint shader: the wearer's body, as outfits carry under their cloth.</param>
/// <param name="Drawn">Whether the game draws it: not when it has no shader, as physics proxies have, its lighting shader's alpha is 0, as other physics proxies and parts a variant leaves off have, or it is flagged hidden.</param>
/// <param name="Hair">Drawn with the hair tint shader: hair, as wigs and hooded hairstyles carry.</param>
public sealed record NifShape(string Name, IReadOnlyList<string> Textures, string? Material, ShapeAlpha? Alpha = null, bool Skin = false, bool Drawn = true, bool Hair = false)
{
    /// <summary>Drawn with the face tint shader, as FaceGen heads are: its texture set's seventh texture is blended over its colour by that texture's alpha.</summary>
    public bool FaceTint { get; init; }

    /// <summary>The colour its skin or hair tint shader multiplies its own by; null for none, or black, which the game fills at runtime.</summary>
    public System.Numerics.Vector3? Tint { get; init; }

    /// <summary>
    /// The shape as drawn once its textures are known, after the record's swaps and its material: with no texture and no
    /// material, as SMP collision bodies are left, it is not drawn; skin takes the race's own.
    /// </summary>
    public NifShape Textured() => Skin || Material is not null || Textures is [{ Length: > 0 }, ..] ? this : this with { Drawn = false };
}
