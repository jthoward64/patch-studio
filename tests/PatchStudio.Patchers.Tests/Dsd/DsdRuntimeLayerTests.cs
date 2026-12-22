// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Dsd;

public sealed class DsdRuntimeLayerTests
{
    private const string Folder = "SKSE/Plugins/DynamicStringDistributor";

    private readonly SkyrimMod _master = new(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
    private readonly SkyrimMod _mod = new(ModKey.FromFileName("Gear.esp"), SkyrimRelease.SkyrimSE);

    [Fact]
    public void WithoutTheDllThePatcherDoesNotOpen() =>
        BuiltPatchers.Get("dsd").Open(new TestModlist(GameRelease.SkyrimSE, _master), Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance).Session.ShouldBeNull();

    [Fact]
    public void OverwriteThenLaterPluginsFoldersThenLaterFileNamesThenLaterLinesWin()
    {
        var lever = _master.Activators.AddNew("Lever");
        var gate = _master.Activators.AddNew("Gate");
        var door = _master.Activators.AddNew("Door");
        var bell = _master.Activators.AddNew("Bell");
        var modlist = Modlist();
        modlist.Files[$"{Folder}/Skyrim.esm/a.json"] = Json(Line(lever, "ACTI RNAM", "A"), Line(gate, "ACTI RNAM", "A"), Line(door, "ACTI RNAM", "A"), Line(bell, "ACTI RNAM", "first"), Line(bell, "ACTI RNAM", "last"));
        modlist.Files[$"{Folder}/Skyrim.esm/b.json"] = Json(Line(lever, "ACTI RNAM", "B"), Line(gate, "ACTI RNAM", "B"));
        modlist.Files[$"{Folder}/gear.ESP/a.json"] = Json(Line(lever, "ACTI RNAM", "Gear"));
        modlist.Files[$"{Folder}/Overwrite/z.json"] = Json(Line(lever, "ACTI RNAM", "Overwrite"));

        Texts(modlist, lever).ShouldBe(["Overwrite"]);
        Texts(modlist, gate).ShouldBe(["B"]);
        Texts(modlist, door).ShouldBe(["A"]);
        Texts(modlist, bell).ShouldBe(["last"]);
        var layer = Layer(modlist);
        layer.Matches(modlist.Context(lever)).Select(m => (m.Source.ToString(), m.Changes.Single().OverriddenBy?.ToString())).ShouldBe(
        [
            ($"{Folder}/Skyrim.esm/a.json:2", $"{Folder}/Overwrite/z.json:2"),
            ($"{Folder}/Skyrim.esm/b.json:2", $"{Folder}/Overwrite/z.json:2"),
            ($"{Folder}/gear.ESP/a.json:2", $"{Folder}/Overwrite/z.json:2"),
            ($"{Folder}/Overwrite/z.json:2", null),
        ]);
    }

    [Fact]
    public void FoldersOfPluginsNotLoadedArchivedFilesFilesNotJsonAndFilesOutsideAPluginFolderAreNotRead()
    {
        var lever = _master.Activators.AddNew("Lever");
        var modlist = Modlist();
        modlist.Files[$"{Folder}/Absent.esp/a.json"] = Json(Line(lever, "ACTI RNAM", "Absent"));
        modlist.Files[$"{Folder}/Skyrim.esm/archived.json"] = Json(Line(lever, "ACTI RNAM", "Archived"));
        modlist.Archived.Add($"{Folder}/Skyrim.esm/archived.json");
        modlist.Files[$"{Folder}/Skyrim.esm/old.json.old"] = Json(Line(lever, "ACTI RNAM", "Old"));
        modlist.Files[$"{Folder}/Skyrim.esm/.json"] = Json(Line(lever, "ACTI RNAM", "Dot"));
        modlist.Files[$"{Folder}/Skyrim.esm/deeper/a.json"] = Json(Line(lever, "ACTI RNAM", "Deeper"));
        modlist.Files[$"{Folder}/a.json"] = Json(Line(lever, "ACTI RNAM", "Root"));
        modlist.Files[$"{Folder}/Skyrim.esm/UPPER.JSON"] = Json(Line(lever, "ACTI RNAM", "Upper"));

        Texts(modlist, lever).ShouldBe(["Upper"]);
        Layer(modlist).Problems.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("0x{0:X}|Skyrim.esm")]
    [InlineData("0X{0:X}|Skyrim.esm")]
    [InlineData("{0:X}|Skyrim.esm")]
    [InlineData("05{0:X6}|Skyrim.esm")]
    [InlineData("0x{0:X}|SKYRIM.ESM")]
    public void FormIdsAreReadInEveryWayDsdTakesThem(string written)
    {
        var lever = _master.Activators.AddNew("Lever");
        var modlist = Modlist();
        modlist.Files[$"{Folder}/Skyrim.esm/a.json"] = $$"""[{"form_id": "{{string.Format(System.Globalization.CultureInfo.InvariantCulture, written, lever.FormKey.ID)}}", "type": "ACTI RNAM", "string": "Pull"}]""";

        Texts(modlist, lever).ShouldBe(["Pull"]);
    }

    [Fact]
    public void ALightPluginsFormIsFoundByItsLastThreeDigitsWrittenWithTheFeIndex()
    {
        var light = new SkyrimMod(ModKey.FromFileName("Light.esl"), SkyrimRelease.SkyrimSE);
        var lever = light.Activators.AddNew("Lever");
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master, light);
        modlist.Binary["SKSE/Plugins/DynamicStringDistributor.dll"] = [];
        modlist.Files[$"{Folder}/Light.esl/a.json"] = $$"""[{"form_id": "FE012{{lever.FormKey.ID:X3}}|Light.esl", "type": "ACTI RNAM", "string": "Pull"}]""";

        Texts(modlist, lever).ShouldBe(["Pull"]);
    }

