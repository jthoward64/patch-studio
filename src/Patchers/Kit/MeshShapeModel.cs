// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.Json;
using Mutagen.Bethesda.Plugins.Records;

namespace PatchStudio.Patchers.Kit;

/// <summary>
/// What was learned from tagged outfits: for each keyword, how likely an armor is to carry it on a wearer, read from
/// <see cref="MeshShapeFeatures"/>. A few small networks and one set of boosted trees per keyword read the same
/// standardized inputs, and the likelihood is the networks' mean averaged with the trees'. An input is clamped to so many
/// deviations, so a reading nearly always empty does not swamp the rest where it is not.
/// </summary>
public sealed class MeshShapeModel
{
    private const string Male = "sex:male";

    private static readonly Lazy<MeshShapeModel> Own = new(() => Embedded(typeof(MeshShapeModel).Assembly, "MeshShapeModel.bin.gz")!);

    private readonly string[] _inputs;
    private readonly string[] _keywords;
    private readonly Dictionary<string, int> _index;
    private readonly float[] _women;
    private readonly float[] _men;
    private readonly float[] _fill;
    private readonly float[] _mean;
    private readonly float[] _scale;
    private readonly float _clip;
    private readonly Network[] _networks;
    private readonly Trees _trees;

    private MeshShapeModel(JsonElement header, Dictionary<string, Array> arrays, string id)
    {
        Id = id;
        _inputs = Strings(header, "inputs");
        _keywords = Strings(header, "keywords");
        _index = _keywords.Index().ToDictionary(k => k.Item, k => k.Index, StringComparer.Ordinal);
        (_women, _men) = (Floats(header, "women"), Floats(header, "men"));
        (_fill, _mean, _scale) = ((float[])arrays["fill"], (float[])arrays["mean"], (float[])arrays["scale"]);
        _clip = header.GetProperty("clip").GetSingle();
        _networks =
        [
            .. Enumerable.Range(0, header.GetProperty("networks").GetInt32()).Select(n => new Network(
                [.. Enumerable.Range(1, 3).Select(l => new Layer((float[])arrays[$"n{n}.w{l}"], (float[])arrays[$"n{n}.b{l}"]))])),
        ];
        _trees = new Trees((float[])arrays["tree.base"], (short[])arrays["tree.feature"], (float[])arrays["tree.cut"], (int[])arrays["tree.left"],
            (int[])arrays["tree.right"], (int[])arrays["tree.start"], (int[])arrays["tree.count"]);
    }

    /// <summary>The model the Kit ships, read once.</summary>
    public static MeshShapeModel Shipped => Own.Value;

    /// <summary>Which model this is: a fingerprint of the file it was read from.</summary>
    public string Id { get; }

    /// <summary>The keywords it rates.</summary>
    public IReadOnlyList<string> Keywords => _keywords;

    /// <summary>The features it reads, in its own order; one of them tells the wearer's sex.</summary>
    public IReadOnlyList<string> Inputs => _inputs;

    /// <summary>A model embedded gzipped in an assembly; null when it has none by that name.</summary>
    /// <param name="assembly">The assembly.</param>
    /// <param name="name">The resource's logical name.</param>
    public static MeshShapeModel? Embedded(System.Reflection.Assembly assembly, string name)
    {
        using var stream = assembly.GetManifestResourceStream(name);
        if (stream is null)
        {
            return null;
        }
        using var plain = new System.IO.Compression.GZipStream(stream, System.IO.Compression.CompressionMode.Decompress);
        return Read(plain);
    }

