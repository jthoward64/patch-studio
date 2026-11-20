// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Records;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Traits;

/// <summary>A form a link can hold.</summary>
/// <param name="Form">The form; null for none.</param>
/// <param name="Label">Its name and editor ID.</param>
internal sealed record LinkChoice(FormKey? Form, string Label)
{
    /// <summary>A record's label: its name and editor ID, or whichever it has.</summary>
    public static string Of(RecordSummary record) => record switch
    {
        { Name: { } name, EditorId: { } editorId } => Punctuation.Qualified(name, editorId),
        _ => record.Name ?? record.EditorId ?? record.FormKey.ToString(),
    };
}
