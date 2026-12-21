// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Projects;

/// <summary>The open project, read as it stands.</summary>
public interface IProjectView
{
    /// <summary>Every layer, enabled or not, in the order the game applies them, lowest first.</summary>
    IReadOnlyList<ProjectLayer> Layers { get; }

    /// <summary>What is wrong with the project as it stands, such as Edits its layers' formats cannot express or plugins loading after its own.</summary>
    IReadOnlyList<ProjectProblem> Problems { get; }

    /// <summary>Whether a generated layer is stale, and why.</summary>
    /// <param name="layer">The layer's ID.</param>
    /// <returns>Not stale for a layer made by hand or not in the project.</returns>
    Staleness StalenessOf(string layer);

    /// <summary>The armors, as the project leaves them, that the naked body of a wearer of each sex shows through; slow, as it measures every armor's
    /// meshes.</summary>
    /// <returns>Null when mesh shape is not measured.</returns>
    IReadOnlyList<PoorFitArmor>? PoorFit();
}
