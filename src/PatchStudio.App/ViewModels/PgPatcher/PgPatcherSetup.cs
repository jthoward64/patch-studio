// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.PgPatcher;
using PatchStudio.Tools;

namespace PatchStudio.ViewModels.PgPatcher;

/// <summary>What PGPatcher runs with; for tests to give their own.</summary>
/// <param name="Applications">The folders mod managers install programs in.</param>
internal sealed record PgPatcherSetup(IReadOnlyList<string> Applications)
{
    /// <summary>Finds PGPatcher, and keeps the one the user chose.</summary>
    public PgPatcherPrograms Programs { get; init; } = PgPatcherPrograms.Installed;

    /// <summary>Where what its runs keep is.</summary>
    public string Cache { get; init; } = Path.Combine(Core.Caching.CacheFolder.Root, "pgpatcher");

    /// <summary>What runs Windows programs, keeping its files in the folder it is given.</summary>
    public Func<string, IWindowsHost> Host { get; init; } = folder => new WineFlatpak(folder);

    public PgPatcherProgram? Find() => Programs.Find(Applications);
}
