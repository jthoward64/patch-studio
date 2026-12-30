// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Inspection;

/// <param name="FormKey">The record.</param>
/// <param name="Layers">Its override chain's plugins in load order, then the project's Edits when shown.</param>
/// <param name="Fields">Its fields across the layers.</param>
public sealed record InspectedRecord(FormKey FormKey, IReadOnlyList<string> Layers, IReadOnlyList<InspectedField> Fields)
{
    /// <summary>How many of the last layers the project does not have, each shown as it would leave the record alone.</summary>
    public int Offered { get; init; }

    /// <summary>The forms its values are, which <see cref="Named"/> can name.</summary>
    public IReadOnlySet<FormKey> Forms => Fields.SelectMany(Values).Select(v => FormKey.TryFactory(v)).OfType<FormKey>().Where(f => !f.IsNull).ToHashSet();

    /// <summary>The record with each value that is a form named before it.</summary>
    /// <param name="name">A form's name; null for one left as it is.</param>
    public InspectedRecord Named(Func<FormKey, string?> name) => this with { Fields = [.. Fields.Select(f => f.Named(name))] };

    private static IEnumerable<string> Values(InspectedField field) => field.Values.OfType<string>().Concat(field.Children.SelectMany(Values));
}
