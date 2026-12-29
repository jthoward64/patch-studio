// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json.Serialization;

namespace PatchStudio.Lod.Helper;

/// <summary>What the helper tells of a run.</summary>
/// <param name="Problem">Why nothing was made; null when it was.</param>
/// <param name="TerrainTiles">How many tiles of terrain there are.</param>
/// <param name="ObjectTiles">How many of objects.</param>
/// <param name="Written">How many files were written.</param>
/// <param name="Kept">How many files of an earlier run still stand.</param>
/// <param name="Removed">How many of its files went.</param>
/// <param name="Skipped">The worlds with terrain tiles left out, as no texture is installed for them.</param>
/// <param name="Missing">The textures of objects that are not installed, by path in the data folder; the parts using them are left out.</param>
/// <param name="Files">The files of the data folder it looked for, there or not, by path in it.</param>
/// <param name="Folders">The folders whose files it listed.</param>
internal sealed record LodReply(
    string? Problem, int TerrainTiles, int ObjectTiles, int Written, int Kept, int Removed, IReadOnlyList<SkippedTerrain> Skipped, IReadOnlyList<string> Missing, IReadOnlyList<string> Files, IReadOnlyList<string> Folders);

/// <param name="World">Its editor ID.</param>
/// <param name="Tiles">How many were left out.</param>
/// <param name="Of">Of how many.</param>
internal sealed record SkippedTerrain(string World, int Tiles, int Of);

[JsonSerializable(typeof(LodReply))]
internal sealed partial class LodReplyJson : JsonSerializerContext;
