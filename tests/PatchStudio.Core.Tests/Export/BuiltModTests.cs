// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Export;

/// <summary>Built files, kept once, in the exported mod.</summary>
public sealed class BuiltModTests : IDisposable
{
    private static readonly Guid Project = Guid.NewGuid();
    private readonly TempTree _tree = new();
    private int _made;

    public void Dispose() => _tree.Dispose();

    private string Mod => _tree.Path("mod");

    private BuiltMod Built => new(Mod);

    [Fact]
    public void BuiltFilesAreMovedInAndReplacedAndTakenOutAgainLeavingNothingBehind()
    {
        Place(("dress", "1", ["meshes/d_0.nif", "meshes/d_1.nif", "meshes/d.tri"]), ("boots", "1", ["meshes/b/b.nif"])).ShouldBeEmpty();

        Files().ShouldBe(["meshes/b/b.nif", "meshes/d.tri", "meshes/d_0.nif", "meshes/d_1.nif"]);
        Directory.EnumerateFiles(_tree.Path("made1"), "*", SearchOption.AllDirectories).ShouldBeEmpty();
        Built.States().Values.ShouldAllBe(s => s == BuiltState.Whole);

        Place(("dress", "2", ["meshes/d_0.nif", "meshes/d_1.nif"]), ("boots", null, [])).ShouldBeEmpty();

        Files().ShouldBe(["meshes/d_0.nif", "meshes/d_1.nif"]);
        Directory.Exists(Path.Combine(Mod, "meshes/b")).ShouldBeFalse();
        Read("meshes/d_0.nif").ShouldBe("dress 2 meshes/d_0.nif");
        Built.Parts.ShouldHaveSingleItem().Value.Recipe.ShouldBe("2");
    }

    [Fact]
    public void AnExportToTheModLeavesThemAndTheModCountsAsTheProjects()
    {
        Place(("dress", "1", ["meshes/d.nif"]));
        ExportedMods.Foreign(Mod).ShouldBeFalse();
        ExportedMods.ProjectOf(Mod).ShouldBe(Project);

        _tree.File("mod/Out.esp", "");
        ExportedFolder.Read(Mod).Record(Project, [new("Out.esp", null)], complete: true);
        ExportedFolder.Read(Mod).Record(Project, [], complete: true);

        Files().ShouldBe(["meshes/d.nif"]);
        Built.States()["dress"].ShouldBe(BuiltState.Whole);
    }

    [Fact]
    public void AFileSomethingElseChangedIsLeftWithItsWholePartWhileOthersAreReplaced()
    {
        Place(("dress", "1", ["meshes/d_0.nif", "meshes/d_1.nif"]), ("boots", "1", ["meshes/b.nif"]));
        _tree.File("mod/meshes/d_1.nif", "by hand");

        Built.States()["dress"].ShouldBe(BuiltState.Edited);
        Place(("dress", "2", ["meshes/d_0.nif", "meshes/d_1.nif"]), ("boots", "2", ["meshes/b.nif"])).ShouldBe([new BuiltFileEdited("meshes/d_1.nif")]);

        (Read("meshes/d_0.nif"), Read("meshes/d_1.nif"), Read("meshes/b.nif")).ShouldBe(("dress 1 meshes/d_0.nif", "by hand", "boots 2 meshes/b.nif"));
        Place(("dress", null, [])).ShouldBe([new BuiltFileEdited("meshes/d_1.nif")]);
    }

    [Fact]
    public void AFileDeletedFromTheModIsToldAndPutBackByBuildingAgain()
    {
        Place(("dress", "1", ["meshes/d_0.nif", "meshes/d_1.nif"]));
        File.Delete(Path.Combine(Mod, "meshes/d_1.nif"));

        Built.States()["dress"].ShouldBe(BuiltState.Broken);
        Place(("dress", "1", ["meshes/d_0.nif", "meshes/d_1.nif"])).ShouldBeEmpty();
        Built.States()["dress"].ShouldBe(BuiltState.Whole);
    }

    [Fact]
    public void NothingIsPutOverFilesThatAreNotItsOwnOrOfAnotherPart()
    {
        Place(("dress", "1", ["meshes/d.nif"]));
        _tree.File("mod/meshes/theirs.nif", "theirs");

        // on a file system that ignores case its first name is already the one in the way
        var inTheWay = OperatingSystem.IsLinux() ? "meshes/d.nif" : "meshes/D.nif";
        Place(("hat", "1", ["meshes/theirs.nif"]), ("cape", "1", ["meshes/D.nif", "meshes/d.nif"])).ShouldBe([new NotOurs("meshes/theirs.nif"), new NotOurs(inTheWay)]);
        Place(("a", "1", ["meshes/new.nif"]), ("b", "1", ["meshes/NEW.nif"])).ShouldBe([new NotOurs("meshes/NEW.nif")]);

        Read("meshes/theirs.nif").ShouldBe("theirs");
        Read("meshes/d.nif").ShouldBe("dress 1 meshes/d.nif");
    }

