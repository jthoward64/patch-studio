// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Patching;

/// <summary>A record's context with the project's keywords and name in place of the load order's.</summary>
/// <param name="record">The record as the load order leaves it.</param>
/// <param name="effective">The record once the Edits apply.</param>
/// <param name="modlist">Resolves keywords named by editor ID; one the load order lacks is left out.</param>
public sealed class EffectiveContext(IRecordContext record, EffectiveRecord effective, IModlistContext modlist) : IRecordContext
{
    public FormKey FormKey => record.FormKey;

    public ModKey Plugin => record.Plugin;

    public string RecordType => record.RecordType;

    public string? EditorId => record.EditorId;

    public string? Name => effective.Name;

    public IReadOnlySet<FormKey> Keywords { get; } = effective.Keywords
        .Select(k => k switch
        {
            KeywordForm form => form.FormKey,
            RuntimeKeyword runtime => modlist.FindKeyword(runtime.EditorId),
            _ => null,
        })
        .OfType<FormKey>()
        .ToHashSet();

    public IReadOnlySet<int>? BipedSlots => effective.BipedSlots;

    public double? Field(RecordField field) => effective.Fields.TryGetValue(field, out var value) ? value : record.Field(field);

    public IMajorRecordGetter Record => record.Record;

    public bool HasKeyword(string editorId) => modlist.FindKeyword(editorId) is { } keyword && Keywords.Contains(keyword);
}
