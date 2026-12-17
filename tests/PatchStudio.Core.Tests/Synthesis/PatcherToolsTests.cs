// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Synthesis;
using Shouldly;

namespace PatchStudio.Core.Tests.Synthesis;

public sealed class PatcherToolsTests
{
    [Theory]
    [InlineData("", null)]
    [InlineData("8.0.404 [/usr/share/dotnet/sdk]\n", "8.0.404")]
    [InlineData("10.0.100 [/usr/share/dotnet/sdk]\n9.0.300 [/usr/share/dotnet/sdk]\n", "10.0.100")]
    [InlineData("9.0.300 [C:\\Program Files\\dotnet\\sdk]\r\n11.0.100-rc.1.25451.107 [C:\\Program Files\\dotnet\\sdk]\r\n", "11.0.100")]
    public void TheNewestSdkListedIsTheOneFound(string listed, string? newest) => PatcherTools.Newest(listed)?.ToString().ShouldBe(newest);

    [Theory]
    [InlineData(null, false)]
    [InlineData("9.0.300", false)]
    [InlineData("10.0.100", true)]
    [InlineData("11.0.100", true)]
    public void OnlyAnSdkNewEnoughForPatchersBuildsThem(string? sdk, bool builds) => new PatcherTools(sdk is null ? null : Version.Parse(sdk), true, true).Builds.ShouldBe(builds);

    [Fact]
    public void TheSdkTheTestsWereBuiltWithIsFoundOnThePath() => PatcherTools.Find().Builds.ShouldBeTrue();
}
