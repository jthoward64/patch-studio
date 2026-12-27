// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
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
    /// <param name="hand">Which Edits made by hand can be changed here.</param>
    /// <param name="layerOf">The project's layer with an ID; null for none.</param>
    public static IReadOnlyList<EditRowViewModel> Of(
        RecordKind kind, IEnumerable<(RecordSummary Record, string Name, IReadOnlyList<AppliedEdit> Edits)> edits, Func<FormKey, string> formName, Func<string, string> traitName,
        Func<string, string?> modOf, HandEdits hand, Func<string, RulesLayer?> layerOf) =>
    [
        .. edits.SelectMany(r => r.Edits.Select(edit =>
        {
            var words = ChangeText.Words(edit.Edit.Change, formName);
            var (from, mod, file) = OriginText.Of(edit.Origin, traitName);
            var layer = edit.Origin.Own()?.Layer is { } id ? layerOf(id) : null;
            return new EditRowViewModel(r.Name, words.What, words.Value, from, layer?.Name ?? mod, file, edit, kind, r.Record)
            {
                Reason = OriginText.Reason(edit.Origin, modOf),
                IsManual = hand.Changeable(edit),
                Locked = !hand.Changeable(edit) && edit.Origin.Own() is { ByHand: true } && layer is { TakesEdits: true } ? Formats.Format(Formats.EditsInOtherLayer, layer.Name) : null,
            };
        })),
    ];
}