    [Fact]
    public void AFolderOfSomeoneElsesFilesIsRefused()
    {
        _tree.File("mod/meshes/theirs.nif", "theirs");

        Place(("dress", "1", ["meshes/d.nif"])).ShouldBe([new ForeignFolder(Mod)]);

        Files().ShouldBe(["meshes/theirs.nif"]);
    }

    /// <summary>The steps of a swap are files taken away, then put in; the mod is left as it is after each in turn.</summary>
    [Fact]
    public void StoppedAfterAnyStepEachPartIsAsItWasOrAsItWasToBeOrGoneAndNeverMixed()
    {
        string[] dress = ["meshes/d_0.nif", "meshes/d_1.nif"];
        for (var step = 0; step <= 6; step++)
        {
            Directory.CreateDirectory(Mod);
            Directory.Delete(Mod, recursive: true);
            Place(("dress", "1", [.. dress, "meshes/d.tri"]), ("boots", "1", ["meshes/b.nif"]), ("hat", "1", ["meshes/h.nif"]));
            var old = Built.Parts;
            var (made, changes) = Make(("dress", "2", dress), ("boots", null, []), ("cape", "1", ["meshes/c.nif"]));
            var next = old.Where(p => p.Key == "hat").Concat(changes.Where(c => c.Value is not null).Select(c => KeyValuePair.Create(c.Key, c.Value!))).ToDictionary();
            BuiltRecord.Write(Path.Combine(Mod, BuiltMod.Journal), next);
            List<Action> steps =
            [
                () => File.Delete(Path.Combine(Mod, "meshes/d.tri")),
                () => File.Delete(Path.Combine(Mod, "meshes/b.nif")),
                .. dress.Append("meshes/c.nif").Select(f => (Action)(() => File.Move(Path.Combine(made, f), Path.Combine(Mod, f), overwrite: true))),
                () => BuiltRecord.Write(Path.Combine(Mod, BuiltMod.Record), next),
            ];
            steps.Take(step).ToList().ForEach(s => s());
            _tree.File($"mod/meshes/.d_0.nif.{Guid.NewGuid():N}.partial", "half");

            Built.Repair();

            var parts = Built.Parts;
            parts["hat"].ShouldBe(old["hat"]);
            parts.ShouldAllBe(p => p.Value.Equals(old.GetValueOrDefault(p.Key)) || p.Value.Equals(next.GetValueOrDefault(p.Key)), $"step {step}");
            Built.States().Values.ShouldAllBe(s => s == BuiltState.Whole, $"step {step}");
            Files().ShouldBe(parts.Values.SelectMany(p => p.Files.Keys).Order(StringComparer.Ordinal), $"step {step}");
            parts.GetValueOrDefault("dress")?.Recipe.ShouldBe(step == 0 ? "1" : "2", $"step {step}");
            parts.ContainsKey("dress").ShouldBe(step is 0 or >= 4, $"step {step}");
        }
    }

    [Fact]
    public void APartCanTakeOverFilesAnotherGivesUpAndKeepsThoseOfItsOwnThatWereNotMadeAgain()
    {
        Place(("dress", "1", ["meshes/d_0.nif", "meshes/d_1.nif"]), ("patched", "1", ["meshes/p.nif", "meshes/q.nif"]));
        var old = Built.Parts;
        var (made, changes) = Make(("patched", "2", ["meshes/d_0.nif", "meshes/q.nif"]));
        changes["dress"] = old["dress"] with { Files = old["dress"].Files.Where(f => f.Key != "meshes/d_0.nif").ToDictionary() };
        changes["patched"] = changes["patched"]! with { Files = changes["patched"]!.Files.Append(KeyValuePair.Create("meshes/p.nif", old["patched"].Files["meshes/p.nif"])).ToDictionary() };

        Built.Place(Project, made, changes).ShouldBeEmpty();

        (Read("meshes/d_0.nif"), Read("meshes/d_1.nif")).ShouldBe(("patched 2 meshes/d_0.nif", "dress 1 meshes/d_1.nif"));
        (Read("meshes/p.nif"), Read("meshes/q.nif")).ShouldBe(("patched 1 meshes/p.nif", "patched 2 meshes/q.nif"));
        Built.States().Values.ShouldAllBe(s => s == BuiltState.Whole);

        // given up only where that is sure to happen
        File.WriteAllText(Path.Combine(Mod, "meshes/d_1.nif"), "by hand");
        Place(("patched", "3", ["meshes/d_1.nif"]), ("dress", null, [])).ShouldBe([new NotOurs("meshes/d_1.nif"), new BuiltFileEdited("meshes/d_1.nif")]);
        Read("meshes/d_1.nif").ShouldBe("by hand");
    }

