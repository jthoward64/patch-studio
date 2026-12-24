// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Synthesis;
using PatchStudio.Tools;
using Shouldly;

namespace PatchStudio.Core.Tests.Synthesis;

public sealed class PatcherBuildTests : IDisposable
{
    private readonly TempTree _tree = new();

    public void Dispose() => _tree.Dispose();

    [Fact]
    public void ABuildThatStoppedAfterItsAssemblyWasThereIsMadeAgain()
    {
        _tree.File("source/P.csproj", $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup><TargetFramework>net8.0</TargetFramework></PropertyGroup>
              <Target Name="Late" AfterTargets="Build"><Error Text="too late" Condition="!Exists('{_tree.Path("ready")}')" /></Target>
            </Project>
            """);
        _tree.File("source/P.cs", "public static class P;");

        Should.Throw<PatcherBuildException>(Build).Output.ShouldContain("too late");
        Directory.EnumerateFiles(_tree.Path("builds"), "P.dll", SearchOption.AllDirectories).ShouldContain(f => Path.GetFileName(Path.GetDirectoryName(f)) == "out");
        Should.Throw<PatcherBuildException>(Build);

        _tree.File("ready");
        var built = Build();
        File.Exists(built).ShouldBeTrue();
        File.Delete(_tree.Path("ready"));
        Build().ShouldBe(built);
    }

    [Fact]
    public void AProjectOutsideTheSourceIsNotBuilt()
    {
        _tree.File("source/P.cs");
        var outside = _tree.File("other/O.csproj", """<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net8.0</TargetFramework></PropertyGroup></Project>""");

        foreach (var project in new[] { outside, "../other/O.csproj" })
        {
            Should.Throw<PatcherBuildException>(() => PatcherBuild.Build(_tree.Path("source"), project, _tree.Path("builds"), cancel: TestContext.Current.CancellationToken))
                .Failure.ShouldBe(ToolFailure.BuildFailed);
        }
        Directory.Exists(_tree.Path("builds")).ShouldBeFalse();
    }

    private string Build() => PatcherBuild.Build(_tree.Path("source"), "P.csproj", _tree.Path("builds"), cancel: TestContext.Current.CancellationToken);
}
