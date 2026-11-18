// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Discovery;
using PatchStudio.Core.Modlists.Storage;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.Tests.Projects;

internal static class ProjectSetup
{
    /// <summary>A new project over the modlist, as the app opens one, with every built patcher, layouts in a folder of its own, and male meshes previewed first.</summary>
    public static ProjectViewModel Open(Modlist modlist, string? layouts = null, SessionOptions? options = null) =>
        new(null, new Project(modlist.Id, []), readOnly: false, new ModlistLibrary(new StoredModlists([], [], ReadOnly: false), [modlist]), BuiltPatchers.All,
            options ?? SessionOptions.Default,
            new LayoutLibrary(layouts ?? Path.Combine(Path.GetTempPath(), "patchstudio-layouts-" + Guid.NewGuid().ToString("N"))),
            () => MaleFemaleGender.Male);

    /// <summary>Selects rows as the record grid does on a click, the first focused.</summary>
    public static void Select(ProjectViewModel project, params RecordRowViewModel[] rows)
    {
        project.Records!.SelectedRows = rows;
        project.Records.Selected = rows[0];
    }

    /// <returns>The names of the rows the list shows, in order.</returns>
    public static IReadOnlyList<string> Listed(ProjectViewModel project) => [.. project.Records!.Rows.Select(r => r.Name)];
}
