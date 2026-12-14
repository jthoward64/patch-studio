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
        var session = new ProjectSession(GameData.Load(modlist.Open().Source), new Project(modlist.Id, []), BuiltPatchers.All);

        session.Do([new AddRule(new Edit(quest.FormKey, new SetName("[Quest] A Story")))]).Problems.ShouldBeEmpty();
        var result = ExportRun.Write(session, ExportFormat.Plugin, tree.Path("out"), "Out", zip: false);

        result.Problems.ShouldBeEmpty();
        using var written = Fallout4Mod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), Fallout4Release.Fallout4);
        written.EnumerateMajorRecords().Select(r => r.FormKey).ShouldBe([quest.FormKey]);
        written.Quests.Single().Name!.String.ShouldBe("[Quest] A Story");
    }
}
