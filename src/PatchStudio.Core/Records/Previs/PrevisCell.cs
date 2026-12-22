// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Noggog;

namespace PatchStudio.Core.Records.Previs;

/// <summary>A cell's versions across the active plugins, in load order.</summary>
/// <param name="Cell">The cell.</param>
/// <param name="World">Its worldspace; null for an interior.</param>
/// <param name="Grid">Its grid position; null for an interior or a worldspace's persistent cell.</param>
/// <param name="Versions">Each plugin's version, the winner last.</param>
internal sealed record PrevisCell(FormKey Cell, FormKey? World, P2Int? Grid, IReadOnlyList<PrevisCellVersion> Versions);
