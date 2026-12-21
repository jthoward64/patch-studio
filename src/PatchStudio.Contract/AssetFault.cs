// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract;

/// <summary>What is wrong with a Fallout 4 material or texture.</summary>
public enum AssetProblem
{
    /// <summary>A material holding JSON text instead of the game's binary format.</summary>
    JsonMaterial,

    /// <summary>A material in a format version of a later game, such as Fallout 76.</summary>
    LaterMaterial,

    /// <summary>A shader material that blends its alpha without being a decal, which can leave its mesh invisible.</summary>
    BlendWithoutDecal,

    /// <summary>A material naming a texture the data folder lacks.</summary>
    MissingTexture,

    /// <summary>A texture of a size the game cannot load.</summary>
    TextureSize,

    /// <summary>A cubemap whose header lost its cube flags or lists fewer than six faces.</summary>
    DamagedCubemap,
}

/// <summary>A fault in a material or texture a mod gives, as the game sees the file.</summary>
/// <param name="Problem">What is wrong.</param>
/// <param name="File">The file, relative to the data folder.</param>
/// <param name="Mod">The mod giving it.</param>
/// <param name="Details">The missing textures by data path, the material's version, or the texture's size; empty for the rest.</param>
public sealed record AssetFault(AssetProblem Problem, string File, string Mod, IReadOnlyList<string> Details);
