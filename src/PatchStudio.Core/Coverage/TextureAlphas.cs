// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Assets;
using PatchStudio.Core.Caching;
using PatchStudio.Core.Patching;

namespace PatchStudio.Core.Coverage;

/// <summary>Textures' alpha, each texture read once however many armors use it while it stays cached.</summary>
/// <param name="session">The project, for the data folder.</param>
public sealed class TextureAlphas(ProjectSession session)
{
    // the largest mip level read, where a texture has one this small
    private const int MaxSize = 2048;

    private const long Generation = 256L << 20;

    private readonly ByteGenerations<string, Lazy<AlphaMap?>> _alphas = new(Generation, StringComparer.OrdinalIgnoreCase);

    /// <summary>A texture's alpha; null when the data folder lacks it or it does not decode.</summary>
    /// <param name="path">Relative to <c>Textures</c>, as a texture set names it.</param>
    public AlphaMap? Of(string path)
    {
        if (_alphas.TryGet(path, out var cached))
        {
            return cached.Value;
        }
        var made = new Lazy<AlphaMap?>(() => Untrusted.Try(() => ModelAssets.TextureAlpha(session, path, MaxSize), out _));
        var kept = _alphas.GetOrAdd(path, made);
        if (ReferenceEquals(kept, made))
        {
            _alphas.Charge(made.Value?.Bytes ?? 0);
        }
        return kept.Value;
    }
}
