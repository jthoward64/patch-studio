// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests;

public sealed class BosEndToEndTests
{
    [Fact]
    public async Task AnInstalledSwapShowsAsAPlacedReferencesBaseInGame()
    {
        using var tree = new TempTree();
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var chair = master.Furniture.AddNew("Chair");
        var bench = master.Furniture.AddNew("Bench");
        var inn = new Cell(master.GetNextFormKey(), SkyrimRelease.SkyrimSE) { EditorID = "Inn", Flags = Cell.Flag.IsInteriorCell };
        var placed = new PlacedObject(master.GetNextFormKey(), SkyrimRelease.SkyrimSE) { Base = new FormLinkNullable<IPlaceableObjectGetter>(chair.FormKey) };
        inn.Temporary.Add(placed);
        master.Cells.Records.Add(new CellBlock
        {
            GroupType = GroupTypeEnum.InteriorCellBlock,
            SubBlocks = [new CellSubBlock { GroupType = GroupTypeEnum.InteriorCellSubBlock, Cells = [inn] }],
        });
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        tree.File($"{mods}/Rules/A_SWAP.ini", "[Forms]\nChair|Bench\n");
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        var session = new ProjectSession(GameData.Load(TestAmethyst.Profile(tree, "+Rules\n+Base\n")), new Project(Guid.Empty, []), BuiltPatchers.All);

        var reference = (await session.ReferencesOf([chair.FormKey])).ShouldHaveSingleItem();
        var context = session.Contexts(session.Records.PlacedKinds.Single(k => k.Name == reference.Kind), [reference.Summary]).ShouldHaveSingleItem();

        session.Baseline(context).Select(e => e.Edit.Change).ShouldBe([new SetLink(RecordLink.BaseObject, bench.FormKey)]);
    }
}
