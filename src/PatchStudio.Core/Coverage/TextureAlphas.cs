// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Patching;

namespace PatchStudio.Core.Coverage;

/// <summary>A texture's alpha channel, a byte for each pixel row by row: all a ray needs to know whether a cut-out shape is there.</summary>
/// <param name="Width">Its width in pixels.</param>
/// <param name="Height">Its height in pixels.</param>
/// <param name="Alpha">Its alpha, row by row.</param>
public sealed record AlphaMap(int Width, int Height, ReadOnlyMemory<byte> Alpha)
{
    /// <summary>The alpha of a decoded texture.</summary>
    public static AlphaMap Of(DdsImage image)
    {
        var bgra = image.Bgra.Span;
        var alpha = new byte[image.Width * image.Height];
        for (var i = 0; i < alpha.Length; i++)
        {
            alpha[i] = bgra[(i * 4) + 3];
        }
        return new AlphaMap(image.Width, image.Height, alpha);
    }
}

/// <summary>Textures' alpha, each texture decoded once however many armors use it.</summary>
/// <param name="session">The project, for the data folder.</param>
public sealed class TextureAlphas(ProjectSession session)
{
    // the largest side decoded: alpha finer than this changes which rays a cut-out stops by too little to matter
    private const int MaxSize = 1024;

    private readonly ConcurrentDictionary<string, Lazy<AlphaMap?>> _alphas = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>A texture's alpha; null when the data folder lacks it or it does not decode.</summary>
    /// <param name="path">Relative to <c>Textures</c>, as a texture set names it.</param>
    public AlphaMap? Of(string path) =>
        _alphas.GetOrAdd(path, p => new Lazy<AlphaMap?>(() => Untrusted.Try(() => ModelAssets.Texture(session, p, MaxSize), out _) is { } image ? AlphaMap.Of(image) : null)).Value;
}
