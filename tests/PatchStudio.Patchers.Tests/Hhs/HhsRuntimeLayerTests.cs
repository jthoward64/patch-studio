// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Hhs;

public sealed class HhsRuntimeLayerTests
{
    private const string Folder = "F4SE/Plugins/HHS";

    private readonly Fallout4Mod _mod = new(ModKey.FromFileName("Shoes.esp"), Fallout4Release.Fallout4);

    [Fact]
    public void AJsonEntryThenTheMeshsExtraDataThenATextBesideItThenOneOfItsNameInTheFolderGiveTheHeight()
    {
        var (json, _) = Armor("Json", "Shoes\\Json.nif");
        var (data, _) = Armor("Data", "Shoes\\Data.nif");
        var (beside, _) = Armor("Beside", "Shoes\\Beside.nif");
        var (named, _) = Armor("Named", "shoes/named.NIF");
        var (none, _) = Armor("None", "Shoes\\None.nif");
        var modlist = Modlist();
        foreach (var name in new[] { "Json", "Data", "Beside", "Named", "None" })
        {
            modlist.Files[$"{Folder}/{name}.txt"] = "Height=1";
        }
        modlist.Files["Meshes/Shoes/Json.txt"] = modlist.Files["Meshes/Shoes/Data.txt"] = "Height=2";
        modlist.Files["Meshes/Shoes/Beside.txt"] = "; my heels\nMaxHeight = 7.25 ";
        modlist.Files["Meshes/Shoes/None.txt"] = "Height = 0";
        modlist.Files[$"{Folder}/None.txt"] = "Height = 0";
        modlist.MeshFloats[("Meshes/Shoes/Json.nif", "HHS")] = 3;
        modlist.MeshFloats[("Meshes/Shoes/Data.nif", "hhs")] = 4.5f;
        modlist.Files[$"{Folder}/heights.json"] = """{"Shoes": [{"key": "Data\\meshes\\Shoes\\Json.nif", "value": 5}]}""";

        Heights(modlist, json).ShouldBe([(5, $"{Folder}/heights.json#Shoes:1")]);
        Heights(modlist, data).ShouldBe([(4.5, "Meshes/Shoes/Data.nif:1")]);
        Heights(modlist, beside).ShouldBe([(7.25, "Meshes/Shoes/Beside.txt:2")]);
        Heights(modlist, named).ShouldBe([(1, $"{Folder}/named.txt:1")]);
        Heights(modlist, none).ShouldBeEmpty();
    }

    [Fact]
    public void AJsonEntryAtZeroOrOneOfItsSettingsOffKeepsASourceFromDecidingAndJsonFindsAddonsByFormIdAndGender()
    {
        var (shoes, addon) = Armor("Shoes", "Shoes\\Male.nif", "Shoes\\Female.nif");
        var (boots, _) = Armor("Boots", "Shoes\\Boots.nif");
        var modlist = Modlist();
        modlist.Files["Meshes/Shoes/Boots.txt"] = "Height=2";
        modlist.Files[$"{Folder}/a.json"] = $$"""
            {
              "Shoes.esp": [ { "formid": "{{addon.FormKey.ID:X}}", "gender": 1, "value": 6 } ],
              "Zero": [ { "key": "Shoes\\Boots.nif", "value": 0 } ]
            }
            """;

        Heights(modlist, shoes).ShouldBe([(6, $"{Folder}/a.json#Shoes.esp:1")]);
        Heights(modlist, boots).ShouldBeEmpty();
        modlist.Files["MCM/Config/FO4HHS/Settings.ini"] = "[Main]\nbEnableJsonFile=1\nbEnableTextFile=1\n";
        modlist.Files["MCM/Settings/FO4HHS.ini"] = "[Main]\nbEnableJsonFile=0\n";
        Heights(modlist, shoes).ShouldBeEmpty();
        Heights(modlist, boots).ShouldBe([(2, "Meshes/Shoes/Boots.txt:1")]);
        modlist.Files["MCM/Settings/FO4HHS.ini"] = "[Main]\nbEnableJsonFile=0\nbEnableTextFile=false\n";
        Heights(modlist, boots).ShouldBeEmpty();
    }

    [Fact]
    public void AJsonFileInAnArchiveIsNotRead()
    {
        var (boots, _) = Armor("Boots", "Shoes\\Boots.nif");
        var modlist = Modlist();
        modlist.Files[$"{Folder}/a.json"] = """{"Shoes": [{"key": "Shoes\\Boots.nif", "value": 5}]}""";

        Heights(modlist, boots).ShouldBe([(5, $"{Folder}/a.json#Shoes:1")]);
        modlist.Archived.Add($"{Folder}/a.json");
        Heights(modlist, boots).ShouldBeEmpty();
    }