    [Fact]
    public void ChangesThatGoTogetherAreAllLeftWhenOneCannotBeMade()
    {
        Place(("dress", "1", ["meshes/d.nif"]));
        _tree.File("mod/meshes/theirs.nif", "theirs");
        var (made, changes) = Make(("dress", "2", ["meshes/d.nif"]), ("hat", "1", ["meshes/theirs.nif"]));

        Built.Place(Project, made, changes, together: true).ShouldBe([new NotOurs("meshes/theirs.nif")]);

        Read("meshes/d.nif").ShouldBe("dress 1 meshes/d.nif");
        Built.Parts.Keys.ShouldBe(["dress"]);
    }

    [Fact]
    public void ATakeoverStoppedAfterAnyStepLeavesNoFileThatBelongsToNoPart()
    {
        string[] patched = ["meshes/d_0.nif", "meshes/r.nif"];
        for (var step = 0; step <= 3; step++)
        {
            Directory.CreateDirectory(Mod);
            Directory.Delete(Mod, recursive: true);
            Place(("dress", "1", ["meshes/d_0.nif", "meshes/d_1.nif"]));
            var dress = Built.Parts["dress"];
            var (made, changes) = Make(("patched", "1", patched));
            var next = new Dictionary<string, BuiltPart> { ["dress"] = dress with { Files = dress.Files.Where(f => f.Key != "meshes/d_0.nif").ToDictionary() }, ["patched"] = changes["patched"]! };
            BuiltRecord.Write(Path.Combine(Mod, BuiltMod.Journal), next);
            List<Action> steps =
            [
                .. patched.Select(f => (Action)(() => File.Move(Path.Combine(made, f), Path.Combine(Mod, f), overwrite: true))),
                () => BuiltRecord.Write(Path.Combine(Mod, BuiltMod.Record), next),
            ];
            steps.Take(step).ToList().ForEach(s => s());

            Built.Repair();

            Built.States().Values.ShouldAllBe(s => s == BuiltState.Whole, $"step {step}");
            Files().ShouldBe(Built.Parts.Values.SelectMany(p => p.Files.Keys).Order(StringComparer.Ordinal), $"step {step}");
            Built.Parts.ContainsKey("patched").ShouldBe(step >= 2, $"step {step}");
        }
    }

    [Fact]
    public void AStoppedSwapIsSettledByTheNextOne()
    {
        Place(("dress", "1", ["meshes/d.nif"]));
        BuiltRecord.Write(Path.Combine(Mod, BuiltMod.Journal), new Dictionary<string, BuiltPart>());
        File.Delete(Path.Combine(Mod, "meshes/d.nif"));

        Place(("boots", "1", ["meshes/b.nif"])).ShouldBeEmpty();

        Built.Parts.Keys.ShouldBe(["boots"]);
        File.Exists(Path.Combine(Mod, BuiltMod.Journal)).ShouldBeFalse();
    }

    private IReadOnlyList<Contract.Problem> Place(params (string Key, string? Recipe, string[] Files)[] parts)
    {
        var (made, changes) = Make(parts);
        return Built.Place(Project, made, changes);
    }

    // a null recipe takes the part out
    private (string Made, Dictionary<string, BuiltPart?> Changes) Make(params (string Key, string? Recipe, string[] Files)[] parts)
    {
        var made = $"made{++_made}";
        Directory.CreateDirectory(_tree.Path(made));
        return (_tree.Path(made), parts.ToDictionary(p => p.Key, p => p.Recipe is null ? null : new BuiltPart(p.Recipe, p.Files.ToDictionary(f => f, f =>
        {
            _tree.File($"{made}/{f}", $"{p.Key} {p.Recipe} {f}");
            return LayerFile.Of(_tree.Path($"{made}/{f}"));
        }))));
    }

    private string Read(string path) => File.ReadAllText(Path.Combine(Mod, path));

    private IEnumerable<string> Files() =>
        Directory.EnumerateFiles(Mod, "*", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(Mod, f).Replace('\\', '/')).Where(f => !f.StartsWith(".patchstudio", StringComparison.Ordinal)).Order(StringComparer.Ordinal);
}
