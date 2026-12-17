// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists;

namespace PatchStudio.Core.Patching;

/// <summary>A modlist read again for an open project.</summary>
/// <param name="Data">Its data, the project's own export left out.</param>
/// <param name="Output">The installed copy of the project's plugin left out of it; null for none.</param>
/// <param name="Changes">How it differs from what the project is open on.</param>
internal sealed record ModlistReading(GameData Data, InstalledOutput? Output, ModlistChanges Changes);
