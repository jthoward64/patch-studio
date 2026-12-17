// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.BodySlide;
using PatchStudio.Core.Modlists.ModManagers.Amethyst;

namespace PatchStudio.ViewModels.BodySlide;

/// <summary>Finds BodySlide: the one the user chose, else one a mod manager installed.</summary>
/// <param name="Chosen">The one the user chose; null for none.</param>
/// <param name="Keep">Keeps the one the user chooses.</param>
internal sealed record BodySlidePrograms(Func<string?> Chosen, Action<string> Keep)
{
    public static BodySlidePrograms Installed { get; } = new(() => null, _ => { });

    public BodySlideProgram? Find() =>
        Chosen() is { } path && File.Exists(path) ? new(path) : AmethystSource.ConfigDirectories().Select(BodySlideProgram.Find).FirstOrDefault(p => p is not null);
}
