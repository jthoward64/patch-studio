// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Modlists;

/// <param name="Source">The modlist's data, without its excluded mods.</param>
/// <param name="MissingExclusions">Excluded mods that are no longer in the modlist.</param>
public sealed record OpenedModlist(DataSource Source, IReadOnlyList<string> MissingExclusions);
