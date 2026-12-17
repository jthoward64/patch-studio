// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;

namespace PatchStudio.Core.MeshShape;

/// <summary>A bounding volume hierarchy over a shape's triangles, so a ray is tested only against those whose boxes it passes through; <see cref="TraceKernel"/> walks it.</summary>
public sealed class TriangleTree
{
    private const int LeafSize = 8;
    private readonly List<Node> _nodes;
    private readonly int[] _triangles;

    /// <param name="positions">The shape's vertex positions, three floats each.</param>
    /// <param name="indices">Its triangles, three vertex indices each.</param>
    public TriangleTree(ReadOnlySpan<float> positions, ReadOnlySpan<uint> indices)
    {
        var count = indices.Length / 3;
        // leaves hold at least four triangles, so this many nodes at most
        _nodes = [with((count / 2) + 1)];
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
            Build(0, count, mins, maxes, centres, new float[count]);
        }
    }

    /// <summary>The nodes, the root first; a node's left child is the node after it.</summary>
    internal IReadOnlyList<Node> Nodes => _nodes;

    /// <summary>The triangles' numbers in the order leaves hold them.</summary>
    internal IReadOnlyList<int> Order => _triangles;

    // a node's left child is the node after it
    // keys is scratch space, one float per triangle, for sorting a range by its centres
    private int Build(int start, int count, Vector3[] mins, Vector3[] maxes, Vector3[] centres, float[] keys)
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
        for (var i = start; i < start + count; i++)
        {
            keys[i] = centres[_triangles[i]][axis];
        }
        var half = count / 2;
        Select(keys, start, start + count - 1, start + half);
        Build(start, half, mins, maxes, centres, keys);
        var right = Build(start + half, count - half, mins, maxes, centres, keys);
        _nodes[index] = new Node(min, max, 0, 0, right);
        return index;
    }

    // the triangle whose key ranks nth moved there, those with keys no larger before it and no smaller after: the split a full
    // sort would give, in linear time; a range that keeps splitting badly is sorted instead
    private void Select(float[] keys, int left, int right, int nth)
    {
        for (var tries = (2 * BitOperations.Log2((uint)(right - left + 1))) + 4; right > left; tries--)
        {
            if (tries == 0)
            {
                Array.Sort(keys, _triangles, left, right - left + 1);
                return;
            }
            var mid = left + ((right - left) / 2);
            var pivot = Median(keys[left], keys[mid], keys[right]);
            var (i, j) = (left, right);
            while (i <= j)
            {
                while (keys[i] < pivot)
                {
                    i++;
                }
                while (keys[j] > pivot)
                {
                    j--;
                }
                if (i <= j)
                {
                    (keys[i], keys[j]) = (keys[j], keys[i]);
                    (_triangles[i], _triangles[j]) = (_triangles[j], _triangles[i]);
                    i++;
                    j--;
                }
            }
            if (nth <= j)
            {
                right = j;
            }
            else if (nth >= i)
            {
                left = i;
            }
            else
            {
                return;
            }
        }
    }

    private static float Median(float a, float b, float c) => Math.Max(Math.Min(a, b), Math.Min(Math.Max(a, b), c));

    private static Vector3 Vertex(ReadOnlySpan<float> positions, uint index) => new(positions[(int)index * 3], positions[((int)index * 3) + 1], positions[((int)index * 3) + 2]);

    /// <summary>A leaf when it holds triangles; otherwise its right child, the left being the next node.</summary>
    internal readonly record struct Node(Vector3 Min, Vector3 Max, int Start, int Count, int Right);
}