    [Fact]
    public void AnArmorWhoseMeshesGiveDifferentHeightsIsUndecided()
    {
        var (outfit, _) = Armor("Outfit", "Outfit\\Body.nif");
        var shoes = new ArmorAddon(_mod) { EditorID = "OutfitShoes", WorldModel = new GenderedItem<Model?>(null, new Model { File = "Outfit\\Shoes.nif" }) };
        _mod.ArmorAddons.Add(shoes);
        outfit.Armatures.Add(new ArmorAddonModel { ArmorAddon = shoes.ToNullableLink() });
        var modlist = Modlist();
        modlist.Files["Meshes/Outfit/Body.txt"] = "Height=2";
        modlist.Files["Meshes/Outfit/Shoes.txt"] = "Height=8";
        var layer = Layer(modlist);

        layer.Expand(modlist.Context(outfit)).ShouldBeEmpty();
        layer.Matches(modlist.Context(outfit)).Select(m => (m.Decided, m.Source.Path)).ShouldBe([(false, "Meshes/Outfit/Body.txt"), (false, "Meshes/Outfit/Shoes.txt")]);
        modlist.Files["Meshes/Outfit/Body.txt"] = "Height=8";
        Heights(modlist, outfit).ShouldBe([(8, "Meshes/Outfit/Shoes.txt:1")]);
    }

    [Fact]
    public void ItsRulesAreTheFoldersFilesForTheArmorsWearingTheirMeshes()
    {
        var (heels, addon) = Armor("Heels", "Shoes\\Heels.nif");
        var (beside, _) = Armor("Beside", "Shoes\\Beside.nif");
        var (other, _) = Armor("Other", "Other\\Heels.nif");
        other.Armatures.Clear();
        other.Armatures.Add(new ArmorAddonModel { ArmorAddon = addon.ToNullableLink() });
        var modlist = Modlist();
        modlist.Files[$"{Folder}/Heels.txt"] = "Height=4";
        modlist.Files["Meshes/Shoes/Beside.txt"] = "Height=3";

        var rule = Layer(modlist).Rules.ShouldHaveSingleItem();
        (rule.Changes.Single(), rule.Source).ShouldBe((new SetField(RecordField.HeelHeight, 4), new RuleSource($"{Folder}/Heels.txt", 1)));
        var matches = rule.Filter.Compile(modlist);
        new[] { heels, beside, other }.Select(a => matches(EffectiveContext.From(modlist.Context(a), modlist)) == true).ShouldBe([true, false, true]);
    }

    [Fact]
    public void ItWritesATextBesideEachMeshNoOtherArmorWearsAndReadsItBack()
    {
        var (heels, _) = Armor("Heels", "Shoes\\Heels.nif");
        var (pumps, shared) = Armor("Pumps", "Shoes\\Pumps.nif");
        var (twin, _) = Armor("Twin", "Shoes\\Twin.nif");
        twin.Armatures.Add(new ArmorAddonModel { ArmorAddon = shared.ToNullableLink() });
        var (lonely, _) = Armor("Lonely", "Shoes\\Lonely.nif");
        var (stranger, lonelyAddon) = Armor("Stranger", "Shoes\\Stranger.nif");
        lonely.Armatures.Clear();
        lonely.Armatures.Add(new ArmorAddonModel { ArmorAddon = lonelyAddon.ToNullableLink() });
        var modlist = Modlist();
        var writer = BuiltPatchers.Open("hhs", modlist).Writers.ShouldHaveSingleItem();
        using var output = new TempTree();
        IMajorRecordGetter[] armors = [heels, pumps, twin, lonely];
        static Edit Height(IMajorRecordGetter armor, double height) => new(armor.FormKey, new SetField(RecordField.HeelHeight, height));

        var result = writer.Write(new WriteRequest(
            [Height(heels, 2), Height(heels, 7.5), Height(pumps, 3), Height(twin, 3), Height(lonely, 1)], armors.ToDictionary(a => a.FormKey, modlist.Context), modlist,
            new FolderFiles(output.Root), "Patch"));

        result.Files.ShouldBe(["Meshes/Shoes/Heels.txt", "Meshes/Shoes/Pumps.txt", "Meshes/Shoes/Twin.txt"], ignoreOrder: true);
        File.ReadAllText(output.Path("Meshes/Shoes/Heels.txt")).ShouldBe("Height = 7.5");
        result.Problems.ShouldHaveSingleItem().ShouldBeOfType<PatcherText>().Text.ShouldContain(lonely.FormKey.ToString());
        foreach (var file in result.Files)
        {
            modlist.Files[file] = File.ReadAllText(output.Path(file));
        }
        Heights(modlist, heels).ShouldBe([(7.5, "Meshes/Shoes/Heels.txt:1")]);
        Heights(modlist, twin).ShouldBe([(3, "Meshes/Shoes/Pumps.txt:1")]);
        Heights(modlist, stranger).ShouldBeEmpty();
    }

