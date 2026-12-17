// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using ILGPU;
using ILGPU.Runtime;
using ILGPU.Runtime.CPU;
using ILGPU.Runtime.Cuda;
using ILGPU.Runtime.OpenCL;

namespace PatchStudio.Core.MeshShape;

/// <summary>
/// Runs <see cref="TraceKernel"/> on the best device there is: an NVIDIA GPU through CUDA, another GPU through OpenCL, or
/// the processor. <c>PATCHSTUDIO_TRACE</c> set to <c>cuda</c>, <c>opencl</c> or <c>cpu</c> picks one.
/// </summary>
internal static class Tracer
{
    private static readonly Lazy<Device> Shared = new(() => Open(Environment.GetEnvironmentVariable("PATCHSTUDIO_TRACE")));

    /// <summary>The device rays are cast on.</summary>
    public static string Name => Shared.Value.Accelerator.Name;

    /// <summary>Casts every ray against the scene.</summary>
    public static TraceHit[] Cast(TraceGeometry geometry, TraceRay[] rays) => Shared.Value.Cast(geometry, rays);

    /// <summary>Opens a device by name, or the best there is when none is named.</summary>
    /// <param name="kind"><c>cuda</c>, <c>opencl</c>, <c>cpu</c>, or null.</param>
    internal static Device Open(string? kind)
    {
        AcceleratorType[] wanted = kind?.ToUpperInvariant() switch
        {
            "CUDA" => [AcceleratorType.Cuda],
            "OPENCL" => [AcceleratorType.OpenCL],
            "CPU" => [AcceleratorType.CPU],
            _ => [AcceleratorType.Cuda, AcceleratorType.OpenCL, AcceleratorType.CPU],
        };
        // each kind probed only when those before it have no device: Mesa's rusticl OpenCL, finding no driver for a GPU, closes its file descriptor twice
        return wanted.Select(Open).FirstOrDefault(d => d is not null) ?? throw new InvalidOperationException($"No {kind} device to cast rays on");
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "CA2000", Justification = "The device owns the context for the process's life")]
    private static Device? Open(AcceleratorType type)
    {
        var context = Context.Create(b => _ = type switch
        {
            AcceleratorType.Cuda => b.Cuda(),
            AcceleratorType.OpenCL => b.OpenCL(),
            _ => b.CPU(),
        });
        try
        {
            if (context.Devices.FirstOrDefault(d => d.AcceleratorType == type) is { } device)
            {
                return new Device(context, device.CreateAccelerator(context));
            }
        }
        catch
        {
            context.Dispose();
            throw;
        }
        context.Dispose();
        return null;
    }

    /// <summary>An accelerator and the kernel loaded on it, with a stream and buffers for each thread that casts.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001", Justification = "A device lives for the process's life")]
    internal sealed class Device(Context context, Accelerator accelerator)
    {
        private readonly Action<AcceleratorStream, Index1D, TraceScene, ArrayView<TraceRay>, ArrayView<TraceHit>> _kernel =
            accelerator.LoadAutoGroupedKernel<Index1D, TraceScene, ArrayView<TraceRay>, ArrayView<TraceHit>>(TraceKernel.Cast);

        // one per thread, so casts from different threads overlap on the device
        private readonly ThreadLocal<Worker> _workers = new(() => new Worker(accelerator));

        // owned for the process's life, with the accelerator
        public Context Context { get; } = context;

        public Accelerator Accelerator { get; } = accelerator;

        public TraceHit[] Cast(TraceGeometry geometry, TraceRay[] rays)
        {
            if (rays.Length == 0)
            {
                return [];
            }
            Accelerator.Bind();
            var worker = _workers.Value!;
            var scene = worker.Held.For(
                geometry,
                body => worker.BodyBuffers.Upload(worker.Stream, body),
                (held, body) => new TraceScene
                {
                    Own = worker.OwnBuffers.Upload(worker.Stream, held.Own),
                    Body = body,
                    BodyBase = held.BodyBase,
                    Shapes = worker.Shapes.Upload(worker.Stream, held.Shapes),
                    Masks = worker.Masks.Upload(worker.Stream, held.Masks),
                });
            var hits = worker.Hits.Room(rays.Length);
            _kernel(worker.Stream, rays.Length, scene, worker.Rays.Upload(worker.Stream, rays), hits);
            var result = new TraceHit[rays.Length];
            hits.CopyToCPU(worker.Stream, result);
            worker.Stream.Synchronize();
            return result;
        }
    }

    // a thread's stream, and buffers that grow to the largest cast it has made and are reused
    private sealed class Worker(Accelerator accelerator)
    {
        public AcceleratorStream Stream { get; } = accelerator.CreateStream();

        public HeldScene Held { get; } = new();

        public MeshBuffers OwnBuffers { get; } = new(accelerator);

        public MeshBuffers BodyBuffers { get; } = new(accelerator);

        public Buffer<TraceShape> Shapes { get; } = new(accelerator);

        public Buffer<byte> Masks { get; } = new(accelerator);

        public Buffer<TraceRay> Rays { get; } = new(accelerator);

        public Buffer<TraceHit> Hits { get; } = new(accelerator);

        public sealed class MeshBuffers(Accelerator accelerator)
        {
            private readonly Buffer<Float3> _positions = new(accelerator);
            private readonly Buffer<int> _triangles = new(accelerator);
            private readonly Buffer<TraceNode> _nodes = new(accelerator);
            private readonly Buffer<int> _order = new(accelerator);

            public TraceMesh Upload(AcceleratorStream stream, FlatMesh mesh) => new()
            {
                Positions = _positions.Upload(stream, mesh.Positions),
                Triangles = _triangles.Upload(stream, mesh.Triangles),
                Nodes = _nodes.Upload(stream, mesh.Nodes),
                Order = _order.Upload(stream, mesh.Order),
            };
        }

        public sealed class Buffer<T>(Accelerator accelerator)
            where T : unmanaged
        {
            private MemoryBuffer1D<T, Stride1D.Dense>? _memory;

            // a view of at least this many elements, the memory grown when it is too small
            public ArrayView<T> Room(int length)
            {
                if (_memory is null || _memory.Length < length)
                {
                    _memory?.Dispose();
                    _memory = accelerator.Allocate1D<T>(Math.Max(length, (_memory?.Length ?? 0) * 2));
                }
                return _memory.View.SubView(0, length);
            }

            public ArrayView<T> Upload(AcceleratorStream stream, T[] data)
            {
                var view = Room(data.Length);
                view.CopyFromCPU(stream, data);
                return view;
            }
        }
    }
}

/// <summary>A scene flattened into the arrays the kernel reads: the armor's mesh, the body's, where the body's triangles start, every shape and each triangle's sides.</summary>
/// <remarks>Empty arrays hold one element, as a device buffer cannot be empty.</remarks>
internal sealed record TraceGeometry(FlatMesh Own, FlatMesh Body, int BodyBase, TraceShape[] Shapes, byte[] Masks);
