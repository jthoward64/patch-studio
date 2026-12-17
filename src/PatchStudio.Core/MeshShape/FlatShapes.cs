// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Assets;

namespace PatchStudio.Core.MeshShape;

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

    /// <summary>The vertices, triangles and trees as the kernel reads them, made once so a device holding them need not be given them again.</summary>
    public FlatMesh Mesh => field ??= new(OneAtLeast(Positions), OneAtLeast(Triangles), OneAtLeast(Nodes), OneAtLeast(Order));

    /// <summary>No shapes.</summary>
    public static FlatShapes None { get; } = Of([]);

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

    private static T[] OneAtLeast<T>(T[] items)
        where T : struct => items.Length > 0 ? items : [default];
}

/// <summary>One mesh's arrays for the kernel; empty arrays hold one element, as a device buffer cannot be empty.</summary>
internal sealed record FlatMesh(Float3[] Positions, int[] Triangles, TraceNode[] Nodes, int[] Order);
