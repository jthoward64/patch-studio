// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Core.Patchers;

/// <param name="Path">Where the patcher's assembly should be.</param>
public sealed record PatcherAssemblyMissing(string Path) : Problem;

/// <param name="Patcher">The patcher's folder name.</param>
public sealed record NoPatcherExported(string Patcher) : Problem;

/// <param name="Patcher">The patcher's folder name.</param>
public sealed record SeveralPatchersExported(string Patcher) : Problem;

/// <param name="Patcher">The patcher's folder name.</param>
/// <param name="Targets">The contract version it was built against.</param>
/// <param name="Host">The contract version this build provides.</param>
public sealed record ContractMismatch(string Patcher, int Targets, int Host) : Problem;
