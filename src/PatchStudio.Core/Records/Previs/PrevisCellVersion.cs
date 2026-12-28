// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Records.Previs;

/// <summary>What one plugin's version of a cell says about its precombined meshes.</summary>
/// <param name="Plugin">The plugin.</param>
/// <param name="Partial">Whether it is a partial form, which overrides none of these.</param>
/// <param name="NoPreVis">Whether it turns previs off.</param>
/// <param name="Pcmb">Its precombine date (PCMB), packed as the game packs dates; 0 when none.</param>
/// <param name="Visi">Its previs date (VISI); 0 when none.</param>
/// <param name="HasXcri">Whether it has the combined references subrecord (XCRI), even an empty one.</param>
/// <param name="Meshes">The hashes of its precombined meshes.</param>
/// <param name="References">Its combined references, each with the hash of the mesh it is in.</param>
/// <param name="Land">The landscape it holds; null when none.</param>
/// <param name="Previs">The references its previs shows and hides, its XPRI.</param>
/// <param name="Centre">The cell its cluster's previs is named for, its RVIS; null when none.</param>
internal sealed record PrevisCellVersion(
    ModKey Plugin, bool Partial, bool NoPreVis, ushort Pcmb, ushort Visi, bool HasXcri, IReadOnlyList<uint> Meshes,
    IReadOnlyList<(FormKey Reference, uint Mesh)> References, PrevisLand? Land, IReadOnlyList<FormKey> Previs, FormKey? Centre);
