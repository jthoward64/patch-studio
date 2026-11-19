// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;

namespace PatchStudio.Resources;

/// <summary>What of a record an export changes that does not last in game, as the user reads it.</summary>
internal static class ConflictText
{
    /// <param name="aspect">What it changes.</param>
    /// <param name="formName">A form's name or editor ID.</param>
    public static string Of(ConflictAspect aspect, Func<FormKey, string> formName) => aspect switch
    {
        KeywordAspect { Keyword: KeywordForm form } => Formats.Format(Formats.ConflictKeyword, formName(form.FormKey)),
        KeywordAspect { Keyword: RuntimeKeyword runtime } => Formats.Format(Formats.ConflictKeyword, runtime.EditorId),
        NameAspect => Strings.ConflictName,
        DescriptionAspect => Strings.ConflictDescription,
        FieldAspect field => RecordLabels.Field(field.Field),
        LinkAspect link => RecordLabels.Link(link.Link),
        FlagAspect flag => RecordLabels.Flag(flag.Flag),
        EntryAspect entry => Formats.Format(Formats.ConflictEntry, RecordLabels.List(entry.List), formName(entry.Form)),
        AttachParentSlotAspect slot => Formats.Format(Formats.ConflictAttachSlot, formName(slot.Slot)),
        ObjectModPropertyAspect property => Formats.Format(Formats.ConflictProperty, property.Name),
        SlotAspect slot => Formats.Format(Formats.ConflictSlot, slot.Slot),
        _ => aspect.ToString(),
    };

    /// <summary>Every form the aspects name, to look their names up at once.</summary>
    public static IReadOnlySet<FormKey> Forms(IEnumerable<ConflictAspect> aspects)
    {
        HashSet<FormKey> forms = [];
        foreach (var aspect in aspects)
        {
            Of(aspect, form =>
            {
                forms.Add(form);
                return "";
            });
        }
        return forms;
    }
}
