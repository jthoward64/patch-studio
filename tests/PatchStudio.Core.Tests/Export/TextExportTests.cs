// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Import;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Games;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using Shouldly;

namespace PatchStudio.Core.Tests.Export;

public sealed class TextExportTests
{
    private readonly SkyrimMod _master = new(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);

    [Fact]
    public void EveryTextSkyrimRecordsKeepIsReadAndSetAndNoneWhereTheyKeepNone()
    {
        var (reader, mutator) = (RecordReaders.For(GameRelease.SkyrimSE), RecordMutators.For(GameRelease.SkyrimSE));
        var samples = Samples();

        foreach (var (record, text, index) in samples)
        {
            mutator.HasText(record, text, index).ShouldBeTrue($"{record.EditorID} {text}");
            mutator.SetText((IMajorRecord)record, text, index, $"New {text}");
            reader.Text(record, text, index).ShouldBe($"New {text}");
        }
        Enum.GetValues<RecordText>().ShouldBe(samples.Select(s => s.Text).Distinct(), ignoreOrder: true);
        var misc = _master.MiscItems.AddNew("Misc");
        mutator.HasText(misc, RecordText.ActivateText, null).ShouldBeFalse();
        mutator.HasText(samples[0].Record, samples[0].Text, 3).ShouldBeFalse();
        reader.Text(misc, RecordText.ActivateText, null).ShouldBeNull();
        Should.Throw<NotSupportedException>(() => mutator.SetText(misc, RecordText.ActivateText, null, "No"));
    }

    [Fact]
    public void APluginCarriesTextsAsTheEffectiveRecordHasThemAndRefusesThoseItsRecordsKeepNone()
    {
        using var tree = new TempTree();
        var lever = _master.Activators.AddNew("Lever");
        lever.ActivateTextOverride = "Pull";
        var perk = _master.Perks.AddNew("Knock");
        perk.Effects.Add(new PerkEntryPointSetText { Text = "First" });
        perk.Effects.Add(new PerkEntryPointModifyValue());
        perk.Effects.Add(new PerkEntryPointSetText { Text = "Second" });
        var setting = new GameSettingString(_master) { EditorID = "sTake", Data = "Take" };
        _master.GameSettings.Add(setting);
        var misc = _master.MiscItems.AddNew("Misc");
        tree.Dir("game/Data");
        _master.WriteToBinary(tree.Path("game/Data/Base.esm"));
        tree.File("plugins.txt", "*Base.esm\n");
        var data = GameData.Load(DataSource.FromGameData(GameRelease.SkyrimSE, tree.Path("game"), tree.Path("plugins.txt")));
        var resolver = new RecordResolver(data, RecordKinds.For(GameRelease.SkyrimSE));
        var modlist = new ModlistContext(data, resolver.Catalog(resolver.Kind("Keyword")));
        var records = resolver.Resolve([lever.FormKey, perk.FormKey, setting.FormKey, misc.FormKey], [])
            .ToDictionary(r => r.Key, r => (IRecordContext)modlist.ContextOf(r.Value.Record, r.Value.Kind, r.Value.Plugin));
        Edit[] edits =
        [
            new(lever.FormKey, new SetText(RecordText.ActivateText, "Old")), new(lever.FormKey, new SetText(RecordText.ActivateText, "Yank")),
            new(perk.FormKey, new SetText(RecordText.PerkText, "Again", 1)), new(setting.FormKey, new SetText(RecordText.SettingText, "Grab")),
        ];
        var writer = new EspWriter(GameRelease.SkyrimSE, data.LoadOrder, GameLanguage.Of(data.Source));

        records[lever.FormKey].Text(RecordText.ActivateText, null).ShouldBe("Pull");
        records[perk.FormKey].Text(RecordText.PerkText, 1).ShouldBe("Second");
        EffectiveContext.Of(records[lever.FormKey], edits, modlist).Text(RecordText.ActivateText, null).ShouldBe("Yank");
        writer.CanExpress(new Edit(misc.FormKey, new SetText(RecordText.ActivateText, "No")), records[misc.FormKey]).ShouldBeFalse();
        writer.CanExpress(new Edit(perk.FormKey, new SetText(RecordText.PerkText, "No", 2)), records[perk.FormKey]).ShouldBeFalse();
        var plan = ExportPlan.For([(writer, [.. edits.Select(AppliedEdit.Manual)])], records);
        plan.Unexpressed.ShouldBeEmpty();
        ExportedTo.Folder(plan, records, modlist, tree.Path("out"), _ => "Texts").Problems.ShouldBeEmpty();

        using var patch = SkyrimMod.CreateFromBinaryOverlay(tree.Path("out/Texts.esp"), SkyrimRelease.SkyrimSE);
        patch.Activators.ShouldHaveSingleItem().ActivateTextOverride?.String.ShouldBe("Yank");
        patch.Perks.ShouldHaveSingleItem().Effects.OfType<IPerkEntryPointSetTextGetter>().Select(e => e.Text.String).ShouldBe(["First", "Again"]);
        patch.GameSettings.ShouldHaveSingleItem().ShouldBeAssignableTo<IGameSettingStringGetter>()!.Data?.String.ShouldBe("Grab");
    }

    // a record of each type keeping each text, with the index of one it keeps
    private List<(IMajorRecordGetter Record, RecordText Text, int? Index)> Samples()
    {
        var npc = _master.Npcs.AddNew("Guard");
        var word = _master.WordsOfPower.AddNew("Fus");
        var region = _master.Regions.AddNew("Reach");
        region.Map = new RegionMap();
        var book = _master.Books.AddNew("Tome");
        var message = _master.Messages.AddNew("Ask");
        message.MenuButtons.Add(new MessageButton { Text = "No" });
        message.MenuButtons.Add(new MessageButton { Text = "Yes" });
        var perk = _master.Perks.AddNew("Knock");
        perk.Effects.Add(new PerkEntryPointAddActivateChoice { Flags = new PerkScriptFlag { FragmentIndex = 3 } });
        perk.Effects.Add(new PerkEntryPointSetText { Text = "Pick" });
        var quest = _master.Quests.AddNew("Fetch");
        quest.Objectives.Add(new QuestObjective { Index = 10, DisplayText = "Fetch it" });
        var info = new DialogResponses(_master);
        info.Responses.Add(new DialogResponse { ResponseNumber = 2, Text = "Hello" });
        var marker = new PlacedObject(_master) { MapMarker = new MapMarker() };
        var setting = new GameSettingString(_master) { EditorID = "sTake" };
        return
        [
            (_master.Activators.AddNew("Lever"), RecordText.ActivateText, null), (_master.Florae.AddNew("Bush"), RecordText.ActivateText, null),
            (npc, RecordText.ShortName, null), (word, RecordText.WordTranslation, null), (region, RecordText.MapName, null), (book, RecordText.BookText, null),
            (message, RecordText.ButtonText, 1), (perk, RecordText.ChoiceLabel, 3), (perk, RecordText.PerkText, 0), (quest, RecordText.ObjectiveText, 10),
            (info, RecordText.ResponseText, 2), (info, RecordText.Prompt, null), (marker, RecordText.MarkerName, null), (setting, RecordText.SettingText, null),
        ];
    }
}
