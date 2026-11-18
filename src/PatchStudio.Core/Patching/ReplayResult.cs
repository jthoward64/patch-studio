// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <param name="Edits">Every Edit the project's actions produce: the applied Traits' record by record, then each rule's in action order.</param>
/// <param name="Traits">The Traits applied to each record, by qualified name, with the Recipe that applied each.</param>
/// <param name="Problems">Traits, Recipes or records the installed patchers and modlist no longer provide.</param>
/// <param name="Dismissed">The suggested Traits the user dismissed, per record.</param>
/// <param name="Flags">The flagged records' flags.</param>
public sealed record ReplayResult(
    IReadOnlyList<AppliedEdit> Edits,
    IReadOnlyDictionary<FormKey, IReadOnlyDictionary<string, string?>> Traits,
    IReadOnlyList<string> Problems,
    IReadOnlyDictionary<FormKey, IReadOnlySet<string>> Dismissed,
    IReadOnlyDictionary<FormKey, FlagKind> Flags)
{
    /// <summary>The Traits dismissed for a record.</summary>
    public IReadOnlySet<string> DismissedFor(FormKey record) => Dismissed.GetValueOrDefault(record) ?? new HashSet<string>();
}
