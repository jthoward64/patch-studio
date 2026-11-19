// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Compression;
using System.Numerics;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Assets.Swf;
using Shouldly;
using static PatchStudio.Core.Tests.Assets.Swf.TestSwf;

namespace PatchStudio.Core.Tests.Assets.Swf;

public sealed class SwfMovieTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DrawsALabelledFramesShapesWhereTheyArePlaced(bool compressed)
    {
        var movie = Read(Movie(compressed, Square(1, 200, Solid(255, 0, 0)), Place(1, 1, translateX: 100, translateY: 40), Label("icon"), ShowFrame()));

        var path = movie.Frame("ICON").ShouldNotBeNull().ShouldHaveSingleItem();

        path.Paint.ShouldBe(new SolidPaint(new SwfColor(255, 0, 0, 255)));
        path.StrokeWidth.ShouldBeNull();
        var contour = path.Contours.ShouldHaveSingleItem();
        contour.Start.ShouldBe(new Vector2(5, 2));
        contour.Segments.Select(s => s.To).ShouldBe([new(15, 2), new(15, 12), new(5, 12), new(5, 2)]);
        movie.Labels.ShouldBe(["icon"]);
    }

    [Fact]
    public void AFillOnTheRightOfItsEdgesRunsTheOtherWay()
    {
        var movie = Read(Movie(false, Square(1, 200, Solid(0, 0, 255), fill0: true), Place(1, 1), Label("a"), ShowFrame()));

        var contour = movie.Frame("a")!.ShouldHaveSingleItem().Contours.ShouldHaveSingleItem();

        contour.Start.ShouldBe(new Vector2(10, 0));
        contour.Segments.Select(s => s.To).ShouldBe([Vector2.Zero, new(0, 10), new(10, 10), new(10, 0)]);
    }

    [Fact]
    public void ALaterFrameShowsTheDisplayListAsTheFramesBeforeLeftIt()
    {
        var movie = Read(Movie(
            false,
            Square(1, 200, Solid(255, 0, 0)),
            Square(2, 200, Solid(0, 255, 0)),
            Place(1, 1),
            Label("red"),
            ShowFrame(),
            Remove(1),
            Place(2, 2),
            Label("green"),
            ShowFrame()));

        movie.Frame("red")!.ShouldHaveSingleItem().Paint.ShouldBe(new SolidPaint(new SwfColor(255, 0, 0, 255)));
        movie.Frame("green")!.ShouldHaveSingleItem().Paint.ShouldBe(new SolidPaint(new SwfColor(0, 255, 0, 255)));
        movie.Frame("blue").ShouldBeNull();
    }

    [Fact]
    public void ASpritesPlacementAndColourApplyToWhatItHolds()
    {
        var movie = Read(Movie(
            false,
            Square(1, 200, Solid(200, 100, 50)),
            Sprite(2, Place(1, 1, translateX: 20), ShowFrame()),
            Place(1, 2, translateX: 200, scale: 2, color: (128, 256, 256, 256)),
            Label("a"),
            ShowFrame()));

        var path = movie.Frame("a", new SwfColorTransform(256, 256, 256, 128, 0, 0, 0, 0))!.ShouldHaveSingleItem();

        path.Paint.ShouldBe(new SolidPaint(new SwfColor(100, 100, 50, 127)));
        path.Contours[0].Start.ShouldBe(new Vector2(12, 0));
        path.Contours[0].Segments[0].To.ShouldBe(new Vector2(32, 0));
    }

    [Fact]
    public void AnRgbTintReplacesColoursAndKeepsAlpha()
    {
        var movie = Read(Movie(false, Square(1, 200, Solid(255, 255, 255, 200)), Place(1, 1), Label("a"), ShowFrame()));

        movie.Frame("a", SwfColorTransform.Rgb(0x3366CC))!.ShouldHaveSingleItem().Paint.ShouldBe(new SolidPaint(new SwfColor(0x33, 0x66, 0xCC, 200)));
    }

    [Fact]
    public void StrokesScaleWithTheirPlacement()
    {
        var movie = Read(Movie(false, Square(1, 200, Solid(0, 0, 0), line: (40, [9, 8, 7, 255])), Place(1, 1, scale: 3), Label("a"), ShowFrame()));

        var paths = movie.Frame("a")!;

        paths.Count.ShouldBe(2);
        paths[1].StrokeWidth.ShouldNotBeNull().ShouldBe(6, 0.001f);
        paths[1].Paint.ShouldBe(new SolidPaint(new SwfColor(9, 8, 7, 255)));
        paths[1].Contours.ShouldHaveSingleItem().Segments.Count.ShouldBe(4);
    }

    [Fact]
    public void MasksAreNotDrawn()
    {
        var movie = Read(Movie(false, Square(1, 200, Solid(0, 0, 0)), Square(2, 200, Solid(255, 255, 255)), Place(1, 1, clipDepth: 2), Place(2, 2), Label("a"), ShowFrame()));

        movie.Frame("a")!.ShouldHaveSingleItem().Paint.ShouldBe(new SolidPaint(new SwfColor(255, 255, 255, 255)));
    }

    [Fact]
    public void BitmapFillsCarryTheirPixelsPremultipliedAndWhereTheyLand()
    {
        // one pixel, ARGB premultiplied: half-transparent red
        var bitmap = Tag(36, w => w.U16(5).U8(5).U16(1).U16(1).Bytes(Zlib([128, 128, 0, 0])));
        var movie = Read(Movie(
            false,
            bitmap,
            Square(1, 200, w => w.U8(0x41).U16(5).Matrix(0, 0, scale: 20)),
            Place(1, 1, translateX: 40),
            Label("a"),
            ShowFrame()));

        var paint = movie.Frame("a")!.ShouldHaveSingleItem().Paint.ShouldBeOfType<BitmapPaint>();

        var pixels = paint.Bitmap.ShouldBeOfType<SwfPixels>();
        (pixels.Width, pixels.Height).ShouldBe((1, 1));
        pixels.Bgra.ToArray().ShouldBe([0, 0, 128, 128]);
        Vector2.Transform(Vector2.One, paint.Transform).ShouldBe(new Vector2(3, 1));
        (paint.Repeat, paint.Smooth).ShouldBe((false, true));
    }

    [Fact]
    public void AnExportedClassDrawsItsCharacterAtTheOrigin()
    {
        var movie = Read(Movie(false, Square(1, 200, Solid(255, 0, 0)), Sprite(2, Place(1, 1, translateX: 20), ShowFrame()), SymbolClass((2, "m_Icon"))));

        var path = movie.Symbol("m_Icon").ShouldNotBeNull().ShouldHaveSingleItem();

        path.Contours.ShouldHaveSingleItem().Start.ShouldBe(new Vector2(1, 0));
        movie.Classes.ShouldBe(["m_Icon"]);
        movie.Symbol("m_icon").ShouldBeNull();
        movie.Symbol("m_Other").ShouldBeNull();
    }

    [Fact]
    public void ChildColoursReplaceEachDirectChildsOwnInDepthOrder()
    {
        var movie = Read(Movie(
            false,
            Square(1, 200, Solid(255, 255, 255)),
            Sprite(2, Place(1, 1, color: (128, 256, 256, 256)), Place(2, 1, color: (256, 128, 256, 256)), ShowFrame()),
            SymbolClass((2, "m_Icon"))));

        var paths = movie.Symbol("m_Icon", [new SwfColorTransform(0, 256, 256, 256, 0, 0, 0, 0)])!;

        paths.Select(p => p.Paint).ShouldBe([new SolidPaint(new SwfColor(0, 255, 255, 255)), new SolidPaint(new SwfColor(255, 127, 255, 255))]);
        (movie.ChildCount("m_Icon"), movie.ChildCount("m_Other")).ShouldBe((2, null));
    }

    [Fact]
    public void AMultiplyTintScalesEachChannelOverItsFullValue() =>
        SwfColorTransform.Multiply(0xFF8000).Apply(new SwfColor(200, 200, 200, 255)).ShouldBe(new SwfColor(200, 100, 0, 255));

    [Fact]
    public void ATagRunningPastItsSpriteEndsTheSprite()
    {
        // a placement, then a header claiming 59 bytes where two are left
        var broken = Tag(39, w => w.U16(2).U16(1).Bytes([.. Place(1, 1), 0xBB, 0xD3, 0, 0]));
        var movie = Read(Movie(false, Square(1, 200, Solid(255, 0, 0)), broken, SymbolClass((2, "m_Icon")), Place(1, 1), Label("a"), ShowFrame()));

        movie.Symbol("m_Icon")!.ShouldHaveSingleItem();
        movie.Frame("a")!.ShouldHaveSingleItem();
    }

    [Fact]
    public void RefusesWhatIsNotASwf()
    {
        Should.Throw<ProblemException>(() => Read("GIF89a"u8.ToArray())).Problem.ShouldBe(new UnreadableFile(null, FileKind.Swf, FileFault.WrongFormat));
        Should.Throw<ProblemException>(() => Read([.. "ZWS"u8, 10, 0, 0, 0, 0])).Problem.ShouldBe(new UnreadableFile(null, FileKind.Swf, FileFault.LzmaCompressed));
    }

    private static SwfMovie Read(byte[] swf)
    {
        using var stream = new MemoryStream(swf);
        return SwfMovie.Read(stream);
    }

    private static byte[] Zlib(byte[] data)
    {
        using var output = new MemoryStream();
        using (var zlib = new ZLibStream(output, CompressionLevel.Optimal, leaveOpen: true))
        {
            zlib.Write(data);
        }
        return output.ToArray();
    }
}
