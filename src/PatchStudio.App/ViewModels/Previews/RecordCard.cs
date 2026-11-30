// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Traits.Entries;

namespace PatchStudio.ViewModels.Previews;

/// <summary>The previews every record has: what it is, where it comes from and a few things that matter when patching it, then apart its keywords.</summary>
internal static class RecordCard
{
    /// <param name="session">The project's session.</param>
    /// <param name="record">The record, read earlier through the session.</param>
    /// <returns>The record's card, and its keywords when it has any; null for a record the session has not read.</returns>
    public static (ShownPreview Card, ShownPreview? Keywords)? Of(ProjectSession session, RecordSummary record)
    {
        if (session.Overview(record.FormKey) is not { } overview)
        {
            return null;
        }
        var effective = overview.Effective;
        var highlights = RecordHighlights.For(effective.RecordType);
        var formName = FormNames.Of(session, highlights.OfType<LinkHighlight>().Select(h => effective.Link(h.Link)).OfType<FormKey>());
        var game = session.Modlist.Release.ToCategory();
        List<PreviewRow> rows =
        [
            new(Strings.PreviewRecordType, effective.RecordType),
            .. Optional(Strings.PreviewRecordName, effective.Name),
            .. Optional(Strings.PreviewRecordEditorId, effective.EditorId),
            new(Strings.PreviewRecordFormId, record.FormKey.ToString()),
            new(Strings.PreviewRecordDefinedIn, record.Origin.FileName),
            new(Strings.PreviewRecordLastChangedIn, record.Plugin.FileName, record.Overrides.Count > 1 ? Formats.Format(Formats.PreviewRecordPlugins, record.Overrides.Count) : null),
            .. highlights.Select(h => Highlight(h, effective, formName, game)).OfType<PreviewRow>(),
        ];
        List<PreviewRow> keywords = [.. Keywords(overview, session.Patchers.TraitName)];
        return (new ShownPreview(Strings.PreviewRecord, Strings.PreviewRecordDescription, rows, null),
            keywords.Count > 0 ? new ShownPreview(Strings.PreviewRecordKeywords, null, keywords, null) : null);
    }

    private static IEnumerable<PreviewRow> Optional(string label, string? value) => value is { Length: > 0 } ? [new PreviewRow(label, value)] : [];

    private static PreviewRow? Highlight(RecordHighlight highlight, IRecordContext record, Func<FormKey, string> formName, GameCategory game) => highlight switch
    {
        FieldHighlight field when record.Field(field.Field) is { } value => new(RecordLabels.Field(field.Field), RecordLabels.Number(value)),
        LinkHighlight link when record.Link(link.Link) is { } form => new(RecordLabels.Link(link.Link), formName(form)),
        TraitHighlight trait when ItemTypeText.Of(record.Trait(trait.Trait)) is { } value => new(RecordLabels.Trait(trait.Trait), value),
        SlotsHighlight when record.BipedSlots is { Count: > 0 } slots => new(Strings.PreviewRecordSlots, Punctuation.List(slots.Order().Select(s => SlotNames.Of(game, s)))),
        _ => null,
    };

    // the label once, on the first
    private static IEnumerable<PreviewRow> Keywords(RecordOverview overview, Func<string, string> traitName) =>
        overview.Keywords.Select(keyword => new PreviewRow(
            "",
            keyword.EditorId ?? keyword.Form?.ToString() ?? "",
            keyword.RemovedBy is { } removed ? Formats.Format(Formats.EntryRemovedBy, Source(overview.Effective, removed, traitName)) : Source(overview.Effective, keyword.By, traitName)));

    // a runtime rule by its framework, mod and line; anything else by name
    private static string Source(IRecordContext record, EditOrigin? by, Func<string, string> traitName) =>
        EntrySources.Of([(record, by)], traitName) is var (text, tip) ? tip ?? text : "";
}
