// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;

namespace PatchStudio.Core.Import;

/// <summary>Sorts imported rules' changes into the groups taken in or left out together.</summary>
public static class ImportGroups
{
    /// <summary>The group of one change.</summary>
    /// <param name="change">A change of an imported rule.</param>
    /// <param name="patchers">Finds the group of a Trait.</param>
    public static ImportGroup Of(Change change, PatcherSessions patchers) => change switch
    {
        HasTrait has => Traits(has.Trait, patchers),
        NotTrait not => Traits(not.Trait, patchers),
        AddKeyword or RemoveKeyword => new(ImportGroupKind.Keywords),
        _ => new(ImportGroupKind.Other),
    };

    /// <summary>Every group the files' rules make changes in, Trait groups first by name, with how many rules do.</summary>
    /// <param name="files">Files as <see cref="ProjectSession.Promote"/> leaves them.</param>
    /// <param name="patchers">Finds the group of a Trait.</param>
    public static IReadOnlyList<(ImportGroup Group, int Rules)> In(IEnumerable<RuleFile> files, PatcherSessions patchers) =>
    [
        .. files.SelectMany(f => f.Rules)
            .SelectMany(r => r.Changes.Select(c => Of(c, patchers)).Distinct())
            .GroupBy(g => g)
            .OrderBy(g => g.Key.Kind)
            .ThenBy(g => g.Key.Name, StringComparer.OrdinalIgnoreCase)
            .Select(g => (g.Key, g.Count())),
    ];

    private static ImportGroup Traits(string trait, PatcherSessions patchers) =>
        new(ImportGroupKind.Traits, patchers.FindTrait(trait)?.GroupName ?? PatcherName(QualifiedNames.PatcherOf(trait), patchers));

    private static string PatcherName(string id, PatcherSessions patchers) =>
        patchers.Sessions.Select(s => s.Patcher).FirstOrDefault(p => p.Id == id)?.Name ?? id;
}
