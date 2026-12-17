// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.DynDolod;

/// <summary>Finds a program: the one the user chose, else one a mod manager installed.</summary>
/// <param name="Chosen">The one the user chose; null for none.</param>
/// <param name="Keep">Keeps the one the user chooses.</param>
internal sealed record LodPrograms(Func<string?> Chosen, Action<string> Keep)
{
    public static LodPrograms Installed { get; } = new(() => null, _ => { });

    /// <param name="applications">The folders mod managers install programs in.</param>
    /// <param name="folder">The one it gets in them.</param>
    /// <param name="file">Its file.</param>
    public string? Find(IEnumerable<string> applications, string folder, string file) =>
        Chosen() is { } path && File.Exists(path) ? path : applications.Select(a => Path.Combine(a, folder, file)).FirstOrDefault(File.Exists);
}
