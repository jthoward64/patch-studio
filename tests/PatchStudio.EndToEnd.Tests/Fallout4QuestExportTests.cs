// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests;

/// <summary>A quest overridden in an export, which in the plugin holds its dialog, scenes and branches as records of their own.</summary>
public sealed class Fallout4QuestExportTests
{
    [Fact]
    public void RenamingAQuestWritesTheQuestAloneLeavingItsDialogScenesAndBranchesToTheirPlugin()
    {
        using var tree = new TempTree();
        var story = new Fallout4Mod(ModKey.FromFileName("Story.esp"), Fallout4Release.Fallout4);
        var quest = story.Quests.AddNew("StoryQuest");
        quest.Name = "A Story";
        var topic = new DialogTopic(story.GetNextFormKey(), Fallout4Release.Fallout4) { EditorID = "StoryTopic", Quest = quest.ToNullableLink() };
        topic.Responses.Add(new DialogResponses(story.GetNextFormKey(), Fallout4Release.Fallout4) { EditorID = "StoryLine" });
        quest.DialogTopics.Add(topic);
        quest.Scenes.Add(new Scene(story.GetNextFormKey(), Fallout4Release.Fallout4) { EditorID = "StoryScene", Quest = quest.ToNullableLink() });
        quest.DialogBranches.Add(new DialogBranch(story.GetNextFormKey(), Fallout4Release.Fallout4) { EditorID = "StoryBranch", Quest = quest.ToNullableLink() });
        tree.Dir("game/Data");
        new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4).WriteToBinary(tree.Path("game/Data/Fallout4.esm"));
        story.WriteToBinary(tree.Path("game/Data/Story.esp"));
        var modlist = Modlist.Discovered(new GameDataFolder(GameRelease.Fallout4, tree.Path("game"), tree.File("plugins.txt", "*Story.esp\n")));
        var session = new ProjectSession(GameData.Load(modlist.Open().Source), Project.Of([]), tree.Path("project"), BuiltPatchers.All);

        session.Do([new AddRule(new Edit(quest.FormKey, new SetName("[Quest] A Story")))]).Problems.ShouldBeEmpty();
        var result = session.ExportAs(ExportFormat.Plugin, tree.Path("out"), "Out");

        result.Problems.ShouldBeEmpty();
        using var written = Fallout4Mod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), Fallout4Release.Fallout4);
        written.EnumerateMajorRecords().Select(r => r.FormKey).ShouldBe([quest.FormKey]);
        written.Quests.Single().Name!.String.ShouldBe("[Quest] A Story");
    }

    [Fact]
    public void SplittingAnExportKeepsAQuestsDialogConditions()
    {
        using var tree = new TempTree();
        var story = new Fallout4Mod(ModKey.FromFileName("Story.esp"), Fallout4Release.Fallout4);
        var quest = ConditionedQuest(story);
        List<Fallout4Mod> mods = [story];
        for (var i = 0; i < PluginLayout.MasterLimit; i++)
        {
            var mod = new Fallout4Mod(ModKey.FromFileName($"Mod{i:D3}.esp"), Fallout4Release.Fallout4);
            mod.MiscItems.AddNew($"Item{i:D3}").Name = "Item";
            mods.Add(mod);
        }
        var session = Session(tree, mods);

        session.Do([.. mods.SelectMany(m => m.EnumerateMajorRecords()).Select(r => new AddRule(new Edit(r.FormKey, new SetName("Renamed"))))]).Problems.ShouldBeEmpty();
        var result = session.ExportAs(ExportFormat.Plugin, tree.Path("out"), "Out", new PluginLayout(Split: true));

        result.Problems.ShouldBeEmpty();
        var parts = Directory.GetFiles(tree.Path("out"), "*.esp").Select(f => Fallout4Mod.CreateFromBinary(f, Fallout4Release.Fallout4)).ToList();
        parts.Count.ShouldBe(2);
        var written = parts.SelectMany(p => p.Quests).ShouldHaveSingleItem();
        written.Name!.String.ShouldBe("Renamed");
        written.DialogConditions.ShouldBe(quest.DialogConditions);
    }

    [Fact]
    public void RenamingATopicKeepsItsQuestsDialogConditions()
    {
        using var tree = new TempTree();
        var story = new Fallout4Mod(ModKey.FromFileName("Story.esp"), Fallout4Release.Fallout4);
        var quest = ConditionedQuest(story);
        var topic = new DialogTopic(story.GetNextFormKey(), Fallout4Release.Fallout4) { EditorID = "StoryTopic", Name = "Story", Quest = quest.ToNullableLink() };
        quest.DialogTopics.Add(topic);
        quest.DialogTopics.Add(new DialogTopic(story.GetNextFormKey(), Fallout4Release.Fallout4) { EditorID = "OtherTopic", Quest = quest.ToNullableLink() });
        var session = Session(tree, [story]);

        session.Do([new AddRule(new Edit(topic.FormKey, new SetName("Renamed")))]).Problems.ShouldBeEmpty();
        var result = session.ExportAs(ExportFormat.Plugin, tree.Path("out"), "Out");

        result.Problems.ShouldBeEmpty();
        using var written = Fallout4Mod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), Fallout4Release.Fallout4);
        written.Quests.Single().DialogConditions.Count.ShouldBe(quest.DialogConditions.Count);
        written.EnumerateMajorRecords().Select(r => r.FormKey).ShouldBe([quest.FormKey, topic.FormKey]);
    }

    private static Quest ConditionedQuest(Fallout4Mod mod)
    {
        var quest = mod.Quests.AddNew("StoryQuest");
        quest.Name = "A Story";
        quest.DialogConditions.Add(new ConditionFloat { Data = new FunctionConditionData { Function = Condition.Function.GetLevel }, ComparisonValue = 1, Flags = Condition.Flag.OR });
        quest.DialogConditions.Add(new ConditionFloat { Data = new FunctionConditionData { Function = Condition.Function.GetLevel }, ComparisonValue = 2 });
        return quest;
    }

    private static ProjectSession Session(TempTree tree, IReadOnlyList<Fallout4Mod> mods)
    {
        tree.Dir("game/Data");
        new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4).WriteToBinary(tree.Path("game/Data/Fallout4.esm"));
        foreach (var mod in mods)
        {
            mod.WriteToBinary(tree.Path($"game/Data/{mod.ModKey.FileName}"));
        }
        var plugins = tree.File("plugins.txt", string.Concat(mods.Select(m => $"*{m.ModKey.FileName}\n")));
        var modlist = Modlist.Discovered(new GameDataFolder(GameRelease.Fallout4, tree.Path("game"), plugins));
        return new ProjectSession(GameData.Load(modlist.Open().Source), Project.Of([]), tree.Path("project"), BuiltPatchers.All);
    }
}
