// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Runtime.CompilerServices;
using ILGPU;

// ILGPU builds the code that launches the kernel in an assembly of its own, which must see the kernel's types
[assembly: InternalsVisibleTo(Context.RuntimeAssemblyName)]

namespace PatchStudio.Core.MeshShape;

// plain structs and arithmetic only: the kernel is compiled for the GPU, where System.Numerics' intrinsics are not available

internal struct Float3(float x, float y, float z)
{
    public float X = x;
    public float Y = y;
    public float Z = z;

    public readonly float this[int axis] => axis == 0 ? X : axis == 1 ? Y : Z;

    public static Float3 operator -(Float3 a, Float3 b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);

    public static Float3 operator +(Float3 a, Float3 b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);

    public static Float3 operator *(Float3 a, float s) => new(a.X * s, a.Y * s, a.Z * s);

    public static float Dot(Float3 a, Float3 b) => (a.X * b.X) + (a.Y * b.Y) + (a.Z * b.Z);

    public static Float3 Cross(Float3 a, Float3 b) => new((a.Y * b.Z) - (a.Z * b.Y), (a.Z * b.X) - (a.X * b.Z), (a.X * b.Y) - (a.Y * b.X));
}

/// <summary>A tree node: a leaf when <see cref="Count"/> is above 0, its triangles at <see cref="Start"/> in the order array; else its right child, the left being the next node.</summary>
internal struct TraceNode
{
    public Float3 Min;
    public Float3 Max;
    public int Start;
    public int Count;
    public int Right;
}

/// <summary>A shape: its tree's root node, or -1 when it has none, and whether it is skin.</summary>
internal struct TraceShape
{
    public int Root;
    public int Skin;
    public int Body;
}

/// <summary>A ray, and the other-side mask bit it passes through, or -1; passing only beyond <see cref="Beyond"/> times x more than 1, when not 0.</summary>
/// <remarks>At <see cref="Min"/> itself, only triangles after <see cref="After"/> are met, -1 meeting all.</remarks>
internal struct TraceRay
{
    public Float3 Origin;
    public Float3 Direction;
    public float Min;
    public float Max;
    public int Side;
    public float Beyond;
    public int After;
}

/// <summary>What a ray met: the shape, or -1, and the triangle's first index; the skin crossing and the exit, or -1.</summary>
internal struct TraceHit
{
    public int Shape;
    public int Triangle;
    public float Distance;
    public float U;
    public float V;
    public float Skin;
    public float Exit;
}

/// <summary>The geometry a batch of rays is cast against, flattened for the kernel.</summary>
// one mesh's vertices, triangles and trees; a node's triangles and the order index into its own mesh
internal struct TraceMesh
{
    public ArrayView<Float3> Positions;
    public ArrayView<int> Triangles;
    public ArrayView<TraceNode> Nodes;
    public ArrayView<int> Order;
}

// the armor's shapes in one mesh and the naked body's in another, numbered as one: the body's triangles after the armor's
internal struct TraceScene
{
    public TraceMesh Own;
    public TraceMesh Body;
    public int BodyBase;
    public ArrayView<TraceShape> Shapes;
    public ArrayView<byte> Masks;
}

/// <summary>Casts one ray per thread: the nearest cloth, where it crosses the skin, and where it leaves the cloth met.</summary>
internal static class TraceKernel
{
    // nearer than this is the same surface met twice, as at a seam; further, another layer
    public const float MinThickness = 0.02f;
    public const float MaxThickness = 15;

    private const int StackSize = 64;

    public static void Cast(Index1D thread, TraceScene scene, ArrayView<TraceRay> rays, ArrayView<TraceHit> hits)
    {
        var ray = rays[thread];
        var stack = LocalMemory.Allocate<int>(StackSize);
        var hit = new TraceHit { Shape = -1, Triangle = -1, Distance = -1, Skin = -1, Exit = -1 };
        var limit = ray.Max;
        for (var s = 0; s < scene.Shapes.IntLength; s++)
        {
            var shape = scene.Shapes[s];
            if (shape.Skin != 0 || shape.Root < 0)
            {
                continue;
            }
            var mesh = MeshOf(scene, shape);
            var top = 0;
            stack[top++] = shape.Root;
            while (top > 0)
            {
                var index = stack[--top];
                var node = mesh.Nodes[index];
                if (!Meets(ray.Origin, ray.Direction, limit, node.Min, node.Max))
                {
                    continue;
                }
                if (node.Count > 0)
                {
                    for (var i = node.Start; i < node.Start + node.Count; i++)
                    {
                        var own = mesh.Order[i];
                        var t = own + BaseOf(scene, shape);
                        // of surfaces at the same distance, the first triangle
                        if (Intersect(mesh, ray, own, out var distance, out var u, out var v) && Nearer(ray.Min, ray.After, distance, t) && Nearer(distance, t, limit, hit.Triangle) && !PassedThrough(scene, ray, t, distance))
                        {
                            limit = distance;
                            hit.Shape = s;
                            hit.Triangle = t;
                            hit.Distance = distance;
                            hit.U = u;
                            hit.V = v;
                        }
                    }
                    continue;
                }
                if (top + 2 <= StackSize)
                {
                    stack[top++] = node.Right;
                    stack[top++] = index + 1;
                }
            }
        }
        hit.Skin = SkinCrossing(scene, ray, stack);
        if (hit.Shape >= 0)
        {
            hit.Exit = Exit(scene, ray, hit.Shape, hit.Distance, stack);
        }
        hits[thread] = hit;
    }

