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
    /// <param name="modOf">The mod installing a file.</param>
    public static IReadOnlyList<EditRowViewModel> Of(
        RecordKind kind, IEnumerable<(RecordSummary Record, string Name, IReadOnlyList<AppliedEdit> Edits)> edits, Func<FormKey, string> formName, Func<string, string> traitName,
        Func<string, string?> modOf) =>
    [
        .. edits.SelectMany(r => r.Edits.Select(edit =>
        {
            var words = ChangeText.Words(edit.Edit.Change, formName);
            var (from, mod, file) = OriginText.Of(edit.Origin, traitName, modOf);
            return new EditRowViewModel(r.Name, words.What, words.Value, from, mod, file, edit, kind, r.Record) { Reason = OriginText.Reason(edit.Origin) };
        })),
    ];
}
