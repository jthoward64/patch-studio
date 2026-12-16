// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract;

/// <summary>An installed file as the session first read it, for keying what is worked out from it: equal for every view of the same modlist while the
/// file stays as it is.</summary>
/// <param name="Modlist">The modlist's data, which what is kept for it lives as long as.</param>
/// <param name="Stamp">Where the file is read from, its size and its time.</param>
public sealed record InstalledFile(object Modlist, string Stamp);
