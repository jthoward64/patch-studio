// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Projects;

/// <summary>The rows of the Edits view: each record's Edits, the project's own first, then those frameworks make in game.</summary>
internal static class EditRows
{
    /// <param name="kind">The records' kind.</param>
    /// <param name="edits">Each record with its name and its Edits in that order.</param>
    /// <param name="formName">A form's name or editor ID.</param>
    /// <param name="traitName">A Trait's name from its qualified name.</param>
    public static IReadOnlyList<EditRowViewModel> Of(
        RecordKind kind, IEnumerable<(RecordSummary Record, string Name, IReadOnlyList<AppliedEdit> Edits)> edits, Func<FormKey, string> formName, Func<string, string> traitName) =>
    [
        .. edits.SelectMany(r => r.Edits.Select(edit =>
        {
            var words = ChangeText.Words(edit.Edit.Change, formName);
            var (from, mod, file) = edit.Origin switch
            {
                ProjectOrigin { Trait: { } trait } => (traitName(trait), "", ""),
                ProjectOrigin => (Strings.RulesProject, "", ""),
                RuntimeOrigin runtime => (runtime.Framework, runtime.Mod ?? "", runtime.Rule.ToString()),
                _ => throw new System.Diagnostics.UnreachableException(),
            };
            return new EditRowViewModel(r.Name, words.What, words.Value, from, mod, file, edit, kind, r.Record);
        })),
    ];
}
