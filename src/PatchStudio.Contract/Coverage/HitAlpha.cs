// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Coverage;

/// <summary>How a hit surface handles transparency, for a check to decide whether it hides what is behind.</summary>
/// <param name="Blended">See-through by blending, as sheer cloth is.</param>
/// <param name="Tested">Cut out where the texture's alpha is at or below <paramref name="Threshold"/>, as lace and mesh are.</param>
/// <param name="Threshold">0 to 255.</param>
/// <param name="TextureAlpha">The diffuse texture's alpha where the ray hit, 0 to 255; null when the texture is not known.</param>
public sealed record HitAlpha(bool Blended, bool Tested, byte Threshold, byte? TextureAlpha)
{
    /// <summary>Whether the surface is drawn solid at the hit: neither blended nor cut out there.</summary>
    public bool Opaque => !Blended && !(Tested && TextureAlpha is { } alpha && alpha <= Threshold);
}