    /// <summary>
    /// Reads a model as the trainer writes it: <c>PSCM</c>, the length of a JSON header, the header, then the arrays the
    /// header lists one after another, little-endian. The header names the inputs and keywords, each keyword's threshold
    /// for women and for men, how many networks there are, and how many deviations an input is clamped to.
    /// </summary>
    /// <param name="model">The model, not compressed.</param>
    public static MeshShapeModel Read(Stream model)
    {
        using var buffer = new MemoryStream();
        model.CopyTo(buffer);
        ReadOnlySpan<byte> bytes = buffer.GetBuffer().AsSpan(0, (int)buffer.Length);
        if (!bytes[..4].SequenceEqual("PSCM"u8))
        {
            throw new InvalidDataException("not a mesh shape model");
        }
        var length = MemoryMarshal.Read<int>(bytes[4..8]);
        using var document = JsonDocument.Parse(bytes.Slice(8, length).ToArray());
        var at = 8 + length;
        Dictionary<string, Array> arrays = [with(StringComparer.Ordinal)];
        foreach (var array in document.RootElement.GetProperty("arrays").EnumerateArray())
        {
            var type = array.GetProperty("type").GetString();
            var count = array.GetProperty("shape").EnumerateArray().Aggregate(1, (a, b) => a * b.GetInt32());
            var wide = type is "float32" or "int32" ? 4 : 2;
            var raw = bytes.Slice(at, count * wide);
            // little-endian as written, which is every platform the app runs on
            arrays[array.GetProperty("name").GetString()!] = type switch
            {
                "float32" => MemoryMarshal.Cast<byte, float>(raw).ToArray(),
                "float16" => Widen(MemoryMarshal.Cast<byte, Half>(raw)),
                "int16" => MemoryMarshal.Cast<byte, short>(raw).ToArray(),
                "int32" => MemoryMarshal.Cast<byte, int>(raw).ToArray(),
                _ => throw new InvalidDataException($"array type {type}"),
            };
            at += count * wide;
        }
        return new MeshShapeModel(document.RootElement, arrays, Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes))[..16]);
    }

    /// <summary>The likelihood above which a keyword is taken for a wearer.</summary>
    /// <param name="keyword">The keyword, one of <see cref="Keywords"/>.</param>
    /// <param name="sex">The wearer's sex.</param>
    public double Threshold(string keyword, MaleFemaleGender sex) => (sex == MaleFemaleGender.Male ? _men : _women)[_index[keyword]];

    /// <summary>How likely each keyword is for an armor with these features on a wearer.</summary>
    /// <param name="features">The armor's features, by name; a cloth reading it lacks reads as nothing there to measure.</param>
    /// <param name="sex">The wearer's sex.</param>
    public IReadOnlyDictionary<string, double> Likelihoods(IReadOnlyDictionary<string, double> features, MaleFemaleGender sex)
    {
        var x = new float[_inputs.Length];
        for (var i = 0; i < x.Length; i++)
        {
            var value = _inputs[i] == Male ? (sex == MaleFemaleGender.Male ? 1 : 0) : features.TryGetValue(_inputs[i], out var v) ? (float)v : _fill[i];
            x[i] = Math.Clamp((value - _mean[i]) / _scale[i], -_clip, _clip);
        }
        var learned = new double[_keywords.Length];
        foreach (var network in _networks)
        {
            var rated = network.Rate(x);
            for (var k = 0; k < learned.Length; k++)
            {
                learned[k] += Logistic(rated[k]) / _networks.Length;
            }
        }
        Dictionary<string, double> likelihoods = [with(StringComparer.Ordinal)];
        for (var k = 0; k < learned.Length; k++)
        {
            likelihoods[_keywords[k]] = (learned[k] + Logistic(_trees.Margin(k, x))) / 2;
        }
        return likelihoods;
    }

    private static double Logistic(double margin) => 1 / (1 + Math.Exp(-margin));

    private static float[] Widen(ReadOnlySpan<Half> halves)
    {
        var floats = new float[halves.Length];
        for (var i = 0; i < floats.Length; i++)
        {
            floats[i] = (float)halves[i];
        }
        return floats;
    }

    private static string[] Strings(JsonElement header, string name) => [.. header.GetProperty(name).EnumerateArray().Select(e => e.GetString()!)];

    private static float[] Floats(JsonElement header, string name) => [.. header.GetProperty(name).EnumerateArray().Select(e => e.GetSingle())];

    // weights row by row, one row an output
    private sealed record Layer(float[] Weights, float[] Bias)
    {
        public float[] Apply(float[] input, bool activate)
        {
            var output = new float[Bias.Length];
            for (var o = 0; o < output.Length; o++)
            {
                var sum = Bias[o] + Dot(Weights.AsSpan(o * input.Length, input.Length), input);
                output[o] = activate ? Gelu(sum) : sum;
            }
            return output;
        }

        // several floats at a stride, four strides abreast: the first layer is millions of products an armor
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        private static float Dot(ReadOnlySpan<float> a, ReadOnlySpan<float> b)
        {
            ref var x = ref MemoryMarshal.GetReference(a);
            ref var y = ref MemoryMarshal.GetReference(b);
            var width = Vector<float>.Count;
            var (s0, s1, s2, s3) = (Vector<float>.Zero, Vector<float>.Zero, Vector<float>.Zero, Vector<float>.Zero);
            var i = 0;
            for (; i <= a.Length - (4 * width); i += 4 * width)
            {
                s0 += Vector.LoadUnsafe(ref x, (nuint)i) * Vector.LoadUnsafe(ref y, (nuint)i);
                s1 += Vector.LoadUnsafe(ref x, (nuint)(i + width)) * Vector.LoadUnsafe(ref y, (nuint)(i + width));
                s2 += Vector.LoadUnsafe(ref x, (nuint)(i + (2 * width))) * Vector.LoadUnsafe(ref y, (nuint)(i + (2 * width)));
                s3 += Vector.LoadUnsafe(ref x, (nuint)(i + (3 * width))) * Vector.LoadUnsafe(ref y, (nuint)(i + (3 * width)));
            }
            var sum = Vector.Sum(s0 + s1 + s2 + s3);
            for (; i < a.Length; i++)
            {
                sum += a[i] * b[i];
            }
            return sum;
        }

        // the tanh form the networks were trained with
        private static float Gelu(float x) => 0.5f * x * (1 + MathF.Tanh(0.7978845608f * (x + (0.044715f * x * x * x))));
    }

    private sealed record Network(Layer[] Layers)
    {
        public float[] Rate(float[] input)
        {
            var values = input;
            for (var l = 0; l < Layers.Length; l++)
            {
                values = Layers[l].Apply(values, l < Layers.Length - 1);
            }
            return values;
        }
    }

    // every keyword's trees end to end: a node splits on Feature below Cut to the left, a leaf has no feature and holds
    // its value in Cut; Start is where each tree's nodes begin, Count how many trees each keyword has
    private sealed record Trees(float[] Base, short[] Feature, float[] Cut, int[] Left, int[] Right, int[] Start, int[] Count)
    {
        private readonly int[] _first = [0, .. Count.Select((_, k) => Count.Take(k + 1).Sum())];

        public double Margin(int keyword, float[] x)
        {
            double margin = Base[keyword];
            for (var t = _first[keyword]; t < _first[keyword + 1]; t++)
            {
                var node = Start[t];
                while (Feature[node] >= 0)
                {
                    node = x[Feature[node]] < Cut[node] ? Left[node] : Right[node];
                }
                margin += Cut[node];
            }
            return margin;
        }
    }
}
