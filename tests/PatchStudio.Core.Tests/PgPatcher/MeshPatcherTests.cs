// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.BodySlide;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Projects;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Tests.BodySlide;
using PatchStudio.PgPatcher;
using PatchStudio.Tools;
using Shouldly;

namespace PatchStudio.Core.Tests.PgPatcher;

/// <summary>Runs with a script in PGPatcher's place, which reads the settings and data it is handed, updates its last output, and waits for ever once done
/// as PGPatcher does on its dialog.</summary>
public sealed class MeshPatcherTests : IDisposable
{
    private const string Mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
    private static readonly OutfitId Dress = new("a.osp", "Dress");
    private readonly BodySlideMods _mods = new();
    private readonly FormKey _lever;

    public MeshPatcherTests()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var lever = master.Activators.AddNew("Lever");
        (lever.Name, lever.Model) = ("Lever", new Model { File = "lever.nif" });
        _lever = lever.FormKey;
        Tree.Dir($"{Mods}/Mod");
        master.WriteToBinary(Tree.Path($"{Mods}/Mod/Base.esm"));
        Tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        Tree.File($"{Mods}/Mod/meshes/rock.nif", "rock");
        Tree.File($"{Mods}/Mod/meshes/plain.nif", "plain");
        _mods.Shape("Mod", "Shape/shape.nif");
        _mods.Sets("Mod", "a.osp", BodySlideMods.Set("Dress", "dress"));
        _mods.File("Mod", "SliderPresets/Slim.xml", """<SliderPresets><Preset name="Slim"><SetSlider name="Waist" size="big" value="40"/></Preset></SliderPresets>""");
        Patches("rock", "dress_0");
        Directory.CreateDirectory(Tree.Path("seen"));
        Tree.File("apps/PGPatcher/assets/a.txt", "asset");
        Program = Sh.Runnable(Tree.File("apps/PGPatcher/pgtools", $$"""
            #!/bin/sh
            [ -e assets/a.txt ] && [ "$1" = run ] || exit 1
            seen='{{Tree.Path("seen")}}'; world='{{Tree.Root}}'; mode=fresh; shift
            while [ $# -gt 0 ]; do
              case "$1" in --cfg) cfg=$2; shift ;; --log) log=$2; shift ;; --appdata) appdata=$2; shift ;; --documents) documents=$2; shift ;; --update) mode=update ;; esac
              shift
            done
            say() { echo "[2026-01-01 00:00:00.000] [$1] $2" >> "$log/PGPatcher.log"; }
            game=$(grep -o '"dir":"[^"]*"' "$cfg/settings.json" | head -1 | cut -d'"' -f4); out=$(grep -o '"dir":"[^"]*"' "$cfg/settings.json" | tail -1 | cut -d'"' -f4)
            echo "$mode" >> "$seen/runs"; cp "$cfg"/*.json "$game/Data/vortex.deployment.json" "$appdata/plugins.txt" "$documents/Skyrim.ini" "$seen"; cp "$game"/Data/*.es? "$seen"
            (cd "$game/Data" && find . -type f) > "$seen/files"
            [ -e "$world/refuse" ] && { echo "[2026-01-01 00:00:00.000] [critical] $(cat "$world/refuse")"; exit 1; }
            [ -e "$world/die" ] && exit 3
            [ -e "$game/Data/ParallaxGen_Diff.json" ] && { say critical "PGPatcher meshes exist"; exit 1; }
            say info "Mesh Patcher Progress: 1/2 [50%]"
            for name in $(cat "$world/patches"); do
              from="$game/Data/meshes/$name.nif"; to="$out/meshes/$name.nif"
              [ -e "$from" ] || { say error "no $name"; continue; }
              [ "$mode" = update ] && [ "$(cat "$to")" = "patched $(cat "$from")" ] && continue
              mkdir -p "$out/meshes"; echo "patched $(cat "$from")" > "$to"
            done
            [ -d "$out/meshes" ] && for f in "$out"/meshes/*.nif; do grep -qx "$(basename "$f" .nif)" "$world/patches" || rm "$f"; done
            [ -d "$world/made" ] && cp "$world/made/PGPatcher.esp" "$out"
            echo "$(date)" > "$out/PGPatcher_UpdateCache.bin"; echo '{}' > "$out/ParallaxGen_Diff.json"
            say info "PGPatcher took 1 seconds to complete"
            """));
        Helper = Sh.Runnable(Tree.File("helper", $$"""
            #!/bin/sh
            out=$(grep -o '"Output":"[^"]*"' "$1" | cut -d'"' -f4); n=0
            for path in $(grep -o '"Path":"[^"]*"' "$1" | cut -d'"' -f4); do
              echo "start $n" >> "$2"
              [ -e '{{Tree.Path("unbuildable")}}' ] && { echo "failed $n No mesh" >> "$2"; n=$((n + 1)); continue; }
              mkdir -p "$out/$(dirname "$path")"
              for w in 0 1; do echo "$(basename "$path") $w" > "$out/${path}_$w.nif"; done
              echo "built $n" >> "$2"; n=$((n + 1))
            done
            """));
    }

    private TempTree Tree => _mods.Tree;

    // builds an outfit as text, for PGPatcher's script to read
    private string Helper { get; }

    // patches every mesh the patches file names, as pgtools run would
    private string Program { get; }

    private string Mod => Tree.Path("out");

    public void Dispose() => _mods.Dispose();

    [Fact]
    public void MeshesOfTheModlistAndOfOutfitsBelowArePatchedOnceHoweverOftenItRunsAndTurningItOffGivesTheOutfitsBack()
    {
        var session = Open();

        Run(session).Files.ShouldBe(3);
        Meshes().ShouldBe(new Dictionary<string, string> { ["dress_0"] = "patched dress 0", ["rock"] = "patched rock" });
        BuildOutfits(session).ShouldBe(1);
        Meshes().ShouldBe(new Dictionary<string, string> { ["dress_0"] = "patched dress 0", ["dress_1"] = "dress 1", ["rock"] = "patched rock" });
        BuildOutfits(session).ShouldBe(0);
        Status(session).ShouldBe(new(true, 3, null, false, false, false, false));
        session.StalenessOf("m").Reasons.ShouldBeEmpty();
        var (rock, dress) = (File.GetLastWriteTimeUtc(MeshPath("rock")), File.GetLastWriteTimeUtc(MeshPath("dress_0")));

        Patches("rock", "dress_0", "dress_1");
        Run(session).Files.ShouldBe(4);
        Meshes().ShouldBe(new Dictionary<string, string> { ["dress_0"] = "patched dress 0", ["dress_1"] = "patched dress 1", ["rock"] = "patched rock" });
        (File.GetLastWriteTimeUtc(MeshPath("rock")), File.GetLastWriteTimeUtc(MeshPath("dress_0"))).ShouldBe((rock, dress));
        BuildOutfits(session).ShouldBe(0);
        Patches("rock");
        Run(session, fresh: true).Files.ShouldBe(2);
        Runs().ShouldBe(["fresh", "update", "fresh"]);
        BuildOutfits(session).ShouldBe(1);
        Meshes().ShouldBe(new Dictionary<string, string> { ["dress_0"] = "dress 0", ["dress_1"] = "dress 1", ["rock"] = "patched rock" });

        session.Edit(p => LayerOperations.SetEnabled(p, "m", false));
        BuildOutfits(session);
        Meshes().Keys.ShouldBe(["dress_0", "dress_1"]);
        Leftovers().ShouldBeEmpty();
    }

    [Fact]
    public void AnOutfitThatCannotBeBuiltIsNamedAndCallsForAnotherRunOnceItIs()
    {
        var session = Open();
        var broken = Tree.File("unbuildable");
        BuildOutfits(session).ShouldBe(0);

        Run(session).Unbuilt.ShouldBe(["Dress"]);
        Meshes().Keys.ShouldBe(["rock"]);
        BuildOutfits(session).ShouldBe(0);
        Status(session).Outfits.ShouldBeFalse();

        File.Delete(broken);
        BuildOutfits(session).ShouldBe(1);
        Status(session).Outfits.ShouldBeTrue();
        Run(session).Unbuilt.ShouldBeEmpty();
        Meshes()["dress_0"].ShouldBe("patched dress 0");
        Status(session).Outfits.ShouldBeFalse();
    }

    [Fact]
    public void AnOutfitThatFailedBeforeButIsBuiltForTheRunCallsForNoOther()
    {
        var session = Open();
        var broken = Tree.File("unbuildable");
        BuildOutfits(session).ShouldBe(0);
        File.Delete(broken);

        Run(session).Unbuilt.ShouldBeEmpty();

        Status(session).Outfits.ShouldBeFalse();
        BuildOutfits(session).ShouldBe(1);
        Status(session).Outfits.ShouldBeFalse();
    }

    [Fact]
    public void ItsRecordsAreTakenOverThoseOfTheLayersBelowAndItsTextureSetsStayTheSameFromRunToRun()
    {
        Tree.File("game/Skyrim_Default.ini", "[Archive]\nsResourceArchiveList=Skyrim - Misc.bsa, Skyrim - Interface.bsa\n");
        Plugin(0x800, "Renamed");
        var session = Open(new AddRule(new Edit(_lever, new SetName("Renamed"))));

        Run(session);

        File.ReadAllText(Tree.Path("seen/plugins.txt")).ShouldBe("*Base.esm\r\n*PatchStudioProject.esp\r\n");
        File.ReadAllText(Tree.Path("seen/Skyrim.ini")).ShouldBe("[Archive]\r\nsResourceArchiveList=Skyrim - Misc.bsa, Skyrim - Interface.bsa\r\nsResourceArchiveList2=\r\n");
        using (var seen = SkyrimMod.CreateFromBinaryOverlay(Tree.Path("seen/PatchStudioProject.esp"), SkyrimRelease.SkyrimSE))
        {
            seen.Activators.Single().Name!.String.ShouldBe("Renamed");
        }
        var set = Exported(session, "Renamed");
        Directory.EnumerateFiles(Mod, "PGPatcher*").ShouldBeEmpty();

        Plugin(0x955, "Renamed");
        Run(session);
        Exported(session, "Renamed").ShouldBe(set);

        // the name was the layer's below, so it is not PGPatcher's
        session.Edit(p => LayerOperations.SetEnabled(p, "r", false));
        Exported(session, "Lever").ShouldBe(set);
        session.StalenessOf("m").Reasons.ShouldContain(StaleReason.Records);
    }

    [Fact]
    public void TheModsAreToldInModOrderButForThosePlacedOtherwiseAndAnEarlierOutputIsLeftOut()
    {
        foreach (var mod in new[] { "Low", "High", "Off" })
        {
            Tree.File($"{Mods}/{mod}/textures/{mod}.dds", mod);
        }
        Tree.File($"{Mods}/Old/ParallaxGen_Diff.json", "{}");
        Tree.File($"{Mods}/Old/meshes/old.nif", "old");
        var session = Open("+Old\n+Off\n+High\n+Low\n+Mod\n", new MeshPatching
        {
            Options = new Dictionary<MeshOption, bool> { [MeshOption.TruePbr] = false, [MeshOption.HairFlowMap] = true },
            Never = ["*/trees/*"],
            Mods = [new("Low", ModPlace.Above, "High"), new("Off", ModPlace.Ignored), new("Gone", ModPlace.Below, "Low")],
        });

        Run(session).LeftOut.ShouldBe(["Old"]);

        var files = Json("vortex.deployment.json").GetProperty("files").EnumerateArray().ToDictionary(f => f.GetProperty("relPath").GetString()!, f => f.GetProperty("source").GetString()!);
        var rules = Json("modrules.json");
        (int Priority, bool Enabled) Rule(string file) => (rules.GetProperty(files[file]).GetProperty("priority").GetInt32(), rules.GetProperty(files[file]).GetProperty("enabled").GetBoolean());
        Rule(@"textures\High.dds").Priority.ShouldBeGreaterThan(Rule(@"meshes\rock.nif").Priority);
        Rule(@"textures\Low.dds").Priority.ShouldBeGreaterThan(Rule(@"textures\High.dds").Priority);
        Rule(@"meshes\dress_0.nif").Priority.ShouldBeGreaterThan(Rule(@"textures\Low.dds").Priority);
        (Rule(@"textures\Off.dds").Enabled, Rule(@"textures\Low.dds").Enabled).ShouldBe((false, true));
        File.ReadAllLines(Tree.Path("seen/files")).ShouldNotContain("./meshes/old.nif");
        var asked = Json("settings.json").GetProperty("params");
        (asked.GetProperty("shaderpatcher").GetProperty("truepbr").GetBoolean(), asked.GetProperty("shaderpatcher").GetProperty("parallax").GetBoolean(), asked.GetProperty("postpatcher").GetProperty("hairflowmap").GetBoolean())
            .ShouldBe((false, true, true));
        asked.GetProperty("processing").GetProperty("blocklist").EnumerateArray().Single().GetString().ShouldBe(@"*\trees\*");
    }

    [Fact]
    public void ARunThatFailsOrIsStoppedOrWouldReplaceAFileChangedByHandLeavesEverythingAsItWas()
    {
        var session = Open();
        Run(session);
        var (before, run) = (Meshes(), session.Project.Layers.Single(l => l.Id == "m").Run);
        Patches("rock", "plain");

        var refuse = Tree.File("refuse", "no GPU");
        var refused = Should.Throw<PatchFailedException>(() => Run(session));
        (refused.Failure, refused.Said).ShouldBe((PatchFailure.GaveUp, "no GPU"));
        File.Delete(refuse);
        var die = Tree.File("die", "");
        Should.Throw<PatchFailedException>(() => Run(session)).Failure.ShouldBe(PatchFailure.Stopped);
        File.Delete(die);
        using (var cancel = new CancellationTokenSource())
        {
            var stop = new Told(stage => { if (stage.Share is 0.5) { cancel.Cancel(); } });
            Tree.File("refuse", "");
            File.Delete(refuse);
            Tree.File("apps/PGPatcher/pgtools", "#!/bin/sh\necho '[x] [info] Progress: 1/2 [50%]' > \"$5/PGPatcher.log\"; sleep 600");
            Should.Throw<OperationCanceledException>(() => Patcher(session).Run("m", Mod, progress: stop, cancel: cancel.Token));
        }
        Tree.File("apps/PGPatcher/pgtools", "#!/gone\n");
        var broken = Should.Throw<PatchFailedException>(() => Run(session));
        // the .cmd in its place on Windows always starts
        if (!OperatingSystem.IsWindows())
        {
            broken.InnerException.ShouldBeOfType<ToolFailedException>().Failure.ShouldBe(ToolFailure.DidNotStart);
        }
        Meshes().ShouldBe(before);
        Status(session).Built.ShouldBeTrue();

        File.WriteAllText(MeshPath("rock"), "by hand");
        Should.Throw<ProblemException>(() => Run(session)).Problem.ShouldBe(new BuiltFileEdited("meshes/rock.nif"));
        Status(session).Edited.ShouldBe("meshes/rock.nif");
        session.Project.Layers.Single(l => l.Id == "m").Run.ShouldBe(run);
        Leftovers().ShouldBeEmpty();
    }

    [Fact]
    public void ALayerTellsWhatChangedSinceItRanAndFilesOfARunItDidNotTakeDoNotCount()
    {
        var session = Open();
        Patcher(session).Run("m", Mod, cancel: TestContext.Current.CancellationToken);
        Status(session).Built.ShouldBeFalse();
        session.FilesBelow().SelectMany(f => f.List.Keys).ShouldNotContain("meshes/rock.nif");

        Run(session);
        session.FilesBelow().SelectMany(f => f.List.Keys).ShouldContain("meshes/rock.nif");
        session.Edit(p => LayerOperations.Choose(p, "m", MeshPatching.Default with { Options = new Dictionary<MeshOption, bool> { [MeshOption.Parallax] = false } }));
        Status(session).Settings.ShouldBeTrue();
        session.Undo();
        Status(session).Settings.ShouldBeFalse();
        session.Edit(p => LayerOperations.Choose(p, "b", (OutfitChoices)p.Layers.Single(l => l.Id == "b").Settings! with { Morphs = true, Outfits = new HashSet<OutfitId>() }));
        Status(session).Outfits.ShouldBeTrue();
        session.Undo();
        File.Delete(MeshPath("rock"));
        Status(session).Broken.ShouldBeTrue();
        Run(session);
        Status(session).Broken.ShouldBeFalse();
    }

    [Fact]
    public void ALayersLastRunIsUpdatedOnlyWhileItsBuildDataIsKept()
    {
        var session = Open();
        Run(session);
        Run(session);
        var data = session.BuildData!;
        Directory.EnumerateFiles(data.Of("m")).Select(Path.GetFileName).ShouldContain("PGPatcher_UpdateCache.bin");

        data.KeepOnly(["r", "b", "m"]);
        Run(session);
        data.KeepOnly(["r", "b"]);
        Directory.Exists(data.Of("m")).ShouldBeFalse();
        Run(session);

        Runs().ShouldBe(["fresh", "update", "update", "fresh"]);
        Status(session).Broken.ShouldBeFalse();
    }

    [Fact]
    public void AProjectThatCachesNoBuildDataStartsEveryRunFromNothingAndKeepsItsLayersUpToDate()
    {
        var session = Open();
        Run(session);
        session.Edit(p => p with { CacheBuildData = false });
        Status(session).ShouldBe(new(true, 3, null, false, false, false, false));
        session.StalenessOf("m").Reasons.ShouldBeEmpty();
        session.DropBuildData(session.Project);

        Run(session).Files.ShouldBe(3);
        Run(session).Files.ShouldBe(3);
        Directory.Exists(session.BuildData!.Of("m")).ShouldBeFalse();
        session.Edit(p => p with { CacheBuildData = true });
        Run(session);
        session.DropBuildData(session.Project);
        Run(session);

        Runs().ShouldBe(["fresh", "fresh", "fresh", "fresh", "update"]);
    }

    [Fact]
    public void ASessionThatKeepsNothingStartsEveryRunFromNothing()
    {
        var session = Open("+Mod\n", MeshPatching.Default, caches: false);

        Run(session).Files.ShouldBe(3);
        Run(session).Files.ShouldBe(3);

        Runs().ShouldBe(["fresh", "fresh"]);
        Status(session).ShouldBe(new(true, 3, null, false, false, false, false));
        session.StalenessOf("m").Reasons.ShouldBeEmpty();
        Directory.Exists(Tree.Path("caches")).ShouldBeFalse();
        Leftovers().ShouldBeEmpty();
    }

    [Fact]
    public void ARunWritesNothingBesideTheProgram()
    {
        var before = Directory.EnumerateFiles(Tree.Path("apps"), "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal).ToList();

        Run(Open());

        Directory.EnumerateFiles(Tree.Path("apps"), "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal).ShouldBe(before);
    }

    private void Patches(params string[] meshes) => Tree.File("patches", string.Join('\n', meshes) + "\n");

    // the lever as it saw it, with a texture set of its own on the model
    private void Plugin(uint id, string name)
    {
        var made = new SkyrimMod(ModKey.FromFileName("PGPatcher.esp"), SkyrimRelease.SkyrimSE);
        var set = new TextureSet(new FormKey(made.ModKey, id), SkyrimRelease.SkyrimSE) { EditorID = "PG_set", Diffuse = "a.dds" };
        made.TextureSets.Add(set);
        made.Activators.Add(new Mutagen.Bethesda.Skyrim.Activator(_lever, SkyrimRelease.SkyrimSE)
        {
            EditorID = "Lever",
            Name = name,
            Model = new Model { File = "lever.nif", AlternateTextures = [new AlternateTexture { Name = "S", Index = 0, NewTexture = set.ToLink<ITextureSetGetter>() }] },
        });
        made.WriteToBinary(Path.Combine(Tree.Dir("made"), "PGPatcher.esp"));
    }

    private FormKey Exported(ProjectSession session, string name)
    {
        ExportRun.Write(session, ExportFormat.Plugin, new ExportFolder(Mod)).Problems.ShouldBeEmpty();
        using var written = SkyrimMod.CreateFromBinaryOverlay(Path.Combine(Mod, "P.esp"), SkyrimRelease.SkyrimSE);
        var (lever, set) = (written.Activators.Single(), written.TextureSets.Single());
        lever.Name!.String.ShouldBe(name);
        set.EditorID.ShouldBe("PG_set");
        lever.Model!.AlternateTextures!.Single().NewTexture.FormKey.ShouldBe(set.FormKey);
        return set.FormKey;
    }

    private ProjectSession Open(params ProjectAction[] below) => Open("+Mod\n", MeshPatching.Default, below);

    private ProjectSession Open(string modList, MeshPatching patching, params ProjectAction[] below) => Open(modList, patching, true, below);

    private ProjectSession Open(string modList, MeshPatching patching, bool caches, params ProjectAction[] below)
    {
        var session = new ProjectSession(
            _mods.Load(modList),
            new Project(
                "P", null,
                [
                    new RulesLayer("r", "Records", EspWriter.Id) { Rules = [.. below.OfType<AddRule>().Select(a => a.Rule)] },
                    new RulesLayer("b", "Bodies", EspWriter.Id) { Settings = new OutfitChoices { Preset = new("Slim.xml", "Slim"), Outfits = new HashSet<OutfitId> { Dress } } },
                    new RulesLayer("m", "Meshes", EspWriter.Id) { Settings = patching },
                ],
                [new LayerItem("r"), new LayerItem("b"), new LayerItem("m")]), Tree.Path("project"),
            [], options: SessionOptions.Default with { Caches = caches ? Tree.Path("caches") : null });
        session.Activate("m");
        return session;
    }

    private MeshPatcher Patcher(ProjectSession session) =>
        new(session, new PgPatcherProgram(Program), Outfits(session), Tree.Path("pg"));

    private OutfitBuilder Outfits(ProjectSession session) => new(session, Tree.Path("cache"), Helper);

    private PatchOutcome Run(ProjectSession session, bool fresh = false)
    {
        var outcome = Patcher(session).Run("m", Mod, fresh, cancel: TestContext.Current.CancellationToken);
        session.Rerun("m", outcome.Step);
        return outcome;
    }

    private int BuildOutfits(ProjectSession session)
    {
        var builder = Outfits(session);
        return builder.Build(builder.Status(Mod), Mod, cancel: TestContext.Current.CancellationToken).Built;
    }

    private static PatchStatus Status(ProjectSession session) => PatchStatus.Of(session, session.Project.Layers.Single(l => l.Id == "m"));

    private string MeshPath(string name) => Path.Combine(Mod, "meshes", name + ".nif");

    private Dictionary<string, string> Meshes() =>
        Directory.GetFiles(Path.Combine(Mod, "meshes")).Order(StringComparer.Ordinal).ToDictionary(f => Path.GetFileNameWithoutExtension(f), f => File.ReadAllText(f).Trim());

    private string[] Runs() => File.ReadAllLines(Tree.Path("seen/runs"));

    private JsonElement Json(string name)
    {
        using var read = JsonDocument.Parse(File.ReadAllText(Tree.Path($"seen/{name}")));
        return read.RootElement.Clone();
    }

    private IEnumerable<string> Leftovers() =>
        new[] { Tree.Path("pg/run"), Tree.Path("cache/runs"), Tree.Path("project/runs") }.Where(Directory.Exists).SelectMany(Directory.EnumerateFileSystemEntries);

    private sealed class Told(Action<(PatchStage Stage, double? Share)> told) : IProgress<(PatchStage Stage, double? Share)>
    {
        public void Report((PatchStage Stage, double? Share) value) => told(value);
    }
}
