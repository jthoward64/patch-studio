// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Export;

/// <summary>The edits whose record shapes differ between games.</summary>
internal interface IRecordMutator
{
    bool CanSet(IMajorRecordGetter record, RecordField field);

    void Set(IMajorRecord record, RecordField field, double value);

    /// <summary>Whether the record is a leveled list, container, outfit or NPC that items can be added to.</summary>
    bool CanDistributeTo(IMajorRecordGetter record);

    void Distribute(IMajorRecord record, FormKey item, short level, short count);

    bool IsFormList(IMajorRecordGetter record);

    void AddToFormList(IMajorRecord record, FormKey item);

    /// <summary>Defines a keyword with this editor ID in the patch.</summary>
    FormKey DefineKeyword(IMod patch, string editorId);

    void SetMasters(IMod patch, IEnumerable<ModKey> masters);
}
