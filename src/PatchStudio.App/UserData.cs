// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Discovery;
using PatchStudio.Core.Modlists.Storage;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio;

/// <summary>Where the app keeps the user's modlists and patcher settings, and how it finds modlists on this computer.</summary>
/// <param name="Modlists">The stored modlists' file.</param>
/// <param name="PatcherSettings">The file of patchers the user turned off.</param>
/// <param name="Discover">Finds the modlists installed on this computer.</param>
internal sealed record UserData(string Modlists, string PatcherSettings, Func<IReadOnlyList<Modlist>> Discover)
{
    public static UserData Default { get; } = new(ModlistStore.DefaultPath, Core.Patchers.PatcherSettings.DefaultPath, ModlistDiscovery.Find);

    /// <summary>The panel layouts, kept beside the stored modlists.</summary>
    public LayoutLibrary Layouts => new(Path.GetDirectoryName(Modlists)!);

    /// <summary>The stored modlists and those discovery finds.</summary>
    public ModlistLibrary Library() => new(ModlistStore.Load(Modlists), Discover());
}
