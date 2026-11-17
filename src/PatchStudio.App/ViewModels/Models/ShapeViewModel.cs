// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using PatchStudio.Core.Assets;

namespace PatchStudio.ViewModels.Models;

/// <summary>One shape: its name, material, and its first two textures, the diffuse and normal maps.</summary>
internal sealed class ShapeViewModel(NifShape shape, Func<string, Task<DdsImage?>> texture)
{
    public string Name => shape.Name;

    public string? Material => shape.Material;

    public IReadOnlyList<TextureViewModel> Textures { get; } = [.. shape.Textures.Take(2).Where(t => t.Length > 0).Select(t => new TextureViewModel(t, texture))];
}
