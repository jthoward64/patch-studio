// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Assets;

namespace PatchStudio.Core.Coverage;

/// <summary>Shapes and their trees flattened into the arrays <see cref="TraceKernel"/> reads, indices counted from 0 within them.</summary>
internal sealed class FlatShapes
{
    private FlatShapes(Float3[] positions, int[] triangles, TraceNode[] nodes, int[] order, TraceShape[] shapes, int[] triangleBase) =>
        (Positions, Triangles, Nodes, Order, Shapes, TriangleBase) = (positions, triangles, nodes, order, shapes, triangleBase);

    public Float3[] Positions { get; }

    /// <summary>Three vertex indices for each triangle.</summary>
    public int[] Triangles { get; }

    public TraceNode[] Nodes { get; }

    public int[] Order { get; }

    public TraceShape[] Shapes { get; }

    /// <summary>For each shape, the number of its first triangle.</summary>
    public int[] TriangleBase { get; }

    public static FlatShapes Of(IReadOnlyList<(MeshPart Part, TriangleTree Tree)> shapes)
    {
        var (vertices, triangles, nodes) = (0, 0, 0);
        foreach (var (part, tree) in shapes)
        {
            (vertices, triangles, nodes) = (vertices + (part.Positions.Length / 3), triangles + (part.Indices.Length / 3), nodes + tree.Nodes.Count);
        }
        var flat = new FlatShapes(new Float3[vertices], new int[triangles * 3], new TraceNode[nodes], new int[triangles], new TraceShape[shapes.Count], new int[shapes.Count]);
        var (vertexBase, triangleBase, nodeBase) = (0, 0, 0);
        for (var s = 0; s < shapes.Count; s++)
        {
            var (part, tree) = shapes[s];
            flat.TriangleBase[s] = triangleBase;
            var positions = part.Positions.Span;
            for (var v = 0; v < positions.Length / 3; v++)
            {
                flat.Positions[vertexBase + v] = new Float3(positions[v * 3], positions[(v * 3) + 1], positions[(v * 3) + 2]);
            }
            var indices = part.Indices.Span;
            var count = indices.Length / 3;
            for (var i = 0; i < count * 3; i++)
            {
                flat.Triangles[(triangleBase * 3) + i] = vertexBase + (int)indices[i];
            }
            for (var n = 0; n < tree.Nodes.Count; n++)
            {
                var node = tree.Nodes[n];
                flat.Nodes[nodeBase + n] = new TraceNode
                {
                    Min = new Float3(node.Min.X, node.Min.Y, node.Min.Z),
                    Max = new Float3(node.Max.X, node.Max.Y, node.Max.Z),
                    Start = node.Count > 0 ? node.Start + triangleBase : 0,
                    Count = node.Count,
                    Right = node.Count > 0 ? -1 : node.Right + nodeBase,
                };
            }
            for (var t = 0; t < count; t++)
            {
                flat.Order[triangleBase + t] = tree.Order[t] + triangleBase;
            }
            flat.Shapes[s] = new TraceShape { Root = tree.Nodes.Count > 0 ? nodeBase : -1, Skin = part.Shape.Skin ? 1 : 0 };
            (vertexBase, triangleBase, nodeBase) = (vertexBase + (positions.Length / 3), triangleBase + count, nodeBase + tree.Nodes.Count);
        }
        return flat;
    }

    /// <summary>These shapes followed by another set's, the other's indices moved past these.</summary>
    public FlatShapes Then(FlatShapes next)
    {
        var (vertices, triangles, nodes) = (Positions.Length, Order.Length, Nodes.Length);
        var flat = new FlatShapes(
            [.. Positions, .. next.Positions],
            [.. Triangles, .. next.Triangles],
            [.. Nodes, .. next.Nodes],
            [.. Order, .. next.Order],
            [.. Shapes, .. next.Shapes],
            [.. TriangleBase, .. next.TriangleBase]);
        for (var i = Triangles.Length; i < flat.Triangles.Length; i++)
        {
            flat.Triangles[i] += vertices;
        }
        for (var i = nodes; i < flat.Nodes.Length; i++)
        {
            ref var node = ref flat.Nodes[i];
            node.Start = node.Count > 0 ? node.Start + triangles : 0;
            node.Right = node.Count > 0 ? -1 : node.Right + nodes;
        }
        for (var i = triangles; i < flat.Order.Length; i++)
        {
            flat.Order[i] += triangles;
        }
        for (var i = Shapes.Length; i < flat.Shapes.Length; i++)
        {
            flat.Shapes[i].Root = flat.Shapes[i].Root >= 0 ? flat.Shapes[i].Root + nodes : -1;
            flat.TriangleBase[i] += triangles;
        }
        return flat;
    }
}
