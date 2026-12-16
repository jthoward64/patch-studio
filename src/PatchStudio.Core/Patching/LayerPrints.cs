// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Immutable;
using System.Globalization;
using System.Text;

namespace PatchStudio.Core.Patching;

/// <summary>What each layer's steps assert on records, printed by layer and record type: a step counts for its record's type and the types of the
/// records its Edits reach, and for the layer alone, whatever the layers above it do.</summary>
internal sealed class LayerPrints
{
    /// <summary>The type of a record Edits reach when it cannot be told; it counts for every type.</summary>
    public const string AnyType = "";

    private readonly ImmutableDictionary<string, ImmutableDictionary<string, StepsPrint>> _byLayer;

    private LayerPrints(ImmutableDictionary<string, ImmutableDictionary<string, StepsPrint>> byLayer) => _byLayer = byLayer;

    public static LayerPrints None { get; } = new(ImmutableDictionary.Create<string, ImmutableDictionary<string, StepsPrint>>(StringComparer.Ordinal));

    /// <summary>The layer's prints by record type; none for a layer asserting nothing.</summary>
    public IReadOnlyDictionary<string, StepsPrint> Of(string layer) =>
        _byLayer.GetValueOrDefault(layer) ?? [];

    /// <summary>These prints with some steps' taken out and others put in.</summary>
    public LayerPrints With(IEnumerable<StepPrinted> removed, IEnumerable<StepPrinted> added)
    {
        var deltas = new Dictionary<(string Layer, string Type), StepsPrint>();
        foreach (var edit in removed)
        {
            deltas[(edit.Layer, edit.Type)] = deltas.GetValueOrDefault((edit.Layer, edit.Type)).Minus(edit.Print);
        }
        foreach (var edit in added)
        {
            deltas[(edit.Layer, edit.Type)] = deltas.GetValueOrDefault((edit.Layer, edit.Type)).Plus(edit.Print);
        }
        var layers = _byLayer.ToBuilder();
        foreach (var byLayer in deltas.Where(d => d.Value != default).GroupBy(d => d.Key.Layer, StringComparer.Ordinal))
        {
            var types = layers.GetValueOrDefault(byLayer.Key)?.ToBuilder() ?? ImmutableDictionary.CreateBuilder<string, StepsPrint>(StringComparer.Ordinal);
            foreach (var ((_, type), delta) in byLayer)
            {
                var sum = types.GetValueOrDefault(type).Plus(delta);
                if (sum.Count == 0)
                {
                    types.Remove(type);
                }
                else
                {
                    types[type] = sum;
                }
            }
            if (types.Count == 0)
            {
                layers.Remove(byLayer.Key);
            }
            else
            {
                layers[byLayer.Key] = types.ToImmutable();
            }
        }
        return new(layers.ToImmutable());
    }

    /// <summary>A print of what the layers assert on records of the types, the layers in their order; layers asserting nothing on them are left out.</summary>
    /// <param name="layers">The layers' IDs, in stack order.</param>
    /// <param name="types">The record types; every type when null.</param>
    public string Below(IEnumerable<string> layers, IReadOnlySet<string>? types)
    {
        var text = new StringBuilder();
        foreach (var layer in layers)
        {
            var kept = Of(layer).Where(p => types is null || p.Key.Length == 0 || types.Contains(p.Key)).OrderBy(p => p.Key, StringComparer.Ordinal).ToList();
            if (kept.Count == 0)
            {
                continue;
            }
            text.Append('|');
            foreach (var (type, print) in kept)
            {
                text.Append(CultureInfo.InvariantCulture, $"{type}:{print.High:x16}{print.Low:x16}:{print.Count};");
            }
        }
        return InputFingerprints.Hash(text.ToString());
    }
}

/// <summary>One step's print, with its layer and a record type it counts for.</summary>
internal readonly record struct StepPrinted(string Layer, string Type, StepsPrint Print);
