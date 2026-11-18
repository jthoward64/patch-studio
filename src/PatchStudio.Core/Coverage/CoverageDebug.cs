// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Coverage;
using PatchStudio.Core.Patching;

namespace PatchStudio.Core.Coverage;

/// <summary>The coverage patchers measure for a record, to see what their checks met.</summary>
public static class CoverageDebug
{
    private static readonly IReadOnlySet<string> NoneDismissed = new HashSet<string>();

    /// <summary>Runs the patchers' Recipes on the record as suggestions see it, then gives every coverage result cast for it.</summary>
    /// <param name="session">The project.</param>
    /// <param name="record">The record, read through <see cref="ProjectSession.Contexts"/>.</param>
    /// <param name="sex">Whose meshes.</param>
    public static IReadOnlyList<CoverageResult> Results(ProjectSession session, IRecordContext record, MaleFemaleGender sex)
    {
        if (session.Modlist.Coverage is not SessionCoverage coverage)
        {
            return [];
        }
        var effective = TraitStates.Effective(session.Replay, [record], session.Modlist, session.Baseline).Single();
        foreach (var recipe in session.Patchers.Recipes)
        {
            _ = Untrusted.Try(() => recipe.Recipe.Suggest(effective, NoneDismissed).ToList(), out _);
        }
        return coverage.Results(record, sex);
    }
}
