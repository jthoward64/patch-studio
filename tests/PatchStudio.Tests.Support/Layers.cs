// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;

namespace PatchStudio.Tests.Support;

public static class Layers
{
    /// <summary>Adds a layer of the target and makes it active, so the changes after it go into it.</summary>
    /// <param name="session">The project.</param>
    /// <param name="target">The writer ID of the layer's target.</param>
    public static void IntoNewLayer(this ProjectSession session, string target) =>
        session.Edit(p => LayerOperations.Add(p, new RulesLayer(LayerOperations.NewId(p), target, target)));

    /// <summary>Takes the rule files in as the App does, a new generated layer per framework.</summary>
    /// <returns>The replay once every layer is in.</returns>
    public static ReplayResult Import(this ProjectSession session, IReadOnlyList<Core.Import.RuleFile> files)
    {
        foreach (var step in session.ImportSteps(files))
        {
            session.Generate(LayerOperations.NewId(session.Project), step);
        }
        return session.Replay;
    }
}
