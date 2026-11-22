// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json;

namespace PatchStudio.Patchers.Kit;

/// <summary>
/// Boosted trees learned from curated outfits, one ensemble per keyword, reading <see cref="CoverageFeatures"/> of an
/// armor on a woman: the keyword's likelihood is the logistic of a base margin plus each tree's leaf.
/// </summary>
public sealed class CoverageModel
{
    private readonly string[] _features;
    private readonly Dictionary<string, Ensemble> _keywords;

    private CoverageModel(string[] features, Dictionary<string, Ensemble> keywords) => (_features, _keywords) = (features, keywords);

    /// <summary>The keywords it decides.</summary>
    public IReadOnlyCollection<string> Keywords => _keywords.Keys;

    /// <summary>The features it reads, in the order its trees index them.</summary>
    public IReadOnlyList<string> Features => _features;

    /// <summary>A model embedded gzipped in an assembly; null when it has none by that name.</summary>
    /// <param name="assembly">The assembly.</param>
    /// <param name="name">The resource's logical name.</param>
    public static CoverageModel? Embedded(System.Reflection.Assembly assembly, string name)
    {
        using var stream = assembly.GetManifestResourceStream(name);
        if (stream is null)
        {
            return null;
        }
        using var json = new System.IO.Compression.GZipStream(stream, System.IO.Compression.CompressionMode.Decompress);
        return Read(json);
    }

    /// <summary>Reads a model as <c>learn/export.py</c> writes it: its features, and per keyword a threshold, a base margin and trees as parallel arrays of split feature, split value or leaf value, children and the side missing values go.</summary>
    /// <param name="json">The model.</param>
    public static CoverageModel Read(Stream json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        string[] features = [.. root.GetProperty("features").EnumerateArray().Select(f => f.GetString()!)];
        Dictionary<string, Ensemble> keywords = [with(StringComparer.Ordinal)];
        foreach (var keyword in root.GetProperty("keywords").EnumerateObject())
        {
            Tree[] trees = [.. keyword.Value.GetProperty("trees").EnumerateArray().Select(t => new Tree(
                Ints(t, "f"), [.. t.GetProperty("c").EnumerateArray().Select(c => c.GetSingle())], Ints(t, "l"), Ints(t, "r"), [.. Ints(t, "m").Select(m => m != 0)]))];
            keywords[keyword.Name] = new Ensemble(keyword.Value.GetProperty("threshold").GetDouble(), keyword.Value.GetProperty("base").GetDouble(), trees);
        }
        return new CoverageModel(features, keywords);
    }

    /// <summary>The likelihood above which it takes the keyword.</summary>
    /// <param name="keyword">The keyword, one of <see cref="Keywords"/>.</param>
    public double Threshold(string keyword) => _keywords[keyword].Threshold;

    /// <summary>How likely the keyword is for an armor with these features.</summary>
    /// <param name="keyword">The keyword, one of <see cref="Keywords"/>.</param>
    /// <param name="features">The armor's features, by name; one it lacks reads as <see cref="CoverageFeatures.Absent"/>.</param>
    public double Likelihood(string keyword, IReadOnlyDictionary<string, double> features)
    {
        var vector = new double[_features.Length];
        for (var i = 0; i < vector.Length; i++)
        {
            vector[i] = features.TryGetValue(_features[i], out var v) ? v : CoverageFeatures.Absent(_features[i]);
        }
        return Likelihood(keyword, vector);
    }

    /// <summary>How likely the keyword is for an armor whose features are already in <see cref="Features"/>' order.</summary>
    /// <param name="keyword">The keyword, one of <see cref="Keywords"/>.</param>
    /// <param name="vector">The features; NaN where missing.</param>
    public double Likelihood(string keyword, double[] vector)
    {
        var ensemble = _keywords[keyword];
        var margin = ensemble.Base;
        foreach (var tree in ensemble.Trees)
        {
            margin += tree.Leaf(vector);
        }
        return 1 / (1 + Math.Exp(-margin));
    }

    private static int[] Ints(JsonElement tree, string name) => [.. tree.GetProperty(name).EnumerateArray().Select(e => e.GetInt32())];

    private sealed record Ensemble(double Threshold, double Base, Tree[] Trees);

    // node i splits on feature F[i] below value C[i] to the left, compared in single precision as the trees were learned;
    // a leaf has no left child and holds its value in C
    private sealed record Tree(int[] F, float[] C, int[] L, int[] R, bool[] MissingLeft)
    {
        public double Leaf(double[] vector)
        {
            var node = 0;
            while (L[node] >= 0)
            {
                var x = vector[F[node]];
                node = double.IsNaN(x) ? (MissingLeft[node] ? L[node] : R[node]) : (float)x < C[node] ? L[node] : R[node];
            }
            return C[node];
        }
    }
}
