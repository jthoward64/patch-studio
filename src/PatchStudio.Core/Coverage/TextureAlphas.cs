// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Patching;

namespace PatchStudio.Core.Coverage;

/// <summary>Textures' alpha, each texture read once however many armors use it.</summary>
/// <param name="session">The project, for the data folder.</param>
public sealed class TextureAlphas(ProjectSession session)
{
    // the largest mip level read, where a texture has one this small: finer alpha changes which rays a cut-out stops too little to matter
    private const int MaxSize = 1024;

    private readonly ConcurrentDictionary<string, Lazy<AlphaMap?>> _alphas = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>A texture's alpha; null when the data folder lacks it or it does not decode.</summary>
    /// <param name="path">Relative to <c>Textures</c>, as a texture set names it.</param>
    public AlphaMap? Of(string path) =>
        _alphas.GetOrAdd(path, p => new Lazy<AlphaMap?>(() => Untrusted.Try(() => ModelAssets.TextureAlpha(session, p, MaxSize), out _))).Value;
}
