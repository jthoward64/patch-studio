// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.MeshShape;
using Shouldly;

namespace PatchStudio.Core.Tests.MeshShape;

public sealed class HeldSceneTests
{
    private static readonly FlatMesh Body = FlatShapes.Of([]).Mesh;

    [Fact]
    public void TheSameGeometryAndBodyAreUploadedOnce()
    {
        var (held, uploads) = (new HeldScene(), new Uploads());
        var armor = Geometry();

        held.For(armor, uploads.Body, uploads.Rest);
        held.For(armor, uploads.Body, uploads.Rest);
        held.For(Geometry(), uploads.Body, uploads.Rest);

        (uploads.Bodies, uploads.Rests).ShouldBe((1, 2));
    }

    [Fact]
    public void ABodyHeldBeforeAnUploadThatFailedIsUploadedAgain()
    {
        var (held, uploads) = (new HeldScene(), new Uploads());
        var first = FlatShapes.Of([]).Mesh;
        held.For(Geometry(first), uploads.Body, uploads.Rest);

        // the failed upload may have freed or overwritten the first body's buffers
        uploads.Failing = true;
        Should.Throw<InvalidOperationException>(() => held.For(Geometry(), uploads.Body, uploads.Rest));
        uploads.Failing = false;
        held.For(Geometry(first), uploads.Body, uploads.Rest);

        (uploads.Bodies, uploads.Rests).ShouldBe((3, 2));
        uploads.LastBody.ShouldBeSameAs(first);
    }

    [Fact]
    public void GeometryWhoseUploadFailedIsUploadedAgainOverTheBodyAlreadyThere()
    {
        var (held, uploads) = (new HeldScene(), new Uploads());
        var armor = Geometry();
        held.For(Geometry(), uploads.Body, uploads.Rest);

        uploads.RestFailing = true;
        Should.Throw<InvalidOperationException>(() => held.For(armor, uploads.Body, uploads.Rest));
        uploads.RestFailing = false;
        held.For(armor, uploads.Body, uploads.Rest);

        (uploads.Bodies, uploads.Rests).ShouldBe((1, 3));
        uploads.LastGeometry.ShouldBeSameAs(armor);
    }

    private static TraceGeometry Geometry(FlatMesh? body = null) => new(FlatShapes.Of([]).Mesh, body ?? Body, 0, [default], [0]);

    // counts every upload asked for, failing when told to
    private sealed class Uploads
    {
        public int Bodies { get; private set; }

        public int Rests { get; private set; }

        public bool Failing { get; set; }

        public bool RestFailing { get; set; }

        public FlatMesh? LastBody { get; private set; }

        public TraceGeometry? LastGeometry { get; private set; }

        public TraceMesh Body(FlatMesh mesh)
        {
            (Bodies, LastBody) = (Bodies + 1, mesh);
            return Failing ? throw new InvalidOperationException("device out of memory") : default;
        }

        public TraceScene Rest(TraceGeometry geometry, TraceMesh body)
        {
            (Rests, LastGeometry) = (Rests + 1, geometry);
            return RestFailing ? throw new InvalidOperationException("device out of memory") : new TraceScene { Body = body };
        }
    }
}
