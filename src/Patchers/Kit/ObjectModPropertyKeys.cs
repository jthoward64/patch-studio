// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Kit;

/// <summary>How a rule line adds and removes a Fallout 4 object mod's properties.</summary>
/// <param name="Add">The list key properties are added with.</param>
/// <param name="AddEntry">A property added, as its list entry; null for one the line cannot add to the mod.</param>
/// <param name="Remove">The list key and entry that take exactly this property off the mod; null where none picks out just it.</param>
public sealed record ObjectModPropertyKeys(
    string Add,
    Func<IModlistContext, IRecordContext, ObjectModProperty, string?> AddEntry,
    Func<IModlistContext, IRecordContext, ObjectModProperty, (string Key, string Entry)?> Remove);
