// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Previsibine;

/// <summary>What a run made.</summary>
/// <param name="Files">The files to install.</param>
/// <param name="Cells">What each built cell's record gets.</param>
/// <param name="Unnamed">Cells the plugin's <c>.cdx</c> cannot name: of neither Fallout4.esm nor the plugin.</param>
public sealed record PrevisOutput(IReadOnlyList<PrevisFile> Files, IReadOnlyList<PrevisCellRecords> Cells, IReadOnlyList<uint> Unnamed);
