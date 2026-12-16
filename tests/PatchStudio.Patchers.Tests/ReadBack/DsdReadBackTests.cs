// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.ReadBack;

public sealed class DsdReadBackTests
{
    private readonly SkyrimMod _master = new(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
    private readonly SkyrimMod _light = new(ModKey.FromFileName("Light.esl"), SkyrimRelease.SkyrimSE);

    [Fact]
    public void EveryTextReadsBackAsWrittenOverAnInstalledLineForTheSameForm()
    {
        var lever = _master.Activators.AddNew("Lever");
        var bush = _light.Florae.AddNew("Bush");
        var sword = _master.Weapons.AddNew("Sword");
        var npc = _master.Npcs.AddNew("Guard");
        var book = _master.Books.AddNew("Tome");
        var effect = _master.MagicEffects.AddNew("Fire");
        var perk = _master.Perks.AddNew("Knock");
        var quest = _master.Quests.AddNew("Fetch");
        var message = _master.Messages.AddNew("Ask");
        var topic = _master.DialogTopics.AddNew("Hello");
        var info = new DialogResponses(_master);
        topic.Responses.Add(info);
        var setting = new GameSettingString(_master) { EditorID = "sTake" };
        _master.GameSettings.Add(setting);
        TestModlist Modlist()
        {
            var modlist = new TestModlist(GameRelease.SkyrimSE, _master, _light);
            modlist.Binary["SKSE/Plugins/DynamicStringDistributor.dll"] = [];
            modlist.Files["SKSE/Plugins/DynamicStringDistributor/Skyrim.esm/installed.json"] =
                $$"""[{"form_id": "0x{{lever.FormKey.ID:X}}|Skyrim.esm", "type": "ACTI RNAM", "string": "Installed"}]""";
            return modlist;
        }
        (IMajorRecordGetter, Change)[] edits =
        [
            (lever, new SetText(RecordText.ActivateText, "Pull \"it\" <font face='$Iconographia'>G</font>")),
            (bush, new SetText(RecordText.ActivateText, "Ünïcode ✓")),
            (sword, new SetName("Blade")),
            (sword, new SetDescription("Sharp\nand cold")),
            (npc, new SetName("Watchman")),
            (npc, new SetText(RecordText.ShortName, "Watch")),
            (book, new SetText(RecordText.BookText, "Once upon")),
            (book, new SetDescription("A tale")),
            (effect, new SetDescription("Burns")),
            (perk, new SetText(RecordText.PerkText, "Pick", 1)),
            (perk, new SetText(RecordText.ChoiceLabel, "Knock", 3)),
            (quest, new SetText(RecordText.ObjectiveText, "Fetch it", 10)),
            (message, new SetText(RecordText.ButtonText, "Yes", 0)),
            (topic, new SetName("Hi")),
            (info, new SetText(RecordText.Prompt, "Say hi")),
            (info, new SetText(RecordText.ResponseText, "Hello there", 2)),
            (setting, new SetText(RecordText.SettingText, "Take")),
        ];
        var readBack = new WriterReadBack("dsd", Modlist);

        readBack.Write(edits);

        readBack.Written.Keys.ShouldBe(["SKSE/Plugins/DynamicStringDistributor/overwrite/Group.json"]);
        readBack.ShouldExpandAsWritten(edits);
    }

    [Fact]
    public void ItWritesOneLinePerTextWithTheFormItsTypeAndIndex()
    {
        var lever = _master.Activators.AddNew("Lever");
        var perk = _master.Perks.AddNew("Knock");
        var setting = new GameSettingString(_master) { EditorID = "sTake" };
        _master.GameSettings.Add(setting);
        var readBack = new WriterReadBack("dsd", Modlist);

        readBack.Write([
            (lever, new SetText(RecordText.ActivateText, "Old")), (lever, new SetText(RecordText.ActivateText, "Pull")), (perk, new SetText(RecordText.PerkText, "Pick", 1)),
            (setting, new SetText(RecordText.SettingText, "Take"))]);

        readBack.Written.Values.Single().ReplaceLineEndings("\n").ShouldBe($$"""
            [
              {
                "form_id": "0x{{lever.FormKey.ID:X6}}|Skyrim.esm",
                "type": "ACTI RNAM",
                "string": "Pull"
              },
              {
                "form_id": "0x{{perk.FormKey.ID:X6}}|Skyrim.esm",
                "type": "PERK EPFD",
                "index": 1,
                "string": "Pick"
              },
              {
                "form_id": "0x{{setting.FormKey.ID:X6}}|Skyrim.esm",
                "editor_id": "sTake",
                "type": "GMST DATA",
                "string": "Take"
              }
            ]
            """);
    }

    [Fact]
    public void ItRefusesWhatDsdWouldReadOtherwise()
    {
        var lever = _master.Activators.AddNew("Lever");
        var ingestible = _master.Ingestibles.AddNew("Potion");
        var info = new DialogResponses(_master);
        _master.DialogTopics.AddNew("Hello").Responses.Add(info);
        var unnamed = new GameSettingString(_master);
        _master.GameSettings.Add(unnamed);
        var modlist = Modlist();
        var writer = BuiltPatchers.Open("dsd", modlist).Writers.ShouldHaveSingleItem();
        bool Can(IMajorRecordGetter record, Change change) => writer.CanExpress(new Edit(record.FormKey, change), modlist.Context(record));

        Can(lever, new SetText(RecordText.ActivateText, "")).ShouldBeFalse();
        Can(lever, new SetText(RecordText.ShortName, "Lever")).ShouldBeFalse();
        Can(lever, new AddKeyword(new KeywordForm(lever.FormKey))).ShouldBeFalse();
        Can(ingestible, new SetDescription("Heals")).ShouldBeFalse();
        Can(ingestible, new SetName("Potion")).ShouldBeTrue();
        Can(info, new SetText(RecordText.ResponseText, "Hi", 0)).ShouldBeFalse();
        Can(unnamed, new SetText(RecordText.SettingText, "Take")).ShouldBeFalse();
    }

    [Fact]
    public void ALineOfAnInstalledOverwriteFileReadBeforeTheWrittenOneIsAProblem()
    {
        var lever = _master.Activators.AddNew("Lever");
        var modlist = Modlist();
        modlist.Files["SKSE/Plugins/DynamicStringDistributor/overwrite/ZZZ.json"] = $$"""[{"form_id": "0x{{lever.FormKey.ID:X}}|Skyrim.esm", "type": "ACTI RNAM", "string": "Mine"}]""";
        var writer = BuiltPatchers.Open("dsd", modlist).Writers.ShouldHaveSingleItem();
        using var output = new TempTree();

        var result = writer.Write(new WriteRequest(
            [new Edit(lever.FormKey, new SetText(RecordText.ActivateText, "Pull"))], new Dictionary<FormKey, IRecordContext> { [lever.FormKey] = modlist.Context(lever) }, modlist,
            new FolderFiles(output.Root), "Patch"));

        result.Problems.ShouldHaveSingleItem().ShouldBeOfType<PatcherText>().Text.ShouldContain("ZZZ.json:1");
    }

    private TestModlist Modlist()
    {
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master, _light);
        modlist.Binary["SKSE/Plugins/DynamicStringDistributor.dll"] = [];
        return modlist;
    }
}
