// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Core.Inspection;

/// <summary>One field of a record, with its value or its own fields.</summary>
/// <param name="Name">The field's name, or <c>[n]</c> for a list entry.</param>
/// <param name="Value">A simple value as text; null for a container or an unset field.</param>
/// <param name="Children">The fields of a sub-object, or the entries of a list.</param>
/// <param name="Error">Why the field could not be read, when it could not.</param>
public sealed record FieldNode(string Name, string? Value, IReadOnlyList<FieldNode> Children, Problem? Error = null);
