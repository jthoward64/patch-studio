// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Shouldly;

namespace PatchStudio.Tests.Views;

public sealed class ThirdPartyNoticesTests
{
    // the app's own build output, which the build writes the notices into; the test's is laid out the same way under its own project
    private static string Notices()
    {
        var target = new DirectoryInfo(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar));
        return File.ReadAllText(Path.Combine(Repo.Root(), "src", "PatchStudio.App", "bin", target.Parent!.Name, target.Name, "THIRD-PARTY-NOTICES.txt"));
    }

    [Fact]
    public void TheNoticesNameEveryPackageThatShipsAtItsVersion()
    {
        var lines = Notices().Split('\n').ToHashSet();

        ShippedPackages.Versions().Select(p => $"{p.Key} {p.Value}").Where(p => !lines.Contains(p)).ShouldBeEmpty();
    }

    [Fact]
    public void EveryUpstreamTextKeptForAPackageWithoutItsOwnIsInTheNotices()
    {
        var notices = Notices();

        Directory.GetFiles(Path.Combine(Repo.Root(), "build", "notices"), "*.txt")
            .Where(f => !notices.Contains(File.ReadAllText(f).Trim(), StringComparison.Ordinal))
            .Select(Path.GetFileName)
            .ShouldBeEmpty("kept but unused; a package now carries its own text, or no longer ships");
    }
}