    [Fact]
    public void EachTypeGivesItsRecordTheTextItNames()
    {
        var weapon = _master.Weapons.AddNew("Sword");
        var cell = new Cell(_master) { EditorID = "Inn" };
        _master.Cells.Records.Add(new CellBlock { SubBlocks = [new CellSubBlock { Cells = [cell] }] });
        var npc = _master.Npcs.AddNew("Guard");
        var book = _master.Books.AddNew("Tome");
        var effect = _master.MagicEffects.AddNew("Fire");
        var screen = _master.LoadScreens.AddNew("Screen");
        var word = _master.WordsOfPower.AddNew("Fus");
        var region = _master.Regions.AddNew("Reach");
        var message = _master.Messages.AddNew("Ask");
        var perk = _master.Perks.AddNew("Knock");
        var quest = _master.Quests.AddNew("Fetch");
        var flora = _master.Florae.AddNew("Bush");
        var setting = new GameSettingString(_master) { EditorID = "sTake" };
        _master.GameSettings.Add(setting);
        var topic = _master.DialogTopics.AddNew("Hello");
        var info = new DialogResponses(_master);
        topic.Responses.Add(info);
        var modlist = Modlist();
        modlist.Files[$"{Folder}/Skyrim.esm/a.json"] = Json(
            Line(weapon, "WEAP FULL", "Blade"), Line(weapon, "WEAP DESC", "Sharp"), Line(cell, "CELL FULL", "Tavern"), Line(npc, "NPC_ FULL", "Watchman"),
            Line(npc, "NPC_ SHRT", "Watch"), Line(book, "BOOK DESC", "Once upon"), Line(book, "BOOK CNAM", "A tale"), Line(effect, "MGEF DNAM", "Burns"),
            Line(screen, "LSCR DESC", "Tip"), Line(word, "WOOP TNAM", "Force"), Line(region, "REGN RDMP", "The Reach"), Line(message, "MESG ITXT", "Yes", 0),
            Line(perk, "PERK EPFD", "Pick", 1), Line(perk, "PERK EPF2", "Knock", 3), Line(quest, "QUST NNAM", "Fetch it", 10), Line(flora, "FLOR RNAM", "Pick"),
            Line(setting, "GMST DATA", "Take", editorId: "STAKE"), Line(topic, "DIAL FULL", "Hi"), Line(info, "INFO RNAM", "Say hi"), Line(info, "INFO NAM1", "Hello there", 2),
            Line(weapon, "XXXX FULL", "Skipped"));

        Changes(modlist, weapon).ShouldBe([new SetName("Blade"), new SetDescription("Sharp")]);
        Changes(modlist, cell).ShouldBe([new SetName("Tavern")]);
        Changes(modlist, npc).ShouldBe([new SetName("Watchman"), new SetText(RecordText.ShortName, "Watch")]);
        Changes(modlist, book).ShouldBe([new SetText(RecordText.BookText, "Once upon"), new SetDescription("A tale")], ignoreOrder: true);
        Changes(modlist, effect).ShouldBe([new SetDescription("Burns")]);
        Changes(modlist, screen).ShouldBe([new SetDescription("Tip")]);
        Changes(modlist, word).ShouldBe([new SetText(RecordText.WordTranslation, "Force")]);
        Changes(modlist, region).ShouldBe([new SetText(RecordText.MapName, "The Reach")]);
        Changes(modlist, message).ShouldBe([new SetText(RecordText.ButtonText, "Yes", 0)]);
        Changes(modlist, perk).ShouldBe([new SetText(RecordText.PerkText, "Pick", 1), new SetText(RecordText.ChoiceLabel, "Knock", 3)], ignoreOrder: true);
        Changes(modlist, quest).ShouldBe([new SetText(RecordText.ObjectiveText, "Fetch it", 10)]);
        Changes(modlist, flora).ShouldBe([new SetText(RecordText.ActivateText, "Pick")]);
        Changes(modlist, setting).ShouldBe([new SetText(RecordText.SettingText, "Take")]);
        Changes(modlist, topic).ShouldBe([new SetName("Hi")]);
        Changes(modlist, info).ShouldBe([new SetText(RecordText.Prompt, "Say hi"), new SetText(RecordText.ResponseText, "Hello there", 2)], ignoreOrder: true);
        Layer(modlist).Info.Types.ShouldBe(
            ["Weapon", "Cell", "Npc", "Book", "MagicEffect", "LoadScreen", "WordOfPower", "Region", "Message", "Perk", "Quest", "Flora", "GameSettingString", "DialogTopic", "DialogResponses"],
            ignoreOrder: true);
    }

