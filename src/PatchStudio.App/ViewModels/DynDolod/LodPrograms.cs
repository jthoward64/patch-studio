// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.DynDolod;

namespace PatchStudio.ViewModels.DynDolod;

/// <summary>Finds DynDOLOD: the one the user chose, else one a mod manager installed.</summary>
/// <param name="Chosen">The one the user chose; null for none.</param>
/// <param name="Keep">Keeps the one the user chooses.</param>
internal sealed record LodPrograms(Func<string?> Chosen, Action<string> Keep)
{
    public static LodPrograms Installed { get; } = new(() => null, _ => { });

    /// <param name="applications">The folders mod managers install programs in.</param>
    public LodProgram? Find(IEnumerable<string> applications) =>
        Chosen() is { } path && File.Exists(path) ? new(path) : LodProgram.Find(applications);
}
