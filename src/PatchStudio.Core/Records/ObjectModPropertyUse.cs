// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Records;

/// <summary>How the load order's Fallout 4 object mods use a property name.</summary>
/// <param name="Types">The kinds of value they give it, most used first.</param>
/// <param name="FormKinds">The types of the forms they give it, most used first.</param>
public sealed record ObjectModPropertyUse(IReadOnlyList<ObjectModValueType> Types, IReadOnlyList<RecordKind> FormKinds)
{
    public static ObjectModPropertyUse None { get; } = new([], []);
}
