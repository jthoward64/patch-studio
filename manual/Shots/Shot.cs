// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Manual.Shots;

/// <summary>One image of the manual.</summary>
/// <param name="Name">Its file name, without the extension.</param>
/// <param name="Arrange">Brings the window to what the image shows.</param>
internal sealed record Shot(string Name, Func<Stage, Task> Arrange)
{
    public static IReadOnlyList<Shot> All { get; } =
    [
        new("project-window", stage => stage.Select(SampleModlist.Tunic)),
        new("model-3d", async stage =>
        {
            stage.ShowPanel("Mesh3D");
            await stage.Select(SampleModlist.Tunic).ConfigureAwait(true);
            await Stage.Until(() => stage.Project.Mesh3D is { Working: false, Parts.Count: > 0 }, "the mesh").ConfigureAwait(true);
        }),
    ];
}
