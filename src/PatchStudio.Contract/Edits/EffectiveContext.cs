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
    /// <inheritdoc/>
    public FormKey FormKey => record.FormKey;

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
    public string? Trait(RecordTrait trait) => record.Trait(trait);

    /// <inheritdoc/>
    public IMajorRecordGetter Record => record.Record;

    /// <inheritdoc/>
    public bool HasKeyword(string editorId) =>
        effective.Keywords.Contains(new RuntimeKeyword(editorId)) || (modlist.FindKeyword(editorId) is { } keyword && Keywords.Contains(keyword));
}
