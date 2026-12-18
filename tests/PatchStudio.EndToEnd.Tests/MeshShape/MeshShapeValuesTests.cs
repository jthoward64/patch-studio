// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.MeshShape;
using PatchStudio.Core.Assets;
using PatchStudio.Core.MeshShape;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests.MeshShape;

public sealed class MeshShapeValuesTests
{
    private const MaleFemaleGender Female = MaleFemaleGender.Female;

    private static readonly IReadOnlyList<MeshShapeCheck> Front = [new(new BodyPoint(BodyRegion.Chest), new Aim(0), new Fan(60, 7))];
    private static readonly IReadOnlyList<MeshShapeCheck> Back = [new(new BodyPoint(BodyRegion.Chest), new Aim(180), new Fan(60, 7))];

    // a measure whose record text leaves its checks out
    private sealed record Share(string Name, IReadOnlyList<MeshShapeCheck> Checks);

    private sealed record WithCode(Func<int> Code);

    [Fact]
    public void AValueIsKeptBetweenSessionsUntilAnyFileItsCastReadChanges()
    {
        using var game = new Wearing();
        var measure = new Share("chest", Front);
        var first = game.Run();
        var value = first.Value(measure, Front);
        first.Value(measure, Front).ShouldBe(value);
        first.Worked.ShouldBe(1);
        first.MeshShape.SaveValues();

        var inputs = game.Inputs();
        // the armor's mesh, the wearer's skeleton and body, and textures the fixture lacks
        inputs.Count(i => i.Stamp is not null).ShouldBe(3);
        inputs.Count(i => i.Stamp is null).ShouldBeGreaterThan(0);
        foreach (var (path, from, _) in inputs.Where(i => i.Stamp is not null))
        {
            var kept = game.Run();
            kept.Value(measure, Front).ShouldBe(value);
            kept.Worked.ShouldBe(0, path);

            File.SetLastWriteTimeUtc(from, File.GetLastWriteTimeUtc(from).AddMinutes(1));
            var changed = game.Run();
            changed.Value(measure, Front).ShouldBe(value);
            changed.Worked.ShouldBe(1, path);
            changed.MeshShape.SaveValues();
        }

        var absent = inputs.First(i => i.Stamp is null).Path;
        game.Game.Files("Meshes", absent, [0]);
        var added = game.Run();
        added.Value(measure, Front);
        added.Worked.ShouldBe(1, absent);
    }

    [Fact]
    public void ARetiredSessionsValuesNeverReplaceThoseKeptSince()
    {
        using var game = new Wearing();
        var old = game.Run();
        old.Value(new Share("front", Front), Front);
        old.MeshShape.SaveAddedValues();
        var next = game.Run();
        old.Value(new Share("old", Back), Back);
        old.MeshShape.Retire();
        next.Value(new Share("next", Back), Back);
        next.MeshShape.SaveAddedValues();

        old.MeshShape.SaveValues();
        old.MeshShape.SaveAddedValues();

        var later = game.Run();
        later.Value(new Share("front", Front), Front);
        later.Value(new Share("next", Back), Back);
        later.Worked.ShouldBe(0);
    }

