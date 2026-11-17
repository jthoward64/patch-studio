// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract;

/// <summary>Identity and compatibility of a patcher.</summary>
/// <param name="Id">Stable identifier; the patcher's XML namespace and its Traits' qualified names derive from it.</param>
/// <param name="Name">What the user sees.</param>
/// <param name="Version">The patcher's own version.</param>
/// <param name="ContractVersion">The <see cref="HostContract.Version"/> the patcher was built against.</param>
public sealed record PatcherManifest(string Id, string Name, Version Version, int ContractVersion);
