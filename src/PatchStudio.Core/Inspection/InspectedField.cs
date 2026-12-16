// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Core.Inspection;

/// <summary>A field across a record's override chain.</summary>
/// <param name="Name">The field's name, or a list entry's as <see cref="FieldNode.Name"/> gives it.</param>
/// <param name="Values">Its value in each plugin of the chain, in load order; null where unset or a container.</param>
/// <param name="Errors">Why each plugin's value could not be read, where it could not.</param>
/// <param name="SetBy">The plugin, as an index into the chain, that last changed the field; 0 when only the origin set it.</param>
/// <param name="Children">The fields of a sub-object, or the entries of a list, merged the same way.</param>
/// <param name="Decided">Its value in each layer as only that layer's changes that decide a value again leave it, the others building on the value
/// before; null when every layer decides all it changes.</param>
public sealed record InspectedField(
    string Name, IReadOnlyList<string?> Values, IReadOnlyList<Problem?> Errors, int SetBy, IReadOnlyList<InspectedField> Children, IReadOnlyList<string?>? Decided = null)
{
    /// <summary>A plugin after the origin changed it.</summary>
    public bool Changed => SetBy > 0;
}