    [Fact]
    public void ABodyKeepsTheMeshAndSkeletonItIsMadeFrom()
    {
        using var game = new Wearing();
        var run = game.Run();
        var body = NakedBody.Of(run.Session, [.. ModelAssets.Naked(run.Session, run.Record).Where(f => f.Sex == Female)]);
        body.Inputs.ShouldContain(p => p.EndsWith("/femalebody_1.nif", StringComparison.OrdinalIgnoreCase));
        body.Inputs.ShouldContain(p => p.EndsWith("/skeleton_female.nif", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void MeasuresDifferingOnlyWithinAListAreWorkedOutApart()
    {
        using var game = new Wearing();
        var front = new Share("chest", Front);
        var back = new Share("chest", Back);
        front.ToString().ShouldBe(back.ToString());
        var first = game.Run();
        first.Value(front, Front);
        first.Value(back, Back);
        first.Worked.ShouldBe(2);
        first.MeshShape.SaveValues();

        var next = game.Run();
        next.Value(back, Back);
        next.Value(front, Front);
        next.Worked.ShouldBe(0);
    }

    [Fact]
    public void AMeasureHoldingCodeIsWorkedOutEveryTime()
    {
        using var game = new Wearing();
        var measure = new WithCode(() => 1);
        var run = game.Run();
        run.Value(measure, Front);
        run.Value(measure, Front);
        run.Worked.ShouldBe(2);
        run.MeshShape.SaveValues();

        var next = game.Run();
        next.Value(measure, Front);
        next.Worked.ShouldBe(1);
    }

    [Fact]
    public void AFileChangedAfterItWasFirstReadIsWorkedOutAgainNextSession()
    {
        using var game = new Wearing();
        var measure = new Share("chest", Front);
        var mesh = game.Inputs().First(i => i.Path.EndsWith("cuirassf_1.nif", StringComparison.OrdinalIgnoreCase)).From;
        var first = game.Run();
        // read as the model view reads it, then changed before the cast, which uses what was read
        foreach (var file in ModelAssets.Worn(first.Session, first.Record).Where(f => f.Sex == Female))
        {
            ModelAssets.Geometry(first.Session, file);
        }
        File.SetLastWriteTimeUtc(mesh, File.GetLastWriteTimeUtc(mesh).AddMinutes(1));
        first.Value(measure, Front);
        first.MeshShape.SaveValues();

        var next = game.Run();
        next.Value(measure, Front);
        next.Worked.ShouldBe(1);
    }

    [Fact]
    public void ADamagedFileIsWorkedOutAgainAndAClearedOneIsGone()
    {
        using var game = new Wearing();
        var measure = new Share("chest", Front);
        var first = game.Run();
        var value = first.Value(measure, Front);
        first.MeshShape.SaveValues();
        var bytes = File.ReadAllBytes(game.File);
        bytes[^9] ^= 1;
        File.WriteAllBytes(game.File, bytes);

        var damaged = game.Run();
        damaged.Value(measure, Front).ShouldBe(value);
        damaged.Worked.ShouldBe(1);
        damaged.MeshShape.SaveValues();

        var kept = game.Run();
        kept.Value(measure, Front);
        kept.Worked.ShouldBe(0);
        kept.MeshShape.ClearValues();
        File.Exists(game.File).ShouldBeFalse();
        kept.Value(measure, Front);
        kept.Worked.ShouldBe(1);
    }

    [Fact]
    public void ASessionForgettingWhatItKeepsDeletesItsValuesAndWorksThemOutAgain()
    {
        using var game = new Wearing();
        var caches = game.Game.Tree.Path("caches");
        var session = game.Open(caches);
        var meshShape = session.Modlist.MeshShape.ShouldNotBeNull();
        var run = new Run(session, (SessionMeshShape)meshShape, ListedRecord.Of(session, game.Armor));
        var measure = new Share("chest", Front);
        run.Value(measure, Front);
        run.MeshShape.SaveValues();
        Directory.GetFiles(caches, "mesh-shape.bin", SearchOption.AllDirectories).ShouldHaveSingleItem();

        session.ForgetKept();

        Directory.GetFiles(caches, "mesh-shape.bin", SearchOption.AllDirectories).ShouldBeEmpty();
        run.Value(measure, Front);
        run.Worked.ShouldBe(2);
    }

    // a modlist with one armor worn by a body with a skeleton, opened afresh for each run as the app opens a project
    private sealed class Wearing : IDisposable
    {
        private readonly Modlist _modlist;

        public Wearing()
        {
            var race = SkyrimWearers.Race(Game, "cbbe", "3ba");
            Armor = SkyrimWearers.Outfit(Game, Game.Mod("Outfits"), race, "guard/cuirassf_1.nif", BipedObjectFlag.Body).FormKey;
            _modlist = Game.Write();
            File = Game.Tree.Path("cache/mesh-shape.bin");
        }

        public SkyrimMo2 Game { get; } = new();

        public FormKey Armor { get; }

        public ProjectSession Open(string caches) =>
            SkyrimMo2.Open(_modlist, Project.Of([]), SessionOptions.Default with { MeshShape = true, Caches = caches, Modlist = _modlist.Id });

        public string File { get; }

        public Run Run()
        {
            var session = SkyrimMo2.Open(_modlist, Project.Of([]));
            return new Run(session, new SessionMeshShape(session, values: File), ListedRecord.Of(session, Armor));
        }

        // every file a cast of the armor reads, where it is read from and its stamp
        public List<(string Path, string From, Core.Caching.FileStamp? Stamp)> Inputs()
        {
            var session = SkyrimMo2.Open(_modlist, Project.Of([]));
            var record = ListedRecord.Of(session, Armor);
            var read = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            MeshShapeAssets.Check(
                session, [.. ModelAssets.Worn(session, record).Where(f => f.Sex == Female)],
                NakedBody.Of(session, [.. ModelAssets.Naked(session, record).Where(f => f.Sex == Female)]), null, new TextureAlphas(session), Front, read);
            return [.. read.Select(p => session.Modlist.Data.Stamp(p) is var (from, stamp) ? (p, from, stamp) : (p, "", null))];
        }

        public void Dispose() => Game.Dispose();
    }

    private sealed class Run(ProjectSession session, SessionMeshShape meshShape, Contract.IRecordContext record)
    {
        public ProjectSession Session => session;

        public Contract.IRecordContext Record => record;

        public SessionMeshShape MeshShape => meshShape;

        public int Worked { get; private set; }

        public double? Value(object measure, IReadOnlyList<MeshShapeCheck> checks) =>
            meshShape.Measure(record, Female, checks, [measure], results =>
            {
                Worked++;
                return [results.SelectMany(r => r.Hits.ShouldNotBeNull()).Average(h => h.Blocked ? 1d : 0d)];
            }).ShouldNotBeNull()[0];
    }
}
