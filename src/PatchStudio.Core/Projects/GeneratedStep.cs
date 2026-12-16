// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Projects;

/// <summary>What a run or an import gives, to go into a new generated layer.</summary>
/// <param name="Name">The new layer's name.</param>
/// <param name="Target">The new layer's target.</param>
/// <param name="Run">What made it.</param>
/// <param name="Actions">Its content, as actions.</param>
public sealed record GeneratedStep(string Name, string Target, LayerRun Run, IReadOnlyList<ProjectAction> Actions)
{
    /// <summary>The records the layer stores, whose fields its carried Edits copy.</summary>
    public IReadOnlyList<Mutagen.Bethesda.Plugins.Records.IMajorRecordGetter> Carried { get; init; } = [];

    /// <summary>The files besides records the run wrote, by their path in the data folder.</summary>
    public IReadOnlyDictionary<string, byte[]> Files { get; init; } = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
}
