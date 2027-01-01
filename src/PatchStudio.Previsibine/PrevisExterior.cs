// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Previsibine;

/// <summary>Where an exterior cell is.</summary>
/// <param name="WorldspaceId">The worldspace's form id within its plugin, without a master index.</param>
/// <param name="WorldspacePlugin">File name of the plugin the worldspace belongs to.</param>
/// <param name="X">Its grid column.</param>
/// <param name="Y">Its grid row.</param>
/// <param name="Land">Its terrain; null for none.</param>
/// <param name="DefaultLand">The worldspace's default land height, the floor of a cell without terrain.</param>
/// <param name="Threshold">The occlusion threshold the game asks the previs with while the player is in it; 0 if not known.</param>
public sealed record PrevisExterior(uint WorldspaceId, string WorldspacePlugin, int X, int Y, PrevisLand? Land, float DefaultLand, float Threshold);
