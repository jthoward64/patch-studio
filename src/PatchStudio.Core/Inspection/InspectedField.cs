// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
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
    /// <summary>The form telling a list entry of several values from the others; null for any other field.</summary>
    public string? Form { get; init; }

    /// <summary>A plugin after the origin changed it.</summary>
    public bool Changed => SetBy > 0;

    /// <summary>The field with each value that is a form named before it.</summary>
    /// <param name="name">A form's name; null for one left as it is.</param>
    public InspectedField Named(Func<FormKey, string?> name) => this with
    {
        Values = [.. Values.Select(v => Named(v, name))],
        Decided = Decided is null ? null : [.. Decided.Select(v => Named(v, name))],
        Children = [.. Children.Select(c => c.Named(name))],
    };

    private static string? Named(string? value, Func<FormKey, string?> name) => FormKey.TryFactory(value) is { } form && name(form) is { } named ? $"{named} ({value})" : value;
}
