// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Export;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Export;

/// <summary>The exported changes one mod's rules change back in game, or that nothing applies.</summary>
/// <param name="Header">The mod and how many changes.</param>
/// <param name="Rules">By the rule that changes them back.</param>
internal sealed record ConflictGroup(string Header, IReadOnlyList<ConflictRule> Rules)
{
    /// <summary>Grouped by mod, most changes first, then by rule.</summary>
    /// <param name="conflicts">The conflicts.</param>
    /// <param name="formName">A form's name or editor ID.</param>
    public static IReadOnlyList<ConflictGroup> Of(IReadOnlyList<RuntimeConflict> conflicts, Func<FormKey, string> formName) =>
    [
        .. conflicts
            .GroupBy(c => c.UndoneBy is null ? Strings.ExportConflictsUnapplied : c.UndoneBy.Mod ?? Strings.ExportConflictsNoMod)
            .OrderByDescending(g => g.Count())
            .ThenBy(g => g.Key, StringComparer.CurrentCultureIgnoreCase)
            .Select(g => new ConflictGroup(
                Formats.Format(Formats.ExportConflictsMod, g.Key, g.Count()),
                [
                    .. g.GroupBy(c => c.UndoneBy)
                        .OrderBy(r => r.Key?.Rule.Path, StringComparer.OrdinalIgnoreCase)
                        .ThenBy(r => r.Key?.Rule.Line)
                        .Select(r => new ConflictRule(
                            r.Key is { } rule ? Formats.Format(Formats.ExportConflictsRule, rule.Framework, rule.Rule) : null,
                            [.. r.Select(c => Formats.Format(Formats.ExportConflictsChange, c.RecordName, ConflictText.Of(c.Change, formName)))])),
                ])),
    ];
}

/// <param name="Header">The framework and the rule's file and line; null for changes nothing applies.</param>
/// <param name="Changes">Each record and what of it is changed back.</param>
internal sealed record ConflictRule(string? Header, IReadOnlyList<string> Changes);
