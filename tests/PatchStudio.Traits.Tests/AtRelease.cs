// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.ComponentModel;
using Avalonia.Threading;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.Tests.Traits;

/// <summary>Acts in the Traits panel the moment a change lets the project go, before the panel shows what the change left.</summary>
internal static class AtRelease
{
    /// <param name="project">The project.</param>
    /// <param name="first">What starts the change.</param>
    /// <param name="second">What is done once the project is let go.</param>
    public static async Task Run(ProjectViewModel project, Action first, Action second)
    {
        var busy = project.Busy!;
        var done = false;
        void Released(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(busy.Working) && !busy.Working && !done)
            {
                done = true;
                second();
            }
        }
        busy.PropertyChanged += Released;
        first();
        await Ui.Until(() => done, "the project to be let go after the first change").ConfigureAwait(true);
        busy.PropertyChanged -= Released;
        Dispatcher.UIThread.RunJobs();
        await Ui.Until(() => !busy.Working && !project.Traits!.Working, "the second change to show").ConfigureAwait(true);
    }
}
