// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;

namespace PatchStudio.Core.Coverage;

/// <summary>A bounding volume hierarchy over a shape's triangles, so a ray is tested only against those whose boxes it passes through.</summary>
public sealed class TriangleTree
{
    private const int LeafSize = 8;
    private readonly List<Node> _nodes = [];
    private readonly int[] _triangles;

    /// <param name="positions">The shape's vertex positions, three floats each.</param>
    /// <param name="indices">Its triangles, three vertex indices each.</param>
    public TriangleTree(ReadOnlySpan<float> positions, ReadOnlySpan<uint> indices)
    {
        var count = indices.Length / 3;
        _triangles = [.. Enumerable.Range(0, count)];
        var (mins, maxes, centres) = (new Vector3[count], new Vector3[count], new Vector3[count]);
        for (var t = 0; t < count; t++)
        {
            var (a, b, c) = (Vertex(positions, indices[t * 3]), Vertex(positions, indices[(t * 3) + 1]), Vertex(positions, indices[(t * 3) + 2]));
            (mins[t], maxes[t]) = (Vector3.Min(a, Vector3.Min(b, c)), Vector3.Max(a, Vector3.Max(b, c)));
            centres[t] = (a + b + c) / 3;
        }
        if (count > 0)
        {
            Build(0, count, mins, maxes, centres);
        }
    }

    /// <summary>Hands the visitor each triangle whose box the ray meets before the limit, nearest boxes not guaranteed first.</summary>
    /// <param name="origin">Where the ray starts.</param>
    /// <param name="direction">Its direction.</param>
    /// <param name="limit">How far along it to look.</param>
    /// <param name="visit">Given a triangle's number, its first index over three, and the limit; returns the limit from then on.</param>
    public void Visit(Vector3 origin, Vector3 direction, float limit, Func<int, float, float> visit)
    {
        if (_nodes.Count == 0)
        {
            return;
        }
        var stack = new Stack<int>([0]);
        while (stack.TryPop(out var index))
        {
            var node = _nodes[index];
            if (!Meets(origin, direction, limit, node.Min, node.Max))
            {
                continue;
            }
            if (node.Count > 0)
            {
                for (var i = node.Start; i < node.Start + node.Count; i++)
                {
                    limit = visit(_triangles[i], limit);
                }
                continue;
            }
            stack.Push(node.Right);
            stack.Push(index + 1);
        }
    }

    // a node's left child is the node after it
    private int Build(int start, int count, Vector3[] mins, Vector3[] maxes, Vector3[] centres)
    {
        var (min, max, low, high) = (new Vector3(float.MaxValue), new Vector3(float.MinValue), new Vector3(float.MaxValue), new Vector3(float.MinValue));
        for (var i = start; i < start + count; i++)
        {
            var t = _triangles[i];
            (min, max) = (Vector3.Min(min, mins[t]), Vector3.Max(max, maxes[t]));
            (low, high) = (Vector3.Min(low, centres[t]), Vector3.Max(high, centres[t]));
        }
        var index = _nodes.Count;
        _nodes.Add(new Node(min, max, start, count, -1));
        if (count <= LeafSize)
        {
            return index;
        }
        var spread = high - low;
        var axis = spread.X >= spread.Y && spread.X >= spread.Z ? 0 : spread.Y >= spread.Z ? 1 : 2;
        Array.Sort(_triangles, start, count, Comparer<int>.Create((a, b) => centres[a][axis].CompareTo(centres[b][axis])));
        var half = count / 2;
        Build(start, half, mins, maxes, centres);
        var right = Build(start + half, count - half, mins, maxes, centres);
        _nodes[index] = new Node(min, max, 0, 0, right);
        return index;
    }

    private static bool Meets(Vector3 origin, Vector3 direction, float limit, Vector3 min, Vector3 max)
    {
        var (near, far) = (0f, limit);
        for (var axis = 0; axis < 3; axis++)
        {
            var (o, d, lo, hi) = (origin[axis], direction[axis], min[axis], max[axis]);
            if (MathF.Abs(d) < 1e-9f)
            {
                if (o < lo || o > hi)
                {
                    return false;
                }
                continue;
            }
            var (t1, t2) = ((lo - o) / d, (hi - o) / d);
            (near, far) = (MathF.Max(near, MathF.Min(t1, t2)), MathF.Min(far, MathF.Max(t1, t2)));
            if (near > far)
            {
                return false;
            }
        }
        return true;
    }

    private static Vector3 Vertex(ReadOnlySpan<float> positions, uint index) => new(positions[(int)index * 3], positions[((int)index * 3) + 1], positions[((int)index * 3) + 2]);

    // a leaf when it holds triangles; otherwise its right child, the left being the next node
    private readonly record struct Node(Vector3 Min, Vector3 Max, int Start, int Count, int Right);
}
