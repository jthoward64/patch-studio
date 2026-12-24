// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Discovery;
using PatchStudio.Core.Modlists.Storage;
using PatchStudio.Core.Settings;
using PatchStudio.Settings;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio;

/// <summary>Where the app keeps the user's modlists and settings, and how it finds modlists on this computer.</summary>
/// <param name="Modlists">The stored modlists' file.</param>
/// <param name="Settings">The file of settings that change what PatchStudio builds.</param>
/// <param name="Gui">The file of settings for the app's windows.</param>
/// <param name="Discover">Finds the modlists installed on this computer.</param>
internal sealed record UserData(string Modlists, string Settings, string Gui, Func<IReadOnlyList<Modlist>> Discover)
{
    public static UserData Default { get; } = new(ModlistStore.DefaultPath, CoreSettings.DefaultPath, GuiSettings.DefaultPath, ModlistDiscovery.Find);

    /// <summary>The record list's saved filters, kept beside the stored modlists.</summary>
    public string Filters => Path.Combine(Path.GetDirectoryName(Modlists)!, "filters.xml");

    /// <summary>What each type of Recipe run was last run with, kept beside the stored modlists.</summary>
    public string Runs => Path.Combine(Path.GetDirectoryName(Modlists)!, "runs.xml");

    /// <summary>Where the user let code be built from, kept beside the stored modlists.</summary>
    public string Sources => Path.Combine(Path.GetDirectoryName(Modlists)!, "sources.xml");

    /// <summary>The user's presets, kept beside the stored modlists.</summary>
    public string Presets => Path.Combine(Path.GetDirectoryName(Modlists)!, "presets.xml");

    /// <summary>Where the user left off in each project, kept beside the stored modlists.</summary>
    public LeftOffFiles LeftOff => new(Path.Combine(Path.GetDirectoryName(Modlists)!, "projects"));

    /// <summary>The panel layouts, kept beside the stored modlists.</summary>
    public LayoutLibrary Layouts => new(Path.GetDirectoryName(Modlists)!);

    /// <summary>The stored modlists and those discovery finds.</summary>
    public ModlistLibrary Library() => new(ModlistStore.Load(Modlists).Unwrap(), Discover());
}
