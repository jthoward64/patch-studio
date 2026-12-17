// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Projects;

/// <summary>How many records of one type a Recipe run changed of those it was asked about.</summary>
internal sealed record RecipeRunCount(string Type, int Changed, int Asked);

/// <summary>What a Recipe run did, shown when it ends.</summary>
/// <param name="Recipe">The Recipe type's name.</param>
/// <param name="Counts">Each type's records changed and asked about.</param>
/// <param name="Made">How many new records it made.</param>
/// <param name="Clashes">Suggestions left out for clashing, a line each.</param>
/// <param name="Problems">Meshes whose shape could not be read, a line each.</param>
internal sealed record RecipeRunResult(string Recipe, IReadOnlyList<RecipeRunCount> Counts, int Made, IReadOnlyList<string> Clashes, IReadOnlyList<string> Problems)
{
    public int Changed => Counts.Sum(c => c.Changed);

    public int Asked => Counts.Sum(c => c.Asked);

    public string Summary => Formats.Format(Formats.RunResultChanged, Changed, Asked);

    /// <summary>Each type's line, when there are several types; none for one.</summary>
    public IReadOnlyList<string> Types => Counts.Count > 1 ? [.. Counts.Select(c => Formats.Format(Formats.RunResultByType, c.Type, c.Changed, c.Asked))] : [];

    public string? MadeText => Made > 0 ? Formats.Format(Formats.RunResultMade, Made) : null;

    /// <summary>Whether the run left every record as it was.</summary>
    public bool Unchanged => Changed == 0 && Made == 0;
}
