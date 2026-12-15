// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Export;

/// <summary>Where the project's own forms stand in its plugins, and what to tell of the places a written export gives new ones.</summary>
/// <param name="Registry">The places given so far.</param>
/// <param name="LowerRange">Whether created forms may take IDs from 0x001; null for Mutagen's rule for the game and header.</param>
/// <param name="Released">Told the places a written export gave forms that had none.</param>
public sealed record PluginIds(Func<IdRegistry> Registry, Func<bool?> LowerRange, Action<IdRegistry> Released);
