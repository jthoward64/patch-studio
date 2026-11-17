// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.GameSetup.ModManagers.Vortex;

/// <summary>A file Vortex deployed into the data folder.</summary>
/// <param name="ModRoot">The mod's staging folder.</param>
/// <param name="LayerPath">Where the file is in that folder.</param>
/// <param name="DataPath">Where it was deployed, relative to the data folder.</param>
internal sealed record VortexManifestEntry(string ModRoot, string LayerPath, string DataPath);
