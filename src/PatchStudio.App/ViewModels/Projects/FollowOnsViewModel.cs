// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;

namespace PatchStudio.ViewModels.Projects;

/// <summary>The Trait groups one pass of a run's follow-ons reaches, asked which to apply.</summary>
internal sealed class FollowOnsViewModel(IReadOnlyList<FollowOnGroupViewModel> groups)
{
    public IReadOnlyList<FollowOnGroupViewModel> Groups { get; } = groups;

    /// <summary>The groups left unticked.</summary>
    public IEnumerable<string> Unticked => Groups.Where(g => !g.IsChecked).Select(g => g.Group);

    /// <summary>What the run suggests in that pass that does not clash, by group, but the groups already asked about.</summary>
    /// <param name="run">The run.</param>
    /// <param name="pass">The pass, from 1.</param>
    /// <param name="asked">Groups already asked about.</param>
    /// <param name="unticked">Groups that start unticked.</param>
    /// <returns>Null when there is nothing to ask about.</returns>
    public static FollowOnsViewModel? At(RecipeRun run, int pass, IReadOnlySet<string> asked, IReadOnlySet<string> unticked)
    {
        List<FollowOnGroupViewModel> groups =
        [
            .. run.Suggestions.Where(s => s.Pass == pass && s.Clash is null && !asked.Contains(s.Trait.Group))
                .GroupBy(s => s.Trait.Group, StringComparer.Ordinal)
                .Select(g => new FollowOnGroupViewModel(g.Key, g.First().Trait.GroupName, g.SelectMany(s => s.Records).Distinct().Count(), !unticked.Contains(g.Key)))
                .OrderBy(g => g.Label, StringComparer.CurrentCultureIgnoreCase),
        ];
        return groups.Count > 0 ? new FollowOnsViewModel(groups) : null;
    }
}
