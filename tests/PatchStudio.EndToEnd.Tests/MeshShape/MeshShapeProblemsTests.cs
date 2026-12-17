// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.MeshShape;
using PatchStudio.Core.Assets;
using PatchStudio.Core.MeshShape;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests.MeshShape;

public sealed class MeshShapeProblemsTests
{
    private const MaleFemaleGender Female = MaleFemaleGender.Female;

    private static readonly IReadOnlyList<MeshShapeCheck> Thigh = [new(new BodyPoint(BodyRegion.LeftThigh), new Aim(0), new Fan(60, 7))];

    private static readonly byte[] Garbage = [0x47, 0x61, 0x6d, 0x65, 0x62, 0x72, 0x79, 0x6f, 0x0a, 0x00];

    private static readonly string Suit = Fallout4Wearers.Meshes[0];

    [Fact]
    public void AReadableAttachmentIsCastWithItsMesh()
    {
        using var attached = new TempTree();
        using var plain = new TempTree();

        var with = Hits(attached, new Fallout4WearerOptions(Attachments: new Dictionary<string, string> { [Suit] = "test/" + Fallout4Wearers.Meshes[2] }), out var problems);

        with.ShouldNotBe(Hits(plain, new Fallout4WearerOptions(), out _));
        problems.ShouldBeEmpty();
    }

    [Fact]
    public void AnAttachmentThatDoesNotParseIsLeftOutAndReported()
    {
        using var broken = new TempTree();
        using var plain = new TempTree();
        broken.File("game/Data/Meshes/test/broken.nif", Garbage);

        var without = Hits(broken, new Fallout4WearerOptions(Attachments: new Dictionary<string, string> { [Suit] = "test/broken.nif" }), out var problems);

        without.ShouldBe(Hits(plain, new Fallout4WearerOptions(), out _));
        problems.ShouldBe([new UnreadableFile("Meshes/test/broken.nif", FileKind.Nif, FileFault.DoesNotParse)]);
    }

    [Fact]
    public void AMainMeshThatDoesNotParseFailsItsSuggestionsAndIsReported()
    {
        using var game = new SkyrimMo2();
        var race = SkyrimWearers.Race(game, "cbbe", "3ba");
        var armor = SkyrimWearers.Outfit(game, game.Mod("Outfits"), race, "guard/cuirassf_1.nif", BipedObjectFlag.Body).FormKey;
        game.Files("Meshes", "meshes/test/guard/cuirassf_1.nif", Garbage);
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, Project.Of([]));
        var record = ListedRecord.Of(session, armor);

        session.RunRecipes([record], new SuggestionAsk([.. session.Patchers.Recipes], Running: true), TestContext.Current.CancellationToken);

        session.Modlist.MeshShape!.Problems(record).ShouldBe([new UnreadableFile("Meshes/test/guard/cuirassf_1.nif", FileKind.Nif, FileFault.DoesNotParse)]);
    }

    [Fact]
    public void WhatARunsMeshShapeCouldNotReadIsReportedWhileTheArmorsEditsAreThoseItRanWith()
    {
        using var game = new SkyrimMo2();
        var race = SkyrimWearers.Race(game, "cbbe", "3ba");
        var armor = SkyrimWearers.Outfit(game, game.Mod("Outfits"), race, "guard/cuirassf_1.nif", BipedObjectFlag.Body).FormKey;
        game.Files("Meshes", "meshes/test/guard/cuirassf_1.nif", Garbage);
        var session = SkyrimMo2.Open(game.Write(), Project.Of([]));
        var record = ListedRecord.Of(session, armor);
        session.RunRecipes([record], new SuggestionAsk([.. session.Patchers.Recipes], Running: true), TestContext.Current.CancellationToken);

        session.Do([new AddRule(new Contract.Edits.Edit(race.FormKey, new Contract.Edits.SetName("Renamed")))]);

        session.Modlist.MeshShape!.Problems(record).ShouldBe([new UnreadableFile("Meshes/test/guard/cuirassf_1.nif", FileKind.Nif, FileFault.DoesNotParse)]);
        session.Do([new AddRule(new Contract.Edits.Edit(armor, new Contract.Edits.SetName("Renamed")))]);
        session.Modlist.MeshShape!.Problems(record).ShouldBeEmpty();
    }

    [Fact]
    public void AMeasureMissingAnAttachmentIsNotKeptForTheNextSession()
    {
        using var broken = new TempTree();
        using var plain = new TempTree();
        broken.File("game/Data/Meshes/test/broken.nif", Garbage);

        MeasuredAgain(plain, new Fallout4WearerOptions(), out _).ShouldBeFalse("a measure missing nothing is kept");
        MeasuredAgain(broken, new Fallout4WearerOptions(Attachments: new Dictionary<string, string> { [Suit] = "test/broken.nif" }), out var problems).ShouldBeTrue();
        problems.ShouldBe([new UnreadableFile("Meshes/test/broken.nif", FileKind.Nif, FileFault.DoesNotParse)]);
    }

    // whether each of the suit's thigh rays meets cloth, and what its mesh shape could not read
    private static List<bool> Hits(TempTree tree, Fallout4WearerOptions options, out IReadOnlyList<Contract.Problem> problems)
    {
        var (session, armors) = Fallout4Wearers.Open(tree, "cbbe", "zex", options);
        var record = ListedRecord.Of(session, armors[0]);
        var meshShape = session.Modlist.MeshShape!;
        List<bool> hits = [.. meshShape.Check(record, Female, Thigh).ShouldNotBeNull().SelectMany(r => r.Hits.ShouldNotBeNull()).Select(h => h.Blocked)];
        problems = meshShape.Problems(record);
        return hits;
    }

    // whether a second mesh shape over the same values file works the suit's measure out again, and what that one could not read
    private static bool MeasuredAgain(TempTree tree, Fallout4WearerOptions options, out IReadOnlyList<Contract.Problem> problems)
    {
        var (session, armors) = Fallout4Wearers.Open(tree, "cbbe", "zex", options);
        var record = ListedRecord.Of(session, armors[0]);
        var file = tree.Path("cache/mesh-shape.bin");
        var worked = 0;
        IReadOnlyList<double?> Value(IReadOnlyList<MeshShapeResult> results)
        {
            worked++;
            return [results.SelectMany(r => r.Hits.ShouldNotBeNull()).Average(h => h.Blocked ? 1d : 0d)];
        }
        var first = new SessionMeshShape(session, values: file);
        first.Measure(record, Female, Thigh, ["thigh"], Value).ShouldNotBeNull();
        first.SaveValues();
        var second = new SessionMeshShape(session, values: file);
        second.Measure(record, Female, Thigh, ["thigh"], Value).ShouldNotBeNull();
        problems = second.Problems(record);
        return worked == 2;
    }
}
