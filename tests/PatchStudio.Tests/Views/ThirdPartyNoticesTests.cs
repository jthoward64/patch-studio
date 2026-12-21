// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;
using System.Text.RegularExpressions;
using Shouldly;

namespace PatchStudio.Tests.Views;

public sealed partial class ThirdPartyNoticesTests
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

        ShippedPackages.All().Select(p => $"{p.Name} {p.Version}").Where(p => !lines.Contains(p)).ShouldBeEmpty();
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

    [Fact]
    public void EveryLicenceOfCodePortedIntoTheSourceIsInTheNoticesUnderItsIdentifier()
    {
        var notices = Notices();

        Directory.GetFiles(Path.Combine(Repo.Root(), "LICENSES"), "*.txt")
            .Where(f => !notices.Contains($"{Path.GetFileNameWithoutExtension(f)}\n{new string('=', 80)}\n\n{File.ReadAllText(f).Trim()}", StringComparison.Ordinal))
            .Select(Path.GetFileName)
            .ShouldBeEmpty();
    }

    [Fact]
    public void TheNoticesHoldTheLicenceOfPgPatcherAndOfAllCompiledIntoIt()
    {
        var notices = Notices();
        var texts = Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "pgpatcher", "licenses"), "*.txt");

        texts.Length.ShouldBeGreaterThan(15);
        texts.Where(f => !notices.Contains($"{Path.GetFileNameWithoutExtension(f)}\n{new string('=', 80)}\n\n{File.ReadAllText(f).Trim()}", StringComparison.Ordinal))
            .Select(Path.GetFileName)
            .ShouldBeEmpty();
    }

    [Fact]
    public void EveryPackagesTextHoldsALicenceNotJustNotices()
    {
        // the blocks between the rules alternate: the packages, then their text
        var blocks = Notices().Split(new string('=', 80));
        var texts = blocks.Skip(2).Where((_, i) => i % 2 == 0).ToList();

        texts.Count.ShouldBeGreaterThan(30);
        texts.Select((text, i) => (Packages: blocks[1 + (2 * i)].Trim(), Text: text))
            .Where(b => !LicenceRegex().IsMatch(b.Text))
            .Select(b => b.Packages)
            .ShouldBeEmpty();
    }

    [Fact]
    public void EveryTextKeptUpstreamIsUtf8AndTheNoticesHaveNoCharacterLostOnTheWay()
    {
        var strict = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

        Directory.GetFiles(Path.Combine(Repo.Root(), "build", "notices"), "*.txt")
            .Where(f => !Decodes(strict, File.ReadAllBytes(f)))
            .Select(Path.GetFileName)
            .ShouldBeEmpty();
        Notices().ShouldNotContain('�');
    }

    private static bool Decodes(Encoding encoding, byte[] bytes)
    {
        try
        {
            encoding.GetString(bytes);
            return true;
        }
        catch (DecoderFallbackException)
        {
            return false;
        }
    }

    // the opening words of each licence the shipped packages come under
    [GeneratedRegex(
        "Permission is hereby granted|Permission is granted to anyone to use this software|GNU GENERAL PUBLIC LICENSE|Apache License|Redistribution and use in source and binary forms|Microsoft Public License|University of Illinois/NCSA|Public Domain",
        RegexOptions.IgnoreCase)]
    private static partial Regex LicenceRegex();
}
