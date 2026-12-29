// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Shouldly;

namespace PatchStudio.Tests;

/// <summary>Over this test's own output, which holds what a package does.</summary>
public sealed class SelfCheckTests : IDisposable
{
    private readonly TempTree _tree = new();

    public void Dispose() => _tree.Dispose();

    [Fact]
    public void EveryPatcherLoadsAndEveryProgramBesideTheAppStarts()
    {
        Assert.SkipUnless(Mounting.Works, Mounting.Missing);

        var (exit, told) = Run(Path.Combine(AppContext.BaseDirectory, "patchers"));

        told.ShouldBe(["ok      Patchers", "ok      BodySlide", "ok      Pandora", "ok      PGPatcher", "ok      EasyLODF4 and lodlite", "ok      SVG icons", "ok      Mounted folder", "ok      Windows tools"]);
        exit.ShouldBe(0);
    }

    [Fact]
    public void APatcherWithoutItsAssemblyFailsItByName()
    {
        _tree.Dir("patchers/Gone");

        var (exit, told) = Run(_tree.Path("patchers"));

        told[0].ShouldStartWith("FAILED  Patchers: Gone: ");
        exit.ShouldBe(1);
    }

    [Fact]
    public void APackageWithoutPatchersFailsIt()
    {
        var (exit, told) = Run(_tree.Path("none"));

        told[0].ShouldStartWith("FAILED  Patchers: none in ");
        exit.ShouldBe(1);
    }

    private static (int Exit, string[] Told) Run(string patchers)
    {
        using var told = new StringWriter();
        var exit = SelfCheck.Run(patchers, told);
        return (exit, told.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries));
    }
}
