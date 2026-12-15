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
}