    [Fact]
    public void AnEmptyFixedStringIsASpaceAndAnIndexedTypeWithoutAnIndexDoesNothing()
    {
        var lever = _master.Activators.AddNew("Lever");
        var message = _master.Messages.AddNew("Ask");
        var sword = _master.Weapons.AddNew("Sword");
        var modlist = Modlist();
        modlist.Files[$"{Folder}/Skyrim.esm/a.json"] = Json(Line(lever, "ACTI RNAM", ""), Line(message, "MESG ITXT", "Yes"), Line(sword, "WEAP FULL", ""));

        Changes(modlist, lever).ShouldBe([new SetText(RecordText.ActivateText, " ")]);
        Changes(modlist, message).ShouldBeEmpty();
        Changes(modlist, sword).ShouldBe([new SetName("")]);
    }

    [Fact]
    public void ALineOfAFormNotOfItsTypesRecordTypeIsNotApplied()
    {
        var sword = _master.Weapons.AddNew("Sword");
        var modlist = Modlist();
        modlist.Files[$"{Folder}/Skyrim.esm/a.json"] = Json(Line(sword, "ARMO FULL", "Plate"));

        Changes(modlist, sword).ShouldBeEmpty();
    }

    [Fact]
    public void ALineOfATypeWithoutAnIndexWrittenWithOneBeforeALaterLineIsKeptWithItAndBothUndecided()
    {
        var lever = _master.Activators.AddNew("Lever");
        var bell = _master.Activators.AddNew("Bell");
        var gate = _master.Activators.AddNew("Gate");
        var modlist = Modlist();
        modlist.Files[$"{Folder}/Skyrim.esm/a.json"] = Json(
            Line(lever, "ACTI RNAM", "One", 1), Line(lever, "ACTI RNAM", "Two"), Line(bell, "ACTI RNAM", "Same", 1), Line(bell, "ACTI RNAM", "Same"),
            Line(gate, "ACTI RNAM", "Dropped"), Line(gate, "ACTI RNAM", "Kept", 1));
        var layer = Layer(modlist);

        Changes(modlist, lever).ShouldBeEmpty();
        Texts(modlist, gate).ShouldBe(["Kept"]);
        layer.Matches(modlist.Context(lever)).Select(m => m.Decided).ShouldBe([false, false]);
        Texts(modlist, bell).ShouldBe(["Same"]);
        layer.Problems.Select(p => p.Text).ShouldHaveSingleItem().ShouldContain("no set order");
    }

