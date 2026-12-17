// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.PgPatcher;

namespace PatchStudio.ViewModels.PgPatcher;

/// <summary>Finds PGPatcher: the one the user chose, else one a mod manager installed.</summary>
/// <param name="Chosen">The one the user chose; null for none.</param>
/// <param name="Keep">Keeps the one the user chooses.</param>
internal sealed record PgPatcherPrograms(Func<string?> Chosen, Action<string> Keep)
{
    public static PgPatcherPrograms Installed { get; } = new(() => null, _ => { });

    /// <param name="applications">The folders mod managers install programs in.</param>
    public PgPatcherProgram? Find(IEnumerable<string> applications) =>
        Chosen() is { } path && File.Exists(path) ? new(path) : PgPatcherProgram.Find(applications);
}
