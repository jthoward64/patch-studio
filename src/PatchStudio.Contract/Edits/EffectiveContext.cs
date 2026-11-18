// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
namespace PatchStudio.Contract.Edits;

/// <summary>A record's context once Edits apply: their keywords, name, fields and slots in place of the load order's.</summary>
/// <param name="record">The record as the load order leaves it.</param>
/// <param name="effective">The record once the Edits apply.</param>
/// <param name="modlist">Resolves keywords named by editor ID; one the load order lacks is left out of <see cref="Keywords"/>.</param>
public sealed class EffectiveContext(IRecordContext record, EffectiveRecord effective, IModlistContext modlist) : IRecordContext
{
    // each read once; a second thread reading at the same time computes the same text
    private (bool Read, string? Text) _editorId;
    private (bool Read, string? Text) _name;
    private (bool Read, string? Text) _keywordIds;

    /// <inheritdoc/>
    public FormKey FormKey => record.FormKey;

    /// <summary>A text of the record lowered A to Z, keyword editor IDs one per line; null when it has none; kept once read.</summary>
    internal string? Lowered(Rules.TextSource source, IModlistContext modlist)
    {
        switch (source)
        {
            case Rules.TextSource.EditorId:
                if (!_editorId.Read)
                {
                    _editorId = (true, EditorId is { } editorId ? Rules.AsciiText.Lower(editorId) : null);
                }
                return _editorId.Text;
            case Rules.TextSource.Name:
                if (!_name.Read)
                {
                    _name = (true, Name is { } name ? Rules.AsciiText.Lower(name) : null);
                }
                return _name.Text;
            case Rules.TextSource.KeywordEditorIds:
                if (!_keywordIds.Read)
                {
                    _keywordIds = (true, Rules.AsciiText.Lower(string.Join('\n', [.. Keywords.Select(modlist.KeywordEditorId).OfType<string>(), .. effective.Keywords.OfType<RuntimeKeyword>().Select(k => k.EditorId)])));
                }
                return _keywordIds.Text;
            default:
                throw new System.Diagnostics.UnreachableException();
        }
    }

    /// <inheritdoc/>
    public ModKey Plugin => record.Plugin;

    /// <inheritdoc/>
    public string RecordType => record.RecordType;

    /// <inheritdoc/>
    public string? EditorId => record.EditorId;

    /// <inheritdoc/>
    public string? Name => effective.Name;

    /// <inheritdoc/>
    public IReadOnlySet<FormKey> Keywords { get; } = effective.Keywords
        .Select(k => k switch
        {
            KeywordForm form => form.FormKey,
            RuntimeKeyword runtime => modlist.FindKeyword(runtime.EditorId),
            _ => null,
        })
        .OfType<FormKey>()
        .ToHashSet();

    /// <inheritdoc/>
    public IReadOnlySet<int>? BipedSlots => effective.BipedSlots;

    /// <inheritdoc/>
    public double? Field(RecordField field) => effective.Fields.TryGetValue(field, out var value) ? value : record.Field(field);

    /// <inheritdoc/>
    public IReadOnlySet<FormKey>? EffectKeywords => record.EffectKeywords;

    /// <inheritdoc/>
    public string? Trait(RecordTrait trait) => record.Trait(trait);

    /// <inheritdoc/>
    public IMajorRecordGetter Record => record.Record;

    /// <inheritdoc/>
    public bool HasKeyword(string editorId) =>
        effective.Keywords.Contains(new RuntimeKeyword(editorId)) || (modlist.FindKeyword(editorId) is { } keyword && Keywords.Contains(keyword));
}
