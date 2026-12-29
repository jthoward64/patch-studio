// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json.Serialization;

namespace PatchStudio.Lod.Skyrim;

/// <summary>What the helper is asked to make for Skyrim, with lodlite.</summary>
/// <param name="Plugins">The plugins in load order, by name.</param>
/// <param name="Files">The loose files of the data folder, plugins among them; of several at one path the first is the one the game takes, and the others are those it wins over.</param>
/// <param name="Archives">Its archives, lowest priority first.</param>
/// <param name="Mods">The names of the mods, highest priority first.</param>
/// <param name="GroundDiffuse">The texture the INI files name for ground without one of its own; empty for the game's.</param>
/// <param name="GroundNormal">Its normal map.</param>
/// <param name="Output">The folder to write into, as if it were the data folder; what an earlier run made there is kept where nothing it was made from changed, and what is remembered of it is there too, in <c>lodlite</c>.</param>
/// <param name="Trees">The folder drawn trees are kept in.</param>
/// <param name="Worlds">The editor IDs of the worlds to make it for; empty for all.</param>
/// <param name="Settings">What is made and how.</param>
internal sealed record SkyrimLodRequest(
    IReadOnlyList<ModFile> Plugins, IReadOnlyList<ModFile> Files, IReadOnlyList<ModFile> Archives, IReadOnlyList<string> Mods, string GroundDiffuse, string GroundNormal, string Output, string Trees,
    IReadOnlyList<string> Worlds, SkyrimLodSettings Settings);

/// <summary>A file and the mod it is from.</summary>
/// <param name="Path">By which the data folder has it.</param>
/// <param name="Real">Where it is.</param>
/// <param name="Mod">The mod's place in the list of mods, or <see cref="Own"/> or <see cref="Game"/>.</param>
/// <param name="Written">When it was written; null for when the file there was.</param>
internal sealed record ModFile(string Path, string Real, int Mod = ModFile.Game, DateTime? Written = null)
{
    /// <summary>Of no mod: over them all, or the game's own, below them.</summary>
    public const int Own = -1, Game = -2;
}

/// <summary>lodlite's settings, in its own units and with its defaults.</summary>
/// <param name="Terrain">Whether terrain is made.</param>
/// <param name="VertexColors">Whether the land's own colours are in its textures.</param>
/// <param name="Trees">Whether trees are made.</param>
/// <param name="TreeSize">Pixels along a tree's largest side.</param>
/// <param name="Generated">Whether objects without a model for far away get one.</param>
/// <param name="Atlas">Whether objects share sheets of textures.</param>
/// <param name="Stitched">Whether textures for far away are put together from the full ones.</param>
/// <param name="Map">Whether objects are made for the level only 3D maps show.</param>
/// <param name="Seasons">Whether each season gets its own, when Seasons of Skyrim is installed.</param>
/// <param name="LargeReferences">Whether lodlite's game plugin shows large references, not the game.</param>
internal sealed record SkyrimLodSettings(
    bool Terrain = true, bool VertexColors = true, bool Trees = true, int TreeSize = 384, bool Generated = true, bool Atlas = true, bool Stitched = true, bool Map = false, bool Seasons = true,
    bool LargeReferences = true);

[JsonSerializable(typeof(SkyrimLodRequest))]
internal sealed partial class SkyrimLodRequestJson : JsonSerializerContext;