    [Fact]
    public void LinesDsdCannotReproduceAreProblemsAndLeftOut()
    {
        var lever = _master.Activators.AddNew("Lever");
        var quest = _master.Quests.AddNew("Fetch");
        var modlist = Modlist();
        modlist.Files[$"{Folder}/Skyrim.esm/a.json"] = Json(Line(quest, "QUST CNAM", "Log", 10)).Replace("]", $$""",{"form_id": "x1|Skyrim.esm", "type": "ACTI RNAM", "string": "Bad"},{"form_id": "zz|Skyrim.esm", "type": "ACTI RNAM", "string": "Zero"}]""", StringComparison.Ordinal);
        modlist.Files[$"{Folder}/Skyrim.esm/b.json"] = Json(Line(lever, "ACTI RNAM", "Comma")).Replace("\n]", ",\n]", StringComparison.Ordinal);
        modlist.Files[$"{Folder}/Skyrim.esm/c.json"] = "﻿" + Json(Line(lever, "ACTI RNAM", "Marked"));
        modlist.Files[$"{Folder}/Skyrim.esm/d.json"] = $$"""[{"form_id": "0x{{lever.FormKey.ID:X}}|Skyrim.esm", "type": "ACTI RNAM", "string": null}]""";
        var layer = Layer(modlist);

        Changes(modlist, lever).ShouldBeEmpty();
        Changes(modlist, quest).ShouldBeEmpty();
        layer.Problems.Count.ShouldBe(5, string.Join("\n", layer.Problems.Select(p => p.Text)));
        layer.Problems.Select(p => p.Text).ShouldContain(p => p.StartsWith("quest log entry", StringComparison.Ordinal) && p.Contains("a.json:2", StringComparison.Ordinal));
        layer.Problems.Select(p => p.Text).ShouldContain(p => p.StartsWith("invalid form_id", StringComparison.Ordinal) && p.Contains("a.json:8", StringComparison.Ordinal));
        layer.Problems.Select(p => p.Text).ShouldContain(p => p.StartsWith("file starts with a byte order mark", StringComparison.Ordinal));
        layer.Problems.Select(p => p.Text).Count(p => p.StartsWith("invalid DSD JSON", StringComparison.Ordinal)).ShouldBe(2);
        layer.Problems.SelectMany(p => p.Files).Distinct().ShouldBe([$"{Folder}/Skyrim.esm/a.json", $"{Folder}/Skyrim.esm/b.json", $"{Folder}/Skyrim.esm/c.json", $"{Folder}/Skyrim.esm/d.json"], ignoreOrder: true);
    }

    [Theory]
    [InlineData("true", true)]
    [InlineData("1", true)]
    [InlineData("on", true)]
    [InlineData("false", false)]
    [InlineData("off", false)]
    public void DebugInfoPutsLoadOrderFormIdsBeforeEveryStringSoNothingIsReproduced(string value, bool on)
    {
        var lever = _master.Activators.AddNew("Lever");
        var modlist = Modlist();
        modlist.Files["SKSE/Plugins/DynamicStringDistributor.ini"] = $"[Debug]\nEnableDebugLog = true\nEnableDebugInfo = {value}\n";
        modlist.Files[$"{Folder}/Skyrim.esm/a.json"] = Json(Line(lever, "ACTI RNAM", "Pull"));

        Texts(modlist, lever).ShouldBe(on ? [] : ["Pull"]);
        Layer(modlist).Problems.Count.ShouldBe(on ? 1 : 0);
    }

