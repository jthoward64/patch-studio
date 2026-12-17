// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.MeshShape;

/// <summary>How a hit surface handles transparency, for a check to decide whether it hides what is behind.</summary>
/// <param name="Blended">See-through by blending, as sheer cloth is.</param>
/// <param name="Tested">Cut out where the texture's alpha is at or below <paramref name="Threshold"/>, as lace and mesh are.</param>
/// <param name="Threshold">0 to 255.</param>
/// <param name="TextureAlpha">The diffuse texture's alpha where the ray hit, 0 to 255; null when the texture is not known.</param>
public readonly record struct HitAlpha(bool Blended, bool Tested, byte Threshold, byte? TextureAlpha)
{
    /// <summary>How much shows through the surface at the hit, from 0 to 1: all where it is cut out, the texture's lack of alpha where it is blended, and half where a blend's texture is unknown.</summary>
    public double Transparency =>
        Tested && TextureAlpha is { } cut && cut <= Threshold ? 1
        : Blended ? TextureAlpha is { } alpha ? 1 - (alpha / 255d) : 0.5
        : 0;

    /// <summary>Whether the texture cuts the surface away at the hit, so it is not drawn there.</summary>
    public bool Cut => Tested && TextureAlpha is { } alpha && alpha <= Threshold;

    /// <summary>Whether the surface is drawn solid at the hit: almost nothing shows through it.</summary>
    public bool Opaque => Transparency < 0.15;
}
