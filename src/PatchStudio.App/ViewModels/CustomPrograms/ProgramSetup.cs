// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Caching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Settings;
using PatchStudio.Tools;

namespace PatchStudio.ViewModels.CustomPrograms;

/// <summary>What the user's programs are and run with; for tests to give their own.</summary>
/// <param name="Programs">The programs.</param>
/// <param name="Keep">Keeps them.</param>
internal sealed record ProgramSetup(Func<IReadOnlyList<CustomProgram>> Programs, Action<IReadOnlyList<CustomProgram>> Keep)
{
    /// <summary>Where what their runs keep is.</summary>
    public string Cache { get; init; } = Path.Combine(CacheFolder.Root, "programs");

    /// <summary>What runs Windows programs, keeping its files in the folder it is given.</summary>
    public Func<string, IWindowsHost> Host { get; init; } = folder => new WineFlatpak(folder);

    /// <summary>The program that made a run: as it is set up now, or as the run had it once it is no longer among them; null for a run of anything else.</summary>
    public CustomProgram? Of(LayerRun? run) => CustomTool.Of(run) is { } then ? Programs().FirstOrDefault(p => p.Name == then.Name) ?? then : null;
}
