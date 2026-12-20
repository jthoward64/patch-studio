// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections;
using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Records;

/// <summary>Field values as Mutagen holds them, compared as values.</summary>
internal static class FieldValues
{
    /// <summary>The value with each link as its form, or null for an empty one, and a list as a list of those.</summary>
    public static object? Normal(object? value) => value switch
    {
        null => null,
        IFormLinkIdentifier link => link.FormKey.IsNull ? null : link.FormKey,
        string text => text,
        IEnumerable items => items.Cast<object?>().Select(Normal).ToList(),
        _ => value,
    };

    /// <summary>Whether two normal values are the same; lists by their items in order.</summary>
    public static bool Same(object? first, object? second) => (first, second) switch
    {
        (null, null) => true,
        (null, _) or (_, null) => false,
        (List<object?> a, List<object?> b) => a.Count == b.Count && a.Zip(b).All(p => Same(p.First, p.Second)),
        _ => Equals(first, second),
    };
}
