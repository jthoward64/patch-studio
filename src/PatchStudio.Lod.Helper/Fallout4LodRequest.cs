// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json.Serialization;

namespace PatchStudio.Lod.Helper;

/// <summary>What the helper is asked to make for Fallout 4, with EasyLODF4.</summary>
/// <param name="Plugins">The plugins in load order.</param>
/// <param name="Files">The loose files of the data folder, by path in it.</param>
/// <param name="Archives">Where its archives are, lowest priority first.</param>
/// <param name="Output">The folder to write into, as if it were the data folder; what an earlier run made there is kept where nothing it was made from changed, and any other meshes and textures there are removed.</param>
/// <param name="Cache">The folder that remembers what it was made from, for this output only.</param>
/// <param name="Save">The save whose state and settlements to follow; null for none.</param>
/// <param name="Worlds">The editor IDs of the worlds to make it for; empty for all.</param>
/// <param name="Settings">What is made and how.</param>
internal sealed record Fallout4LodRequest(
    IReadOnlyList<GivenPlugin> Plugins, IReadOnlyDictionary<string, GivenFile> Files, IReadOnlyList<string> Archives, string Output, string Cache, string? Save, IReadOnlyList<string> Worlds,
    Fallout4LodSettings Settings);

/// <param name="Name">Its file name.</param>
/// <param name="Real">Where it is.</param>
internal sealed record GivenPlugin(string Name, string Real);

/// <param name="Real">Where it is.</param>
/// <param name="Written">When it was written; null for when the file there was.</param>
internal sealed record GivenFile(string Real, DateTime? Written = null);

/// <summary>EasyLODF4's settings, in its own units and with its defaults.</summary>
/// <param name="Terrain">Whether terrain is made.</param>
/// <param name="Objects">Whether objects are.</param>
/// <param name="Generated">Whether large objects without a model for far away get one.</param>
/// <param name="Detail">How detailed those are, from 0 to 3.</param>
/// <param name="TextureSize">The largest a texture is kept at in the sheet objects share; 0 for no sheet.</param>
/// <param name="Grass">Whether grass is made.</param>
/// <param name="GrassSpacing">Units between its cards.</param>
/// <param name="GrassFullness">How thickly a card is filled.</param>
/// <param name="GrassHeight">How much taller it is drawn.</param>
/// <param name="GrassCarpet">Whether the ground under thick grass gets a flat carpet.</param>
/// <param name="GrassDebris">Whether rubble placed as grass is made too.</param>
/// <param name="Settlements">Whether what the player built is made, which needs a save.</param>
internal sealed record Fallout4LodSettings(
    bool Terrain = true, bool Objects = true, bool Generated = true, int Detail = 1, int TextureSize = 512, bool Grass = true, float GrassSpacing = 256, float GrassFullness = 1, float GrassHeight = 1,
    bool GrassCarpet = true, bool GrassDebris = false, bool Settlements = true);

[JsonSerializable(typeof(Fallout4LodRequest))]
internal sealed partial class Fallout4LodRequestJson : JsonSerializerContext;
