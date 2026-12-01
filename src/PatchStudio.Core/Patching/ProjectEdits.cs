// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>Everything the project does to records, taken back.</summary>
public static class ProjectEdits
{
    /// <returns>The records taken out of every rule of the project's that names them; a rule over records it does not name is left be.</returns>
    /// <param name="rules">The project's rules, as its replay has them.</param>
    /// <param name="records">The records.</param>
    public static IReadOnlyList<ProjectAction> Clear(IReadOnlyList<Rule> rules, IReadOnlyList<FormKey> records) => [.. TraitGestures.TakeBack(rules, records, _ => true)];
}
