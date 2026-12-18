// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.ViewModels;

namespace PatchStudio.Tests;

internal static class NewProjects
{
    /// <summary>Answers the folder New Project asks for with a new one under the root, named as suggested, each time.</summary>
    public static void CreateUnder(MainWindowViewModel main, string root) =>
        main.PickNewProjectFolder.RegisterHandler(context => context.SetOutput(Path.Combine(root, "projects", Guid.NewGuid().ToString("N"), context.Input)));
}
