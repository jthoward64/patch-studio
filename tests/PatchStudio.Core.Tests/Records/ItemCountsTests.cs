// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Records;

public sealed class ItemCountsTests
{
    private static readonly ModKey Base = ModKey.FromFileName("Base.esm");
    private static readonly ModKey Patch = ModKey.FromFileName("Patch.esp");

    [Fact]
    public void APatcherIsToldHowOftenAnItemIsPlacedAndHowManyQuestsPointAtItByTheirWinningRecords()
    {
        using var tree = new TempTree();
        var (gem, note, plain, data) = Modlist(tree);
        var modlist = new InputRecorder(new ProjectSession(data, Project.Of([]), tree.Path("project"), []).Modlist);

        (modlist.TimesPlaced(gem), modlist.TimesPlaced(note)).ShouldBe((2, 0));
        (modlist.QuestsPointingAt(gem), modlist.QuestsPointingAt(note), modlist.QuestsPointingAt(plain)).ShouldBe((1, 1, 0));
        modlist.Types.ShouldBe(["Quest"]);
    }

    // Base.esm: a gem placed twice in an inn, a quest whose alias is one of them, one whose script names the note and one whose
    // script names the plain item; Patch.esp carries the first quest unchanged and the last without its script
    private static (FormKey Gem, FormKey Note, FormKey Plain, GameData Data) Modlist(TempTree tree)
    {
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(Base, SkyrimRelease.SkyrimSE);
        var gem = master.MiscItems.AddNew("Gem");
        var note = master.MiscItems.AddNew("Note");
        var plain = master.MiscItems.AddNew("Plain");
        var inn = new Cell(master.GetNextFormKey(), SkyrimRelease.SkyrimSE) { EditorID = "Inn", Flags = Cell.Flag.IsInteriorCell };
        var placed = new PlacedObject(master.GetNextFormKey(), SkyrimRelease.SkyrimSE) { Base = new FormLinkNullable<IPlaceableObjectGetter>(gem.FormKey) };
        inn.Temporary.AddRange([placed, new PlacedObject(master.GetNextFormKey(), SkyrimRelease.SkyrimSE) { Base = new FormLinkNullable<IPlaceableObjectGetter>(gem.FormKey) }]);
        master.Cells.Records.Add(new CellBlock
        {
            BlockNumber = 0,
            GroupType = GroupTypeEnum.InteriorCellBlock,
            SubBlocks = [new CellSubBlock { BlockNumber = 0, GroupType = GroupTypeEnum.InteriorCellSubBlock, Cells = [inn] }],
        });
        var find = master.Quests.AddNew("FindGem");
        find.Aliases.Add(new QuestAlias { ID = 0, Name = "Gem", ForcedReference = new FormLinkNullable<IPlacedGetter>(placed.FormKey) });
        Names(master.Quests.AddNew("ReadNote"), note.FormKey);
        var old = master.Quests.AddNew("OldPlain");
        Names(old, plain.FormKey);
        Write(tree, master, $"{mods}/Base/Base.esm");
        var patch = new SkyrimMod(Patch, SkyrimRelease.SkyrimSE);
        patch.Quests.GetOrAddAsOverride(find);
        patch.Quests.GetOrAddAsOverride(old).VirtualMachineAdapter = null;
        Write(tree, patch, $"{mods}/Patch/Patch.esp");
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n*Patch.esp\n");
        return (gem.FormKey, note.FormKey, plain.FormKey, GameData.Load(TestAmethyst.Profile(tree, "+Patch\n+Base\n")));
    }

    private static void Names(Quest quest, FormKey item) =>
        quest.VirtualMachineAdapter = new QuestAdapter
        {
            Scripts = [new ScriptEntry { Name = "Holder", Properties = [new ScriptObjectProperty { Name = "Item", Object = new FormLink<ISkyrimMajorRecordGetter>(item) }] }],
        };

    private static void Write(TempTree tree, SkyrimMod mod, string path)
    {
        tree.Dir(Path.GetDirectoryName(path)!);
        mod.WriteToBinary(tree.Path(path));
    }
}
