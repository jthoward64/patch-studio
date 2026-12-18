// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.PgPatcher;

namespace PatchStudio.ViewModels.PgPatcher;

/// <summary>What PGPatcher runs with; for tests to give their own.</summary>
internal sealed record PgPatcherSetup
{
    /// <summary>Its program.</summary>
    public PgPatcherProgram Program { get; init; } = PgPatcherProgram.Shipped;

    /// <summary>Where what its runs keep is.</summary>
    public string Cache { get; init; } = Path.Combine(Core.Caching.CacheFolder.Root, "pgpatcher");

    /// <summary>The version a run would have now; null when its program is not there.</summary>
    public string? Version() => File.Exists(Program.Path) ? Program.Version() : null;
}
