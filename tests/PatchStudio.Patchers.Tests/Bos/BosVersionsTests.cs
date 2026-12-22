// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;
using F4 = Mutagen.Bethesda.Fallout4;
using Sse = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Patchers.Tests.Bos;

/// <summary>The rules that differ between BOS's releases, each followed as the installed DLL's version has them (docs/rule-syntax/bos.md).</summary>
public sealed class BosVersionsTests
{
    private const string Fallout4Dll = "F4SE/Plugins/po3_BaseObjectSwapperF4.dll";
    private const string SkyrimDll = "SKSE/Plugins/po3_BaseObjectSwapper.dll";

    // the chair stands in the inn, in the town, which has the town keyword
    [Theory]
    [InlineData("1.1.0.0", "[Forms]\nChair|Bench\nChair|Stool\n", "Stool")]
    // 1.x tries the lines of the first condition met, all of them; 2.x tries only the last line whose conditions hold
    [InlineData("1.1.0.0", "[Forms|Town]\nChair|Bench\n[Forms|Inn]\nChair|Stool\n", "Bench")]
    [InlineData("2.2.0.0", "[Forms|Town]\nChair|Bench\n[Forms|Inn]\nChair|Stool\n", "Stool")]
    [InlineData("1.1.0.0", "[Forms|Town]\nChair|Stool\nChair|Town\n", "Stool")]
    [InlineData("2.2.0.0", "[Forms|Town]\nChair|Stool\nChair|Town\n", null)]
    // 1.x has no negation: the dash is part of a name nothing has
    [InlineData("1.1.0.0", "[Forms|-Elsewhere]\nChair|Bench\n", null)]
    [InlineData("2.2.0.0", "[Forms|-Elsewhere]\nChair|Bench\n", "Bench")]
    [InlineData("1.1.0.0", "[Forms]\nChair|List\n", "List")]
    public void Fallout4SwapsFollowTheInstalledRelease(string version, string config, string? target)
    {
        var (modlist, chair) = Fallout4(version, config);

        Swapped(modlist, chair).ShouldBe(target);
    }

    [Theory]
    [InlineData("1.1.0.0", "scaleA(3),flags(0x800)", 3, false)]
    [InlineData("2.2.0.0", "scaleA(3),flags(0x800)", 0.03, true)]
    public void Fallout4sFirstReleaseMultipliesEveryScaleAndReadsNoFlags(string version, string properties, double scale, bool disabled)
    {
        var (modlist, chair) = Fallout4(version, $"[Transforms]\nChair|{properties}\n");

        Changes(modlist, chair).ShouldBe(
            [new SetField(RecordField.Scale, scale), .. disabled ? new Change[] { new SetRecordFlag(RecordFlagKind.InitiallyDisabled, true) } : []], ignoreOrder: true);
    }

    [Fact]
    public void Fallout4sFirstReleaseReadsPropertiesSectionsAsReferenceSwaps()
    {
        var (first, chair) = Fallout4("1.1.0.0", "[Properties]\nChair|scale(2)\n");
        var (second, same) = Fallout4("2.2.0.0", "[Properties]\nChair|scale(2)\n");

        Changes(first, chair).ShouldBeEmpty();
        Changes(second, same).ShouldBe([new SetField(RecordField.Scale, 2)]);
    }

    [Theory]
    // 3.x tries a file's last line first, 4.x its first
    [InlineData("3.5.0.0", "[Forms]\nChair|Bench\nChair|Stool\n", "Stool")]
    [InlineData("4.0.0.0", "[Forms]\nChair|Bench\nChair|Stool\n", "Bench")]
    [InlineData("4.0.0.0", "[Forms|Inn+TownKeyword]\nChair|Bench\n", "Bench")]
    [InlineData("4.0.0.0", "[Forms|Inn+Elsewhere]\nChair|Bench\n", null)]
    [InlineData("4.0.0.0", "[Forms|Inn+-Town]\nChair|Bench\n", null)]
    [InlineData("4.0.0.0", "[Forms|Inn+Elsewhere,Inn+Town]\nChair|Bench\n", "Bench")]
    [InlineData("4.0.0.0", "[Forms| Inn , NONE]\nChair|Bench\n", "Bench")]
    [InlineData("3.5.0.0", "[Forms|*wnKey]\nChair|Bench\n", null)]
    [InlineData("4.0.0.0", "[Forms|*wnKEY]\nChair|Bench\n", "Bench")]
    [InlineData("4.0.0.0", "[Forms|-*wnKey]\nChair|Bench\n", null)]
    // an exact condition and a partial one must each pass
    [InlineData("4.0.0.0", "[Forms|Elsewhere,*wnKey]\nChair|Bench\n", null)]
    [InlineData("4.0.0.0", "[Forms|Places]\nChair|Bench\n", "Bench")]
    [InlineData("4.0.0.0", "[Forms|-Places]\nChair|Bench\n", null)]
    [InlineData("3.5.0.0", "[Forms|Places]\nChair|Bench\n", null)]
    public void SkyrimSwapsFollowTheInstalledRelease(string version, string config, string? target)
    {
        var (modlist, chair) = Skyrim(version, config);

        Swapped(modlist, chair).ShouldBe(target);
    }

