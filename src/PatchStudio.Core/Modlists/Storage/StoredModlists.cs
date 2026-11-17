// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Modlists.Storage;

/// <param name="Modlists">Those this version can read.</param>
/// <param name="ReadOnly">A newer version wrote the file, so saving over it is refused.</param>
public sealed record StoredModlists(IReadOnlyList<Modlist> Modlists, bool ReadOnly);
