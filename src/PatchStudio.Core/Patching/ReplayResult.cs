// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <param name="Edits">Every Edit the project's actions produce, record by record, each record's in the order its steps apply them.</param>
/// <param name="Traits">The Traits applied to each record, by qualified name, with the Recipe that applied each.</param>
/// <param name="Problems">Traits, Recipes or records the installed patchers and modlist no longer provide.</param>
/// <param name="Dismissed">The suggested Traits the user dismissed, per record.</param>
/// <param name="Flags">The flagged records' flags.</param>
public sealed record ReplayResult(
    IReadOnlyList<AppliedEdit> Edits,
    IReadOnlyDictionary<FormKey, IReadOnlyDictionary<string, string?>> Traits,
    IReadOnlyList<Contract.Problem> Problems,
    IReadOnlyDictionary<FormKey, IReadOnlySet<string>> Dismissed,
    IReadOnlyDictionary<FormKey, FlagKind> Flags)
{
    /// <summary>The records each of the project's rules that tests more than which record it is matched; one naming records is left out.</summary>
    public IReadOnlyDictionary<Contract.Rules.Rule, IReadOnlyList<FormKey>> Matched { get; init; } = new Dictionary<Contract.Rules.Rule, IReadOnlyList<FormKey>>();

    /// <summary>The Traits dismissed for a record.</summary>
    public IReadOnlySet<string> DismissedFor(FormKey record) => Dismissed.GetValueOrDefault(record) ?? new HashSet<string>();
}
