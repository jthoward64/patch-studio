// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Shouldly;

namespace PatchStudio.Tests.Views;

public sealed partial class ThirdPartyNoticesTests
{
    // the app's own build output, which the build writes the notices into; the test's is laid out the same way under its own project
    private static string Shipped(string file)
    {
        var target = new DirectoryInfo(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar));
        return File.ReadAllText(Path.Combine(Repo.Root(), "src", "PatchStudio.App", "bin", target.Parent!.Name, target.Name, file));
    }

    private static string Notices() => Shipped("THIRD-PARTY-NOTICES.txt");

    [Fact]
    public void TheAppShipsItsOwnLicence() => Shipped("LICENSE").ShouldBe(File.ReadAllText(Path.Combine(Repo.Root(), "LICENSE")));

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
    public void ThePandoraNoticeNamesTheCommitItsPackageWasBuiltFrom()
    {
        var root = Repo.Root();
        using var package = ZipFile.OpenRead(Directory.GetFiles(Path.Combine(root, "build", "flatpak", "vendor"), "Pandora.Library.*.nupkg").Single());
        using var spec = package.Entries.Single(e => e.Name == "Pandora.Library.nuspec").Open();
        var commit = XDocument.Load(spec).Descendants().Single(e => e.Name.LocalName == "repository").Attribute("commit")!.Value;

        File.ReadAllText(Path.Combine(root, "build", "notices", "Pandora.Library.txt")).ShouldContain($"at {commit}");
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

    // of what is under lib/, gli/ is there for GLM, whose licence is under LICENSES/ as BodySlide's source does not hold it; nifly and BodySlide are under the app's own licence
    [Fact]
    public void TheNoticesHoldTheLicencesOfWhatIsCompiledIntoTheBodySlideLibrary()
    {
        var root = Repo.Root();
        var build = File.ReadAllText(Path.Combine(root, "src", "PatchStudio.BodySlide.Native", "CMakeLists.txt"));
        var notices = Lines(Notices());

        BodySlidePartRegex().Matches(build).Select(m => m.Groups[1].Value).Distinct().ShouldBe(["nifly", "TinyXML-2", "gli"], ignoreOrder: true);
        SubmoduleRegex().Matches(build).Select(m => m.Groups[1].Value).Distinct().ShouldBe(["BodySlide", "wxWidgets"], ignoreOrder: true);

        var tinyXml = Lines(File.ReadAllText(Path.Combine(root, "external", "BodySlide", "lib", "TinyXML-2", "tinyxml2.h")));
        notices.ShouldContain(tinyXml[(tinyXml.IndexOf("/*", StringComparison.Ordinal) + 2)..tinyXml.IndexOf("*/", StringComparison.Ordinal)].Trim());
        foreach (var text in new[] { "licence.txt", "lgpl.txt" })
        {
            notices.ShouldContain(Lines(File.ReadAllText(Path.Combine(root, "external", "wxWidgets", "docs", text))).Trim());
        }
        notices.ShouldContain("OpenGL Mathematics (GLM)\n\nCopyright (c) 2005 - G-Truc Creation\n\nPermission is hereby granted");
    }

    [Fact]
    public void TheNoticesHoldTheLicencesOfWhatIsCompiledIntoTheSvgLibrary()
    {
        var root = Repo.Root();
        var notices = Lines(Notices());

        SubmoduleRegex().Matches(File.ReadAllText(Path.Combine(root, "src", "PatchStudio.Svg.Native", "CMakeLists.txt"))).Select(m => m.Groups[1].Value).Distinct().ShouldBe(["nanosvg"]);
        foreach (var header in Directory.GetFiles(Path.Combine(root, "external", "nanosvg", "src"), "*.h"))
        {
            var text = Lines(File.ReadAllText(header));
            var licence = text[(text.IndexOf("/*\n", StringComparison.Ordinal) + 3)..text.IndexOf("\n */", StringComparison.Ordinal)];
            notices.ShouldContain(string.Join('\n', licence.Split('\n').Select(l => l.TrimStart(' ', '*'))).Trim(), customMessage: header);
        }
    }

    // lz4 and zlib come with PGPatcher's; nifly and lodlite are under the app's own licence
    [Fact]
    public void TheNoticesHoldTheLicencesOfWhatIsCompiledIntoTheFallout4LodLibrary()
    {
        var root = Repo.Root();
        var source = Path.Combine(root, "external", "EasyLODF4");
        var notices = Lines(Notices());

        SubmoduleRegex().Matches(File.ReadAllText(Path.Combine(root, "src", "PatchStudio.Lod.Fallout4.Native", "CMakeLists.txt"))).Select(m => m.Groups[1].Value).Distinct().ShouldBe(["EasyLODF4", "nifly"], ignoreOrder: true);
        var optimizer = Lines(File.ReadAllText(Path.Combine(source, "third_party", "meshoptimizer", "LICENSE.md")));
        notices.ShouldContain(optimizer[optimizer.IndexOf("Copyright", StringComparison.Ordinal)..].Trim());
        var decoder = Lines(File.ReadAllText(Path.Combine(source, "third_party", "bcdec", "bcdec.h")));
        var from = decoder.IndexOf("Copyright (c) 2022 Sergii Kudlai", StringComparison.Ordinal);
        notices.ShouldContain(decoder[from..decoder.IndexOf("----", from, StringComparison.Ordinal)].Trim());
    }

    // lz4, zlib, DirectXTex and JSON for Modern C++ come with PGPatcher's; nifly is under the app's own licence
    [Fact]
    public void TheNoticesHoldTheLicencesOfWhatIsCompiledIntoTheSkyrimLodLibraryAndOfDxvkBesideIt()
    {
        var root = Repo.Root();
        var external = Path.Combine(root, "external");
        var notices = Lines(Notices());

        Directory.GetDirectories(Path.Combine(external, "lodlite", "third_party")).Select(Path.GetFileName).ShouldBe(["directxtex", "meshoptimizer", "xatlas"], ignoreOrder: true);
        Directory.GetDirectories(Path.Combine(external, "dxvk", "subprojects")).Select(Path.GetFileName).ShouldBe(["dxbc-spirv", "libdisplay-info"], ignoreOrder: true);
        foreach (var text in (string[])["lodlite/third_party/xatlas/LICENSE", "lodlite/third_party/meshoptimizer/LICENSE.md", "dxvk/LICENSE", "dxvk/subprojects/dxbc-spirv/LICENSE", "dxvk/subprojects/libdisplay-info/LICENSE"])
        {
            var licence = Lines(File.ReadAllText(Path.Combine(external, text)));
            notices.ShouldContain(licence[licence.IndexOf("Copyright", StringComparison.Ordinal)..].Trim(), customMessage: text);
        }
    }

    private static string Lines(string text) => text.ReplaceLineEndings("\n");

    [Fact]
    public void TheNoticesHoldTheCratesCompiledIntoPrevisibineAtTheirLockedVersions()
    {
        var crates = File.ReadAllText(Path.Combine(Repo.Root(), "build", "notices", "crates", "previsibine crates.txt"));
        var locked = LockedCrates().Select(c => $"{c.Name} {c.Version}").ToHashSet();
        var named = CratesRegex().Matches(crates).SelectMany(m => m.Groups[1].Value.Split(", ")).ToList();

        named.ShouldContain("nifly-sys 0.2.0");
        named.Where(c => !locked.Contains(c))
            .ShouldBeEmpty("the notices are stale; run build/flatpak/generate-cargo-sources.py");
        Notices().ShouldContain(crates.Trim());
    }

    [Fact]
    public void TheFlatpaksCrateSourcesAreThoseOfPrevisibinesLock()
    {
        using var sources = JsonDocument.Parse(File.ReadAllText(Path.Combine(Repo.Root(), "build", "flatpak", "cargo-sources.json")));
        var archives = sources.RootElement.EnumerateArray().Where(s => s.GetProperty("type").GetString() == "archive")
            .Select(s => $"{s.GetProperty("dest").GetString()} {s.GetProperty("sha256").GetString()}");

        archives.Order(StringComparer.Ordinal).ShouldBe(
            LockedCrates().Where(c => c.Checksum is not null).Select(c => $"cargo/vendor/{c.Name}-{c.Version} {c.Checksum}").Order(StringComparer.Ordinal),
            "the crate sources are stale; run build/flatpak/generate-cargo-sources.py");
    }

    private static IEnumerable<(string Name, string Version, string? Checksum)> LockedCrates() =>
        File.ReadAllText(Path.Combine(Repo.Root(), "external", "previsibine-generator", "Cargo.lock")).Split("[[package]]").Skip(1).Select(p =>
        (LockFieldRegex("name").Match(p).Groups[1].Value, LockFieldRegex("version").Match(p).Groups[1].Value, LockFieldRegex("checksum").Match(p) is { Success: true } m ? m.Groups[1].Value : null));

    private static Regex LockFieldRegex(string field) => new($"^{field} = \"([^\"]+)\"$", RegexOptions.Multiline);

    // a licence's heading in the crate notices, naming the crates under it
    [GeneratedRegex("^.+, for (.+)\\n-{80}$", RegexOptions.Multiline)]
    private static partial Regex CratesRegex();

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

    [GeneratedRegex(@"\$\{BODYSLIDE\}/lib/([\w-]+)")]
    private static partial Regex BodySlidePartRegex();

    [GeneratedRegex(@"/external/(\w+)\)")]
    private static partial Regex SubmoduleRegex();

    // the opening words of each licence the shipped packages come under
    [GeneratedRegex(
        "Permission is hereby granted|Permission is granted to anyone to use this software|GNU GENERAL PUBLIC LICENSE|Apache License|Redistribution and use in source and binary forms|Microsoft Public License|University of Illinois/NCSA|Public Domain",
        RegexOptions.IgnoreCase)]
    private static partial Regex LicenceRegex();
}
