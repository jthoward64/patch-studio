// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Kit;

/// <summary>
/// A static name table: a text's vector is the mean of its known pieces' rows, scaled to length one, and nothing at all
/// when it has no known piece. Rows are kept as bytes with a scale each.
/// </summary>
public sealed class NameVectors
{
    private readonly WordPieces _pieces;
    private readonly sbyte[] _rows;
    private readonly float[] _scales;

    /// <summary>A table.</summary>
    /// <param name="pieces">The tokenizer whose ids index the rows.</param>
    /// <param name="rows">The rows one after another.</param>
    /// <param name="scales">Each row's scale.</param>
    public NameVectors(WordPieces pieces, sbyte[] rows, float[] scales)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(scales);
        (_pieces, _rows, _scales) = (pieces, rows, scales);
        Width = rows.Length / scales.Length;
    }

    /// <summary>How many numbers a vector has.</summary>
    public int Width { get; }

    /// <summary>A text's vector.</summary>
    /// <param name="text">The text.</param>
    public double[] Vector(string text)
    {
        var vector = new double[Width];
        var known = _pieces.Ids(text).Where(id => id != _pieces.Unknown).ToList();
        if (known.Count == 0)
        {
            return vector;
        }
        foreach (var id in known)
        {
            for (var i = 0; i < Width; i++)
            {
                vector[i] += _rows[(id * Width) + i] * _scales[id];
            }
        }
        var length = Math.Sqrt(vector.Sum(v => v * v));
        for (var i = 0; i < Width; i++)
        {
            vector[i] = vector[i] / known.Count / Math.Max(length / known.Count, 1e-12);
        }
        return vector;
    }
}
