// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Buffers.Binary;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Import;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Records;
using Shouldly;

namespace PatchStudio.Core.Tests.Import;

public sealed class UnreadableImportTests
{
    private const uint Marked = 0x5EED5EED;

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ARecordWhoseObjectTemplateMutagenCannotReadIsLeftOutAndTheRestImported(bool inTheImportedPlugin)
    {
        using var tree = new TempTree();
        var master = new Fallout4Mod(ModKey.FromFileName("Base.esm"), Fallout4Release.Fallout4);
        var suit = master.Armors.AddNew("Jumpsuit");
        suit.Name = "Jumpsuit";
        suit.ObjectTemplates = [new ObjectTemplate<Armor.Property> { Properties = [new ObjectModIntProperty<Armor.Property> { Value = Marked }] }];
        var hat = master.Armors.AddNew("Hat");
        hat.Name = "Hat";
        var mine = new Fallout4Mod(ModKey.FromFileName("Mine.esp"), Fallout4Release.Fallout4);
        mine.Armors.GetOrAddAsOverride(suit).Name = "Suit";
        mine.Armors.GetOrAddAsOverride(hat).Name = "Cap";
        tree.Dir("game/Data");
        foreach (var mod in new[] { master, mine })
        {
            var path = tree.Path($"game/Data/{mod.ModKey.FileName}");
            mod.WriteToBinary(path);
            if (mod == master || inTheImportedPlugin)
            {
                UnknownPropertyType(path);
            }
        }
        tree.File("plugins.txt", "*Base.esm\n*Mine.esp\n");
        var data = GameData.Load(DataSource.FromGameData(GameRelease.Fallout4, tree.Path("game"), tree.Path("plugins.txt")));

        var result = EspImporter.Import(new RecordResolver(data, RecordKinds.For(GameRelease.Fallout4)), mine.ModKey, Project.Of([]));

        result.Actions.ShouldBe([new AddRule(new Edit(hat.FormKey, new SetName("Cap")))]);
        result.Unreadable.ShouldBe([new UnreadableRecord(suit.FormKey, "Jumpsuit")]);
    }

    // the property holding the marked value takes a value type past those Mutagen knows
    private static void UnknownPropertyType(string path)
    {
        var bytes = File.ReadAllBytes(path);
        var value = new byte[4];
        BinaryPrimitives.WriteUInt32LittleEndian(value, Marked);
        var at = bytes.AsSpan().IndexOf(value);
        at.ShouldBeGreaterThanOrEqualTo(12);
        bytes[at - 12] = 7;
        File.WriteAllBytes(path, bytes);
    }
}