    private static float SkinCrossing(TraceScene scene, TraceRay ray, ArrayView<int> stack)
    {
        var nearest = -1f;
        var limit = ray.Max;
        for (var s = 0; s < scene.Shapes.IntLength; s++)
        {
            var shape = scene.Shapes[s];
            if (shape.Skin == 0 || shape.Root < 0)
            {
                continue;
            }
            var mesh = MeshOf(scene, shape);
            var top = 0;
            stack[top++] = shape.Root;
            while (top > 0)
            {
                var index = stack[--top];
                var node = mesh.Nodes[index];
                if (!Meets(ray.Origin, ray.Direction, limit, node.Min, node.Max))
                {
                    continue;
                }
                if (node.Count > 0)
                {
                    for (var i = node.Start; i < node.Start + node.Count; i++)
                    {
                        if (Intersect(mesh, ray, mesh.Order[i], out var distance, out _, out _) && distance >= 0 && distance <= limit)
                        {
                            limit = distance;
                            nearest = distance;
                        }
                    }
                    continue;
                }
                if (top + 2 <= StackSize)
                {
                    stack[top++] = node.Right;
                    stack[top++] = index + 1;
                }
            }
        }
        return nearest;
    }

    private static float Exit(TraceScene scene, TraceRay ray, int shape, float met, ArrayView<int> stack)
    {
        var exit = -1f;
        var limit = met + MaxThickness;
        var mesh = MeshOf(scene, scene.Shapes[shape]);
        var top = 0;
        stack[top++] = scene.Shapes[shape].Root;
        while (top > 0)
        {
            var index = stack[--top];
            var node = mesh.Nodes[index];
            if (!Meets(ray.Origin, ray.Direction, limit, node.Min, node.Max))
            {
                continue;
            }
            if (node.Count > 0)
            {
                for (var i = node.Start; i < node.Start + node.Count; i++)
                {
                    if (Intersect(mesh, ray, mesh.Order[i], out var distance, out _, out _) && distance > met + MinThickness && distance <= limit)
                    {
                        limit = distance;
                        exit = distance;
                    }
                }
                continue;
            }
            if (top + 2 <= StackSize)
            {
                stack[top++] = node.Right;
                stack[top++] = index + 1;
            }
        }
        return exit;
    }

    private static TraceMesh MeshOf(TraceScene scene, TraceShape shape) => shape.Body != 0 ? scene.Body : scene.Own;

    private static int BaseOf(TraceScene scene, TraceShape shape) => shape.Body != 0 ? scene.BodyBase : 0;

    // whether a comes before b: nearer, or as near and an earlier triangle; b's triangle -1 when none is met yet
    private static bool Nearer(float aDistance, int aTriangle, float bDistance, int bTriangle) =>
        aDistance < bDistance || (aDistance == bDistance && (bTriangle < 0 || aTriangle < bTriangle));

    private static bool PassedThrough(TraceScene scene, TraceRay ray, int triangle, float distance)
    {
        if (ray.Side < 0 || (scene.Masks[triangle] & (1 << ray.Side)) == 0)
        {
            return false;
        }
        return ray.Beyond == 0 || (ray.Origin.X + (ray.Direction.X * distance)) * ray.Beyond > 1;
    }

    // slab test against a node's box, within the ray's range
    private static bool Meets(Float3 origin, Float3 direction, float limit, Float3 min, Float3 max)
    {
        var near = 0f;
        var far = limit;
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
            near = MathF.Max(near, MathF.Min(t1, t2));
            far = MathF.Min(far, MathF.Max(t1, t2));
            if (near > far)
            {
                return false;
            }
        }
        return true;
    }

    // Möller-Trumbore, both faces
    private static bool Intersect(TraceMesh mesh, TraceRay ray, int triangle, out float distance, out float u, out float v)
    {
        (distance, u, v) = (0, 0, 0);
        var a = mesh.Positions[mesh.Triangles[triangle * 3]];
        var ab = mesh.Positions[mesh.Triangles[(triangle * 3) + 1]] - a;
        var ac = mesh.Positions[mesh.Triangles[(triangle * 3) + 2]] - a;
        var p = Float3.Cross(ray.Direction, ac);
        var det = Float3.Dot(ab, p);
        if (MathF.Abs(det) < 1e-9f)
        {
            return false;
        }
        var inverse = 1 / det;
        var s = ray.Origin - a;
        u = Float3.Dot(s, p) * inverse;
        if (u is < 0 or > 1)
        {
            return false;
        }
        var q = Float3.Cross(s, ab);
        v = Float3.Dot(ray.Direction, q) * inverse;
        if (v < 0 || u + v > 1)
        {
            return false;
        }
        distance = Float3.Dot(ac, q) * inverse;
        return distance > 0;
    }
}