    [Fact]
    public void FromAMergedPluginALineIsAProblemOnlyWithMergeMapperInstalled()
    {
        _ = _master.Activators.AddNew("Lever");
        var modlist = Modlist();
        modlist.Files[$"{Folder}/Skyrim.esm/a.json"] = $$"""[{"form_id": "0x800|Merged.esp", "type": "ACTI RNAM", "string": "Pull"}]""";

        Layer(modlist).Problems.ShouldBeEmpty();
        modlist.Binary["SKSE/Plugins/MergeMapper.dll"] = [];
        Layer(modlist).Problems.Select(p => p.Text).ShouldHaveSingleItem().ShouldStartWith("form from an unloaded plugin");
    }

    [Fact]
    public void ItsRulesTakeEveryLineInTheOrderTheyApplyLosersFirst()
    {
        var lever = _master.Activators.AddNew("Lever");
        var modlist = Modlist();
        modlist.Files[$"{Folder}/Skyrim.esm/a.json"] = Json(Line(lever, "ACTI RNAM", "A"), Line(lever, "ACTI RNAM", "B"));

        Layer(modlist).Rules.Select(r => (r.Changes.Single(), r.Source!.Line)).ShouldBe(
            [(new SetText(RecordText.ActivateText, "A"), 2), (new SetText(RecordText.ActivateText, "B"), 7)]);
    }

    [Fact]
    public void TwoGameSettingLinesOfDifferentFormsNamingOneSettingAreUndecided()
    {
        var setting = new GameSettingString(_master) { EditorID = "sTake" };
        _master.GameSettings.Add(setting);
        var sword = _master.Weapons.AddNew("Sword");
        var modlist = Modlist();
        modlist.Files[$"{Folder}/Skyrim.esm/a.json"] = Json(Line(setting, "GMST DATA", "Take", editorId: "sTake"), Line(sword, "GMST DATA", "Grab", editorId: "STAKE"));
        var layer = Layer(modlist);

        Changes(modlist, setting).ShouldBeEmpty();
        layer.Matches(modlist.Context(setting)).Select(m => m.Decided).ShouldBe([false, false]);
        layer.Problems.Select(p => p.Text).ShouldHaveSingleItem().ShouldContain("no set order");
    }

    [Fact]
    public void AnIndexPastAWholeNumberIsIgnoredByATypeWithoutOne()
    {
        var sword = _master.Weapons.AddNew("Sword");
        var modlist = Modlist();
        modlist.Files[$"{Folder}/Skyrim.esm/a.json"] = Json(Line(sword, "WEAP FULL", "Blade").Replace("\"type\"", "\"index\": 4294967295, \"type\"", StringComparison.Ordinal));

        Changes(modlist, sword).ShouldBe([new SetName("Blade")]);
        Layer(modlist).Problems.ShouldBeEmpty();
    }

    private TestModlist Modlist()
    {
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master, _mod);
        modlist.Binary["SKSE/Plugins/DynamicStringDistributor.dll"] = [];
        return modlist;
    }

    private static IRuntimeLayer Layer(TestModlist modlist) => BuiltPatchers.Open("dsd", modlist).RuntimeLayers.ShouldHaveSingleItem();

    private static List<Change> Changes(TestModlist modlist, IMajorRecordGetter record) => [.. Layer(modlist).Expand(modlist.Context(record)).Select(e => e.Edit.Change)];

    private static List<string> Texts(TestModlist modlist, IMajorRecordGetter record) =>
        [.. Changes(modlist, record).OfType<SetText>().Select(t => t.Value)];

    private static string Line(IMajorRecordGetter record, string type, string text, int? index = null, string? editorId = null) =>
        $$"""
            {
                "form_id": "0x{{record.FormKey.ID:X}}|{{record.FormKey.ModKey.FileName}}",
                "type": "{{type}}",{{(index is { } i ? $"\n        \"index\": {i}," : "")}}{{(editorId is { } e ? $"\n        \"editor_id\": \"{e}\"," : "")}}
                "string": "{{text}}"
            }
        """;

    private static string Json(params string[] lines) => "[\n" + string.Join(",\n", lines) + "\n]";
}