    [Fact]
    public void SkyrimsFourthReleaseReadsOnlyItsOwnFolder()
    {
        var (modlist, chair) = Skyrim("3.5.0.0", "[Forms]\nChair|Bench\n");
        Swapped(modlist, chair).ShouldBe("Bench");

        modlist.Versions[SkyrimDll] = new Version(4, 0, 0, 0);
        Swapped(modlist, chair).ShouldBeNull();

        modlist.Files["BaseObjectSwapper/B_SWAP.ini"] = "[Forms]\nChair|Stool\n";
        Swapped(modlist, chair).ShouldBe("Stool");
    }

    [Fact]
    public void WhatIsWrittenForTheFourthSkyrimReleaseGoesWhereItReadsAndReadsBack()
    {
        var (modlist, chair) = Skyrim("4.0.0.0", "");
        Change[] changes = [new SetField(RecordField.Scale, 1.5), new SetRecordFlag(RecordFlagKind.InitiallyDisabled, true)];

        var (path, text) = Written(modlist, chair, changes);

        path.ShouldBe("BaseObjectSwapper/Out_SWAP.ini");
        Changes(Skyrim("4.0.0.0", text).Modlist, chair).ShouldBe(changes, ignoreOrder: true);
    }

    [Theory]
    [InlineData(1, 1.15)]
    [InlineData(0.7, 1.13)]
    [InlineData(2, 0.33)]
    public void WhatIsWrittenForFallout4sFirstReleaseMultipliesToTheScaleWantedAndLeavesFlagsOut(double own, double wanted)
    {
        var (modlist, chair) = Fallout4("1.1.0.0", "");
        chair.ShouldBeOfType<F4.PlacedObject>().Scale = (float)own;
        var writer = BuiltPatchers.Open("bos", modlist).Writers.ShouldHaveSingleItem();
        writer.CanExpress(new Edit(chair.FormKey, new SetRecordFlag(RecordFlagKind.InitiallyDisabled, true)), modlist.Context(chair)).ShouldBeFalse();

        var line = Written(modlist, chair, [new SetField(RecordField.Scale, wanted)]).Text.Split('\n').Single(l => l.Contains("scale(", StringComparison.Ordinal));

        // BOS multiplies the whole percent the reference holds and drops the fraction
        var factor = float.Parse(line[(line.IndexOf("scale(", StringComparison.Ordinal) + 6)..].TrimEnd().TrimEnd(')'), System.Globalization.CultureInfo.InvariantCulture);
        ((ushort)((ushort)Math.Round(own * 100) * factor)).ShouldBe((ushort)Math.Round(wanted * 100));
    }

    private static string? Swapped(TestModlist modlist, IMajorRecordGetter reference) =>
        Changes(modlist, reference).OfType<SetLink>().SingleOrDefault()?.Value is { } target ? modlist.EditorId(target) : null;

    private static Change[] Changes(TestModlist modlist, IMajorRecordGetter reference) =>
        [.. BuiltPatchers.Open("bos", modlist).RuntimeLayers.ShouldHaveSingleItem().ExpandDeclared(modlist.Context(reference)).Select(e => e.Change)];

