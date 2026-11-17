// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Modlists.Discovery;

/// <param name="Modlist">The modlist, with the user's changes when it was stored.</param>
/// <param name="Discovered">Found on this machine, so it comes back if deleted.</param>
public sealed record ModlistEntry(Modlist Modlist, bool Discovered);
