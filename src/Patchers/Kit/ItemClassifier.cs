// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json;
using Mutagen.Bethesda;

namespace PatchStudio.Patchers.Kit;

/// <summary>
/// One of the item model's outputs: a logistic regression over each text field's term weights, the name's vector, how many
/// quests point at the item, and its numbers standardized.
/// </summary>
public sealed class ItemClassifier
{
    private readonly (string Field, TermWeights Weights)[] _fields;
    private readonly NameVectors _names;
    private readonly double _nameScale;
    private readonly int[] _numbers;
    private readonly float[] _mean;
    private readonly float[] _scale;
    private readonly float[] _coefficients;
    private readonly float[] _intercepts;
    private readonly int _width;

    internal ItemClassifier(ModelFile file, string key, NameVectors names)
    {
        var spec = file.Header.GetProperty("models").GetProperty(key);
        Classes = [.. spec.GetProperty("classes").EnumerateArray().Select(c => c.GetString()!)];
        _numbers = [.. spec.GetProperty("num").EnumerateArray().Select(n => n.GetInt32())];
        _fields = [.. spec.GetProperty("vectorizers").EnumerateArray().Select((v, i) => (v.GetProperty("field").GetString()!, Weights(v, file.Floats($"{key}.idf{i}"))))];
        (_names, _nameScale) = (names, file.Header.GetProperty("embedScale").GetDouble());
        (_mean, _scale) = (file.Floats($"{key}.mean"), file.Floats($"{key}.scale"));
        (_coefficients, _intercepts) = (file.Floats($"{key}.coef"), file.Floats($"{key}.intercept"));
        _width = _coefficients.Length / Classes.Count;
    }

    /// <summary>What it can say, in the order of its likelihoods.</summary>
    public IReadOnlyList<string> Classes { get; }

    /// <summary>How likely each class is for an item.</summary>
    /// <param name="item">The item.</param>
    public IReadOnlyDictionary<string, double> Likelihoods(ItemInputs item)
    {
        ArgumentNullException.ThrowIfNull(item);
        var x = Inputs(item);
        var margins = new double[Classes.Count];
        for (var c = 0; c < margins.Length; c++)
        {
            var margin = (double)_intercepts[c];
            foreach (var (column, value) in x)
            {
                margin += _coefficients[(c * _width) + column] * value;
            }
            margins[c] = margin;
        }
        var top = margins.Max();
        var exp = margins.Select(m => Math.Exp(m - top)).ToArray();
        var sum = exp.Sum();
        return Classes.Index().ToDictionary(c => c.Item, c => exp[c.Index] / sum, StringComparer.Ordinal);
    }

    private List<(int Column, double Value)> Inputs(ItemInputs item)
    {
        var editorId = ItemWords.Of(item.EditorId);
        var texts = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["name"] = item.Name,
            ["edid"] = editorId,
            ["model"] = ItemWords.Of((item.Mesh ?? "").Replace('\\', ' ').Replace(".nif", "", StringComparison.Ordinal)),
            ["preview"] = ItemWords.Of(item.Preview),
            ["effects"] = string.Join(' ', item.Effects.Select(e => e ?? "?")),
            ["kw"] = string.Join(' ', item.Keywords.Where(k => !k.Contains("VendorItem", StringComparison.Ordinal))),
        };
        List<(int, double)> x = [];
        var at = 0;
        foreach (var (field, weights) in _fields)
        {
            x.AddRange(weights.Weights(texts[field]).Select(w => (at + w.Key, w.Value)));
            at += weights.Terms.Count;
        }
        var name = _names.Vector(item.Name.Length > 0 ? item.Name : editorId);
        x.AddRange(name.Select((v, i) => (at + i, v * _nameScale)));
        at += name.Length;
        x.Add((at++, Math.Log(1 + item.Quests)));
        for (var i = 0; i < _numbers.Length; i++)
        {
            x.Add((at + i, (Number(item, _numbers[i]) - _mean[i]) / _scale[i]));
        }
        return x;
    }

    private static double Number(ItemInputs item, int index) => index switch
    {
        0 => Math.Log(1 + Math.Max(item.Value, 0)),
        1 => Math.Log(1 + Math.Max(item.Weight, 0)),
        2 => Math.Log(1 + item.Placed),
        3 => Flag(item.Value == 0),
        4 => Flag(item.Weight == 0),
        5 => Flag(item.Keywords.Count == 0),
        6 => Math.Log(1 + item.Keywords.Count),
        7 => Flag(item.Game == GameCategory.Fallout4),
        8 => Flag(item.Type == "Ingestible"),
        9 => Flag(item.Type == "MiscItem"),
        10 => Flag(item.Type == "Ingredient"),
        _ => Math.Log(1 + (item.Series ?? throw new ArgumentException("this output reads an item's series", nameof(item)))[index - 11]),
    };

    private static double Flag(bool on) => on ? 1 : 0;

    private static TermWeights Weights(JsonElement spec, float[] idf)
    {
        var ngram = spec.GetProperty("ngram").EnumerateArray().Select(n => n.GetInt32()).ToArray();
        var split = new TermSplit(spec.GetProperty("analyzer").GetString() == "char_wb", ngram[0], ngram[1], spec.GetProperty("pattern").GetString() == "nonspace");
        return new TermWeights([.. spec.GetProperty("terms").EnumerateArray().Select(t => t.GetString()!)], idf, split, spec.GetProperty("sublinear").GetBoolean());
    }
}