    [Fact]
    public void ItRefusesAHeightOfNoneAFileInTheFolderWouldReplaceAndArmorsWithAMeshAJsonEntryOrExtraDataDecides()
    {
        var (heels, _) = Armor("Heels", "Shoes\\Heels.nif");
        var (decided, _) = Armor("Decided", "Shoes\\Decided.nif");
        var (bare, _) = Armor("Bare");
        var (named, _) = Armor("Named", "Shoes\\Named.nif");
        var modlist = Modlist();
        modlist.Files[$"{Folder}/Named.txt"] = "Height = 4";
        modlist.MeshFloats[("Meshes/Shoes/Decided.nif", "HHS")] = 2;
        var writer = BuiltPatchers.Open("hhs", modlist).Writers.ShouldHaveSingleItem();
        bool Can(IMajorRecordGetter armor, double height) => writer.CanExpress(new Edit(armor.FormKey, new SetField(RecordField.HeelHeight, height)), modlist.Context(armor));

        (Can(heels, 3), Can(heels, -1.5), Can(heels, 0), Can(heels, 1e-30), Can(decided, 3), Can(bare, 3)).ShouldBe((true, true, true, false, false, false));
        (Can(named, 3), Can(named, 0)).ShouldBe((true, false));
        writer.CanExpress(new Edit(heels.FormKey, new SetField(RecordField.Weight, 3)), modlist.Context(heels)).ShouldBeFalse();
    }

    [Fact]
    public void JsonFilesAreReadInLowercaseNameOrderTheFirstEntryForAMeshWinning()
    {
        var (shoes, _) = Armor("Shoes", "Shoes\\Json.nif");
        var modlist = Modlist();
        modlist.Files[$"{Folder}/HHSb.json"] = """{"Shoes": [{"key": "Shoes\\Json.nif", "value": 6}]}""";
        modlist.Files[$"{Folder}/HHS_a.json"] = """{"Shoes": [{"key": "Shoes\\Json.nif", "value": 5}]}""";

        Heights(modlist, shoes).ShouldBe([(5, $"{Folder}/HHS_a.json#Shoes:1")]);
    }

    [Fact]
    public void HeightsFromJsonAndTextAreReadAtTheSamePrecisionSoEqualOnesAgree()
    {
        var (shoes, _) = Armor("Shoes", "Shoes\\Male.nif", "Shoes\\Female.nif");
        var modlist = Modlist();
        modlist.Files[$"{Folder}/a.json"] = """{"Shoes": [{"key": "Shoes\\Male.nif", "value": 0.1}]}""";
        modlist.Files["Meshes/Shoes/Female.txt"] = "Height=0.1";

        Heights(modlist, shoes).ShouldBe([(0.1, "Meshes/Shoes/Female.txt:1")]);
    }

    [Fact]
    public void AJsonKeyGivesAHeightOnlyWhereItIsTheModelsKeyExactlyAsHhsCachesIt()
    {
        var (exact, _) = Armor("Exact", "Shoes\\X.nif");
        var (prefixed, _) = Armor("Prefixed", "Shoes\\Y.nif");
        var (cased, _) = Armor("Cased", "Shoes\\Z.nif");
        var (lower, _) = Armor("Lower", "Shoes\\W.nif");
        var modlist = Modlist();
        modlist.Files[$"{Folder}/a.json"] = """
            {"Shoes": [
              {"key": "Shoes/X.nif", "value": 1},
              {"key": "Meshes\\Shoes\\Y.nif", "value": 2},
              {"key": "shoes\\z.nif", "value": 3},
              {"key": "meshes\\Shoes\\W.nif", "value": 4}
            ]}
            """;

        Heights(modlist, exact).ShouldBe([(1, $"{Folder}/a.json#Shoes:1")]);
        Heights(modlist, prefixed).ShouldBeEmpty();
        Heights(modlist, cased).ShouldBeEmpty();
        Heights(modlist, lower).ShouldBe([(4, $"{Folder}/a.json#Shoes:4")]);
    }

    // an armor and its addon with these world models, the first a man's and the second a woman's
    private (Armor Armor, ArmorAddon Addon) Armor(string editorId, string? male = null, string? female = null)
    {
        var addon = new ArmorAddon(_mod)
        {
            EditorID = editorId + "AA",
            WorldModel = new GenderedItem<Model?>(male is null ? null : new Model { File = male }, female is null ? null : new Model { File = female }),
        };
        _mod.ArmorAddons.Add(addon);
        var armor = _mod.Armors.AddNew(editorId);
        armor.Armatures.Add(new ArmorAddonModel { ArmorAddon = addon.ToNullableLink() });
        return (armor, addon);
    }

    private TestModlist Modlist()
    {
        var modlist = new TestModlist(GameRelease.Fallout4, _mod);
        modlist.Binary["F4SE/Plugins/HHS.dll"] = [];
        return modlist;
    }

    private static IRuntimeLayer Layer(TestModlist modlist) => BuiltPatchers.Open("hhs", modlist).RuntimeLayers.ShouldHaveSingleItem();

    private static List<(double Height, string Source)> Heights(TestModlist modlist, IMajorRecordGetter armor) =>
        [.. Layer(modlist).Expand(modlist.Context(armor)).Select(e => (((SetField)e.Edit.Change).Value, e.Source.ToString()))];
}
