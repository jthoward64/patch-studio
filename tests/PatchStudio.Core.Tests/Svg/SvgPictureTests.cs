// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using System.Text;
using PatchStudio.Core;
using PatchStudio.Core.Assets;
using PatchStudio.Svg;
using Shouldly;

namespace PatchStudio.Core.Tests.Svg;

public sealed class SvgPictureTests
{
    private const string Red = "#ff0000ff";
    private const string Green = "#008000ff";
    private const string Black = "#000000ff";
    private const string Clear = "#00000000";

    [Theory]
    [InlineData("""<svg width="20" height="10"/>""", 128, 64)]
    [InlineData("""<svg viewBox="0 0 10 40"/>""", 32, 128)]
    [InlineData("""<svg width="1000" height="1"/>""", 128, 1)]
    public void ThePictureKeepsTheProportionsWithItsLongerSideAtTheSize(string svg, int width, int height)
    {
        var picture = Draw(svg);

        (picture.Width, picture.Height).ShouldBe((width, height));
        picture.Rgba.Length.ShouldBe(width * height * 4);
    }

    // a 4 by 4 image, read at the middle of its top left and bottom right quarters
    [Theory]
    [InlineData("""<rect width="2" height="2" fill="#f00"/>""", Red, Clear)]
    [InlineData("""<path d="M0 0h2v2H0z" fill="red"/>""", Red, Clear)]
    [InlineData("""<circle cx="1" cy="1" r="1" style="fill:red"/>""", Red, Clear)]
    [InlineData("""<ellipse cx="3" cy="3" rx="1" ry="1" fill="red"/>""", Clear, Red)]
    [InlineData("""<polygon points="0,0 2,0 2,2 0,2" fill="red"/>""", Red, Clear)]
    [InlineData("""<line x1="0" y1="1" x2="2" y2="1" stroke="red" stroke-width="2"/>""", Red, Clear)]
    [InlineData("""<polyline points="0,1 2,1" stroke="red" stroke-width="2"/>""", Red, Clear)]
    [InlineData("""<g transform="translate(2 2)"><rect width="2" height="2" fill="red"/></g>""", Clear, Red)]
    [InlineData("""<rect width="2" height="2" fill="red" opacity="0"/>""", "#ff000000", Clear)]
    [InlineData("""<rect width="4" height="4"/>""", Black, Black)]
    public void ShapesAreDrawnWhereAndInTheColourTheyAre(string shapes, string topLeft, string bottomRight) =>
        Corners(shapes).ShouldBe((Seen(topLeft), bottomRight));

    [Theory]
    [InlineData("""<text x="0" y="4" font-size="8" fill="red">MMMM</text>""")]
    [InlineData("""<defs><rect id="r" width="4" height="4" fill="red"/></defs><use href="#r"/>""")]
    public void WhatWheelerLeavesOutIsLeftOut(string shapes) => Corners(shapes).ShouldBe((Clear, Clear));

    [Fact]
    public void RulesOfAStyleElementDoNotColourAsWheelerReadsNone() =>
        Corners("""<style>.a{fill:red}</style><rect class="a" width="4" height="4"/>""").ShouldBe((Black, Black));

    [Fact]
    public void AStrokeIsOverItsFillWhateverThePaintOrderAsWheelerReadsNone() =>
        Corners("""<rect width="2" height="2" fill="red" stroke="green" stroke-width="4" paint-order="stroke"/>""").TopLeft.ShouldBe(Green);

    [Fact]
    public void AGradientOfOneColourIsThatColour() =>
        Corners("""<linearGradient id="g"><stop offset="0" stop-color="red"/></linearGradient><rect width="4" height="4" fill="url(#g)"/>""").ShouldBe((Red, Red));

    [Fact]
    public void TheBytesHandedInAreLeftAsTheyWere()
    {
        var svg = """<svg width="4" height="4"><rect width="4" height="4" fill="red"/></svg>"""u8.ToArray();
        var before = svg.ToArray();

        SvgPicture.Draw(svg);

        svg.ShouldBe(before);
    }

    [Theory]
    [InlineData("")]
    [InlineData("GIF89a")]
    [InlineData("<svg/>")]
    [InlineData("""<svg width="4" height="0"/>""")]
    public void WhatIsNoSvgWithASizeIsAProblem(string svg) => Fails(svg);

    [Theory]
    [InlineData("""<rect width="4" height="1e30"/>""")]
    [InlineData("""<path d="M0 0H1e12" stroke="red"/>""")]
    [InlineData("""<path d="M0 0H1200" stroke="red" stroke-dasharray=".0001"/>""")]
    public void WhatWouldTakeTooLongToDrawIsAProblemAtOnce(string shapes)
    {
        var time = Stopwatch.StartNew();

        Fails($"""<svg width="4" height="4">{shapes}</svg>""");

        time.Elapsed.ShouldBeLessThan(TimeSpan.FromSeconds(5));
    }

    private static void Fails(string svg) =>
        Should.Throw<ProblemException>(() => Draw(svg)).Problem.ShouldBe(new UnreadableFile(null, FileKind.Svg, FileFault.WrongFormat));

    private static SvgPicture Draw(string svg) => SvgPicture.Draw(Encoding.UTF8.GetBytes(svg));

    // a pixel nothing shows of has whatever colour
    private static string Seen(string colour) => colour.EndsWith("00", StringComparison.Ordinal) ? Clear : colour;

    private static (string TopLeft, string BottomRight) Corners(string shapes)
    {
        var picture = Draw($"""<svg width="4" height="4">{shapes}</svg>""");
        string At(int x, int y) => Seen($"#{Convert.ToHexStringLower(picture.Rgba.Span.Slice(((y * picture.Width) + x) * 4, 4))}");
        return (At(32, 32), At(96, 96));
    }
}
