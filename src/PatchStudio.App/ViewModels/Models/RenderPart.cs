// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Assets;

namespace PatchStudio.ViewModels.Models;

/// <summary>A shape to draw, with its decoded textures.</summary>
/// <param name="Part">Its triangles.</param>
/// <param name="Diffuse">Its colour texture, if found.</param>
/// <param name="Normal">Its normal map, if found.</param>
internal sealed record RenderPart(MeshPart Part, DdsImage? Diffuse, DdsImage? Normal);
