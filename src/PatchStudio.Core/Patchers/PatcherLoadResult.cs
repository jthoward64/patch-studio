// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Patchers;

public sealed record PatcherLoadResult(IReadOnlyList<LoadedPatcher> Loaded, IReadOnlyList<PatcherLoadFailure> Failed);
