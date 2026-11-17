// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Assets.Swf;

/// <summary>One set of a shape's fill and line styles, and the edges drawn with each.</summary>
internal sealed class SwfStyleSet
{
    private readonly IReadOnlyList<SwfPaint> _fills;
    private readonly IReadOnlyList<(float Width, SwfPaint Paint)> _lines;
    private readonly List<SwfEdge>[] _fillEdges;
    private readonly List<SwfEdge>[] _lineEdges;

    private readonly bool _nonZero;

    public SwfStyleSet(IReadOnlyList<SwfPaint> fills, IReadOnlyList<(float Width, SwfPaint Paint)> lines, int fillBits, int lineBits, bool nonZero)
    {
        (_fills, _lines, FillBits, LineBits, _nonZero) = (fills, lines, fillBits, lineBits, nonZero);
        _fillEdges = [.. fills.Select(_ => new List<SwfEdge>())];
        _lineEdges = [.. lines.Select(_ => new List<SwfEdge>())];
    }

    public int FillBits { get; }

    public int LineBits { get; }

    /// <summary>An edge with <paramref name="fill1"/> on its left as drawn and <paramref name="fill0"/> on its right; 0 is none.</summary>
    public void Add(SwfEdge edge, int fill0, int fill1, int line)
    {
        if (fill0 != fill1)
        {
            if (fill1 is > 0 && fill1 <= _fillEdges.Length)
            {
                _fillEdges[fill1 - 1].Add(edge);
            }
            if (fill0 is > 0 && fill0 <= _fillEdges.Length)
            {
                _fillEdges[fill0 - 1].Add(edge.Reversed);
            }
        }
        if (line is > 0 && line <= _lineEdges.Length)
        {
            _lineEdges[line - 1].Add(edge);
        }
    }

    /// <summary>Fills first, then strokes, as Flash draws a style set.</summary>
    public IEnumerable<SwfPath> Paths()
    {
        for (var i = 0; i < _fills.Count; i++)
        {
            if (_fillEdges[i].Count > 0)
            {
                yield return new SwfPath(SwfEdgeChains.Closed(_fillEdges[i]), _fills[i], NonZero: _nonZero);
            }
        }
        for (var i = 0; i < _lines.Count; i++)
        {
            if (_lineEdges[i].Count > 0)
            {
                yield return new SwfPath(SwfEdgeChains.Open(_lineEdges[i]), _lines[i].Paint, _lines[i].Width);
            }
        }
    }
}
