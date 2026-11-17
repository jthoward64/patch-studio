// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Assets;

/// <param name="Name">The shape's name in the mesh.</param>
/// <param name="Textures">Its texture set, diffuse then normal map and the rest, relative to <c>Textures</c>; empty when it has none.</param>
/// <param name="Material">A Fallout 4 material file the shader names instead of a texture set.</param>
/// <param name="Alpha">Its alpha property, if it has one.</param>
public sealed record NifShape(string Name, IReadOnlyList<string> Textures, string? Material, ShapeAlpha? Alpha = null);
