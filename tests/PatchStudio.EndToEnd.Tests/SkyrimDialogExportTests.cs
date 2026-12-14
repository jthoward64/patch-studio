// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests;

/// <summary>A dialog topic overridden in an export, which in the plugin holds its responses as records of their own.</summary>
public sealed class SkyrimDialogExportTests
{
    [Fact]
    public void RenamingATopicWritesTheTopicAloneLeavingItsResponsesToTheirPlugin()
    {
        using var tree = new TempTree();
        var story = new SkyrimMod(ModKey.FromFileName("Story.esp"), SkyrimRelease.SkyrimSE);
        var topic = story.DialogTopics.AddNew("StoryTopic");
        topic.Name = "Tell me a story";
        topic.Responses.Add(new DialogResponses(story.GetNextFormKey(), SkyrimRelease.SkyrimSE) { EditorID = "StoryLine" });
        tree.Dir("game/Data");
        new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE).WriteToBinary(tree.Path("game/Data/Skyrim.esm"));
        story.WriteToBinary(tree.Path("game/Data/Story.esp"));
        var modlist = Modlist.Discovered(new GameDataFolder(GameRelease.SkyrimSE, tree.Path("game"), tree.File("plugins.txt", "*Story.esp\n")));
        var session = new ProjectSession(GameData.Load(modlist.Open().Source), new Project(modlist.Id, []), BuiltPatchers.All);

        session.Do([new AddRule(new Edit(topic.FormKey, new SetName("Tell me a longer story")))]).Problems.ShouldBeEmpty();
        var result = ExportRun.Write(session, ExportFormat.Plugin, tree.Path("out"), "Out", zip: false);

        result.Problems.ShouldBeEmpty();
        using var written = SkyrimMod.CreateFromBinaryOverlay(tree.Path("out/Out.esp"), SkyrimRelease.SkyrimSE);
        written.EnumerateMajorRecords().Select(r => r.FormKey).ShouldBe([topic.FormKey]);
        written.DialogTopics.Single().Name!.String.ShouldBe("Tell me a longer story");
    }
}