    private static (string Path, string Text) Written(TestModlist modlist, IMajorRecordGetter reference, IReadOnlyList<Change> changes)
    {
        using var output = new TempTree();
        BuiltPatchers.Open("bos", modlist).Writers.ShouldHaveSingleItem().Write(new WriteRequest(
            [.. changes.Select(c => new Edit(reference.FormKey, c))], new Dictionary<FormKey, IRecordContext> { [reference.FormKey] = modlist.Context(reference) }, modlist,
            new FolderFiles(output.Root), "Out"));
        var file = Directory.EnumerateFiles(output.Root, "*", SearchOption.AllDirectories).ShouldHaveSingleItem();
        return (Path.GetRelativePath(output.Root, file).Replace('\\', '/'), File.ReadAllText(file));
    }

    private static (TestModlist Modlist, IMajorRecordGetter Chair) Fallout4(string version, string config)
    {
        var master = new F4.Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), F4.Fallout4Release.Fallout4);
        var chair = master.Furniture.AddNew("Chair");
        master.Furniture.AddNew("Bench");
        master.Furniture.AddNew("Stool");
        master.LeveledItems.AddNew("List");
        master.Locations.AddNew("Elsewhere");
        var cell = new F4.Cell(master.GetNextFormKey(), F4.Fallout4Release.Fallout4) { EditorID = "Inn", Flags = F4.Cell.Flag.IsInteriorCell };
        cell.Location.SetTo(master.Locations.AddNew("Town"));
        master.Cells.Records.Add(new F4.CellBlock
        {
            GroupType = F4.GroupTypeEnum.InteriorCellBlock,
            SubBlocks = [new F4.CellSubBlock { GroupType = F4.GroupTypeEnum.InteriorCellSubBlock, Cells = [cell] }],
        });
        var placed = new F4.PlacedObject(master.GetNextFormKey(), F4.Fallout4Release.Fallout4) { Base = new FormLinkNullable<F4.IPlaceableObjectGetter>(chair.FormKey) };
        cell.Temporary.Add(placed);
        return (Installed(new TestModlist(GameRelease.Fallout4, master), Fallout4Dll, version, "A_SWAP.ini", config), placed);
    }

    private static (TestModlist Modlist, IMajorRecordGetter Chair) Skyrim(string version, string config)
    {
        var master = new Sse.SkyrimMod(ModKey.FromFileName("Skyrim.esm"), Sse.SkyrimRelease.SkyrimSE);
        var chair = master.Furniture.AddNew("Chair");
        master.Furniture.AddNew("Bench");
        master.Furniture.AddNew("Stool");
        var elsewhere = master.Locations.AddNew("Elsewhere");
        var town = master.Locations.AddNew("Town");
        town.Keywords = [master.Keywords.AddNew("TownKeyword").ToLinkGetter<Sse.IKeywordGetter>()];
        // the town is in a list held by the list named
        var inner = master.FormLists.AddNew("InnerPlaces");
        inner.Items.Add(town);
        var places = master.FormLists.AddNew("Places");
        places.Items.Add(elsewhere);
        places.Items.Add(inner);
        var cell = new Sse.Cell(master.GetNextFormKey(), Sse.SkyrimRelease.SkyrimSE) { EditorID = "Inn", Flags = Sse.Cell.Flag.IsInteriorCell };
        cell.Location.SetTo(town);
        master.Cells.Records.Add(new Sse.CellBlock
        {
            GroupType = Sse.GroupTypeEnum.InteriorCellBlock,
            SubBlocks = [new Sse.CellSubBlock { GroupType = Sse.GroupTypeEnum.InteriorCellSubBlock, Cells = [cell] }],
        });
        var placed = new Sse.PlacedObject(master.GetNextFormKey(), Sse.SkyrimRelease.SkyrimSE) { Base = new FormLinkNullable<Sse.IPlaceableObjectGetter>(chair.FormKey) };
        cell.Temporary.Add(placed);
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);
        modlist.Binary[PatchStudio.Patchers.Kit.Po3Tweaks.Path] = [];
        return (Installed(modlist, SkyrimDll, version, version == "4.0.0.0" ? "BaseObjectSwapper/A_SWAP.ini" : "A_SWAP.ini", config), placed);
    }

    private static TestModlist Installed(TestModlist modlist, string dll, string version, string path, string config)
    {
        modlist.Versions[dll] = Version.Parse(version);
        modlist.Files[path] = config;
        return modlist;
    }
}
