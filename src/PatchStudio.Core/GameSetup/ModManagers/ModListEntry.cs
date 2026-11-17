// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.GameSetup.ModManagers;

/// <summary>A mod in a <c>modlist.txt</c>.</summary>
internal sealed record ModListEntry(string Name, bool Enabled);
