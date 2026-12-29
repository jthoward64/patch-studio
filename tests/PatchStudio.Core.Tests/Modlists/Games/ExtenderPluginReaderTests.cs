// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reflection.PortableExecutable;
using Mutagen.Bethesda;
using PatchStudio.Contract;
using PatchStudio.Core.Modlists.Games;
using Shouldly;

namespace PatchStudio.Core.Tests.Modlists.Games;

public sealed class ExtenderPluginReaderTests
{
    private static readonly DateTimeOffset Built = DateTimeOffset.FromUnixTimeSeconds(1_700_000_000);

    [Fact]
    public void ReadsEachExtendersVersionDataAtItsOwnOffsetsAndOnlyFromSixtyFourBitPluginsThatExportIt()
    {
        using var tree = new TempTree();
        File.WriteAllBytes(tree.Path("Skse.dll"), TestDll.Plugin("SKSE", TestDll.SkseData(5, 2, [new(1, 6, 640, 0), new(1, 6, 1170, 2)], new(2, 2, 6, 0), new(0, 10, 0, 0)), built: Built));
        File.WriteAllBytes(tree.Path("F4se.dll"), TestDll.Plugin("F4SE", TestDll.F4seData(4, 1, [new(1, 10, 163, 0)], null, reservedBreaking: 8)));
        File.WriteAllBytes(tree.Path("Query.dll"), TestDll.Plugin("SKSE", null, query: true));
        File.WriteAllBytes(tree.Path("Old.dll"), TestDll.Plugin("SKSE", TestDll.SkseData(1, 0, []), machine: Machine.I386));
        File.WriteAllBytes(tree.Path("Other.dll"), TestDll.Plugin("F4SE", TestDll.F4seData(1, 1, [])));
        tree.File("Text.dll", "not a program");

        var skse = Read(tree, "Skse.dll", GameRelease.SkyrimSE).ShouldNotBeNull();
        (skse.Name, skse.Machine, skse.Built, skse.HasQuery).ShouldBe(("Skse.dll", Machine.Amd64, Built, false));
        var data = skse.VersionData.ShouldNotBeNull();
        (data.Independence, data.ExtendedIndependence, data.MinimumExtender, data.ReservedBreaking).ShouldBe((5u, 2u, new Version(2, 2, 6, 0), 0u));
        data.Plugin.ShouldBe(new Version(0, 10, 0, 0));
        data.CompatibleVersions.ShouldBe([new(1, 6, 640, 0), new(1, 6, 1170, 2)]);
        var f4se = Read(tree, "F4se.dll", GameRelease.Fallout4).ShouldNotBeNull().VersionData.ShouldNotBeNull();
        (f4se.Independence, f4se.ExtendedIndependence, f4se.CompatibleVersions.ShouldHaveSingleItem(), f4se.MinimumExtender, f4se.ReservedBreaking)
            .ShouldBe((4u, 1u, new Version(1, 10, 163, 0), null, 8u));
        var query = Read(tree, "Query.dll", GameRelease.SkyrimSE).ShouldNotBeNull();
        (query.HasQuery, query.VersionData).ShouldBe((true, null));
        var old = Read(tree, "Old.dll", GameRelease.SkyrimSE).ShouldNotBeNull();
        (old.Machine, old.VersionData).ShouldBe((Machine.I386, null));
        Read(tree, "Other.dll", GameRelease.SkyrimSE).ShouldBeNull();
        Read(tree, "Text.dll", GameRelease.SkyrimSE).ShouldBeNull();
    }

    [Fact]
    public void TakesTheExtendersVersionFromItsLoaderOnlyWhenTheLoaderNumbersItAsTheExtenderDoes()
    {
        ExtenderLayout.Skse.LoaderVersion(new(0, 2, 2, 6)).ShouldBe(new Version(2, 2, 6, 0));
        ExtenderLayout.Skse.LoaderVersion(new(1, 0, 0, 0)).ShouldBeNull();
        ExtenderLayout.F4se.LoaderVersion(new(0, 7, 2, 0)).ShouldBe(new Version(0, 7, 2, 0));
        ExtenderLayout.F4se.LoaderVersion(new(1, 0, 0, 0)).ShouldBeNull();
    }

    private static ExtenderPlugin? Read(TempTree tree, string name, GameRelease release) =>
        ExtenderPluginReader.Read(tree.Path(name), SupportedGames.Extender(release)!, release == GameRelease.Fallout4 ? ExtenderLayout.F4se : ExtenderLayout.Skse);
}
