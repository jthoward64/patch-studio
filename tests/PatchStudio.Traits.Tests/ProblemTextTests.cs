// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Documents;
using PatchStudio.Core.Export;
using PatchStudio.Core.Import;
using PatchStudio.Core.Modlists.LoadOrder;
using PatchStudio.Core.Modlists.ModManagers;
using PatchStudio.Core.Modlists.VirtualFiles;
using PatchStudio.Core.NpcAppearance;
using PatchStudio.Core.Patchers;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using Shouldly;

namespace PatchStudio.Tests.Traits;

public sealed class ProblemTextTests
{
    private static readonly FormKey Sword = FormKey.Factory("000800:Skyrim.esm");
    private static readonly FormKey Guild = FormKey.Factory("000801:Skyrim.esm");
    private static readonly WriterInfo Kid = new("kid", "KID");

    private static readonly Problem[] Every =
    [
        new PatcherText("as the patcher says"), new NotWritable(Sword), new RecordNotFound(Sword), new CannotOverride(Sword, "Cell"), new LinkCleared(Sword),
        .. Enum.GetValues<PluginProblem>().Select(p => new NeededPluginNotLoading(new Plugin(ModKey.FromFileName("Armory.esp"), true, null, null, p, ModKey.FromFileName("Base.esm")))),
        new ModlistStillChanging(),
        new NotOurs("Out.esp"), new BuiltFileEdited("meshes/a.nif"), new FaceChoiceGone(Sword, Sword.ModKey), new FaceAlreadyLoads(Sword, Sword.ModKey), new FaceLinkMissing(Sword, Guild), new FaceRaceKept(Sword, Guild, "Faces"), new FaceLinkCleared(Sword, Guild, "Faces"), new FaceGenMissing(Sword, "Faces"), new FaceGenMissing(Sword, null), new LayerFileGone("meshes/a.nif"), new LayerFileChanged("meshes/a.nif"), new ForeignFolder("/mods/Heavy"), new SpriggitFailed("Out.esp", "bad"), .. Enum.GetValues<UnexpressedCause>().Select(c => new Unexpressible(new Edit(Sword, new AddEntry(RecordList.Factions, Guild, 1)), c)),
        new NeedsPlugin(new Edit(Sword, new SetName("Blade"))), new FromWriter(Kid, new NotWritable(Sword)), new WriterFailed(Kid, new Failed("disk full")), new Failed("Access denied"), new NoSession(), new NotInDataFolder("meshes/a.nif"),
        new PatcherAssemblyMissing("patchers/Kid/Kid.dll"), new NoPatcherExported("Kid"), new SeveralPatchersExported("Kid"), new ContractMismatch("Kid", 5, 6),
        new NotWellFormed("a.xml", "bad"), new WrongRoot("a.xml", "project", "modlists"), new NoVersion("a.xml"), new FailsSchema("a.xml", 3, 7, "bad"), new WrittenByNewer("a.xml"), new NotAProject("a"), new NotEmpty("a"), new ProjectFolderGone("a"), new ProjectFilesChanged("a.xml"),
        .. Enum.GetValues<DocumentPart>().Select(p => new UnreadablePart("a.xml", p)),
        new UnknownKeywords(["Nowhere", "Gone"]), new RuleChangesNothing(), new NoGamePath("P"), new IniKeyMissing("ModOrganizer.ini", "gamePath"), new DriveNeedsPrefix('c'), new UnsupportedGame("Morrowind"),
        .. Enum.GetValues<FileKind>().SelectMany(k => Enum.GetValues<FileFault>().Select(f => new UnreadableFile(k == FileKind.Ba2 ? "a.ba2" : null, k, f, 7))),
        new RuleAcrossWriters(3, [Kid, new WriterInfo("esp", "Plugin")]), new RuleAsMatchedNow(3, Kid),
        .. Enum.GetValues<RuleSplitReason>().Select(r => new RuleRecordByRecord(3, Kid, r, 2)),
        new RuleReadsDifferently(3, Kid, [new EffectHasKeyword(new KeywordForm(Guild))], [new DefinedIn("Dawnguard.esm", TextCase.Exact)]),
        new TraitMissing("sakr:Heavy"), new TraitsFailed("Kid", Sword, "Weapon", new Failed("bad trait")), new LayerCannotExpress("Keywords", Kid, [new Edit(Sword, new SetName("Blade"))]), new LayerSupersedes("SkyPatcher", [new Superseded(SupersededKind.File, "SKSE/Plugins/SkyPatcher/armor/a.ini", SupersededReason.Imported) { Mod = "Tweaks" }], 3), new WrittenFilesDiffer("Keywords", ["a_KID.ini"]), new GeneratedKeepsType("Run", Kid),
        new PluginsAfterProject(ModKey.FromFileName("Armor Patch.esp"), [ModKey.FromFileName("Later.esp")]), new RecordGone(Sword), new RuleWithoutTargets(), new CannotCreate(Sword, "PS_Den", "Location"), new PrecombinedEdits([Sword], 1), new CellsSkipped("Previs", [Sword], [Sword.ModKey]), new CellsSkipped("Previs", [Sword], []),
        .. Enum.GetValues<UnreadKind>().Select(k => new FrameworkLinesUnread("SPID", k, [new(k, "no such form", [new("a_DISTR.ini", 3)])])), new PatcherNotOpened("Kid", new Failed("Access denied")),
        .. Enum.GetValues<CarriedKind>().Select(k => new Carried("Armor", new CarriedChange(k, "Weight"), 2)),
    ];

    [Fact]
    public void WordsEveryKindOfProblem()
    {
        Type[] assemblies = [typeof(Problem), typeof(Exporter)];
        var kinds = assemblies.SelectMany(a => a.Assembly.GetTypes()).Where(t => t.IsSubclassOf(typeof(Problem)) && !t.IsAbstract).ToHashSet();
        Every.Select(p => p.GetType()).ToHashSet().ShouldBe(kinds, ignoreOrder: true);

        foreach (var problem in Every)
        {
            var text = ProblemText.Of(problem, form => form == Sword ? "Iron Sword" : "Thieves Guild");
            text.ShouldNotBeNullOrWhiteSpace();
            text.ShouldNotContain(problem.GetType().Name, Case.Sensitive);
        }
    }

    [Fact]
    public void NamesTheRecordAndChangeAndTheWriterThatReportedIt()
    {
        static string Name(FormKey form) => form == Sword ? "Iron Sword" : "Thieves Guild";

        ProblemText.Of(new FromWriter(Kid, new Unexpressible(new Edit(Sword, new AddEntry(RecordList.Factions, Guild, 1)), UnexpressedCause.NotByFormat)), Name)
            .ShouldBe($"KID: Iron Sword: {ChangeText.Of(new AddEntry(RecordList.Factions, Guild, 1), Name)}: not supported by the selected format; choose another format for this kind of change if available");
        ProblemText.Of(new RecordGone(Sword)).ShouldBe($"Record {Sword}: no longer in the modlist; project changes to it are skipped");
        ProblemText.Of(new CannotCreate(Sword, "PS_Den", "Location")).ShouldBe("PS_Den: not created; Location records cannot be created in a plugin");
    }

    [Fact]
    public void AFrameworksUnreadLinesAreCountedOnceEachHoweverManyReasonsTheyHave() =>
        ProblemText.Of(new FrameworkLinesUnread("SPID", UnreadKind.Skipped, [
                new(UnreadKind.Skipped, "bad filter", [new("a_DISTR.ini", 3), new("a_DISTR.ini", 4)]), new(UnreadKind.Skipped, "no such form", [new("a_DISTR.ini", 3)]),
            ]))
            .ShouldBe("SPID skips some rules (2).");

    [Fact]
    public void WhatALayerSupersedesIsNamedWithTheModInstallingItWhenOneDoes() =>
        ProblemText.Of(new LayerSupersedes("Imported", [
                new Superseded(SupersededKind.File, "a_KID.ini", SupersededReason.Imported) { Mod = "Tweaks" },
                new Superseded(SupersededKind.Plugin, "Patch.esp", SupersededReason.Imported),
            ], 3))
            .ShouldBe("Layer Imported: the files it was imported from are still active, so their changes apply twice on 3 records. Disable them in the mod manager: "
                + Punctuation.List(["a_KID.ini in Tweaks", "Patch.esp"]));

    [Fact]
    public void AnEarlierOutputALayerMakesAnewIsNamedByItsMod() =>
        ProblemText.Of(new LayerSupersedes("LOD", [new Superseded(SupersededKind.Mod, "DynDOLOD Output", SupersededReason.EarlierOutput)], 0))
            .ShouldBe("Layer LOD: the earlier output that this layer replaces is still active. Disable it in the mod manager: DynDOLOD Output");

    [Fact]
    public void AGroupPluginAlsoHoldingPatchersTheProjectLacksNamesThem() =>
        ProblemText.Of(new LayerSupersedes(
                "Sorcerer",
                [new Superseded(SupersededKind.Plugin, "Synthesis Gameplay.esp", SupersededReason.EarlierOutput) { Mod = "Synthesis Output", Lacking = ["SynWeaponKeywords", "Apothecary"] }],
                0))
            .ShouldBe("Layer Sorcerer: the earlier output that this layer replaces is still active. Disable it in the mod manager: Synthesis Gameplay.esp in Synthesis Output (also contains output from patchers that have no layer in this project: "
                + Punctuation.List(["SynWeaponKeywords", "Apothecary"]) + ")");

    [Fact]
    public void AFileFailingItsSchemaIsNamedWithTheLineAndColumnWhereItFailsWhenKnown()
    {
        ProblemText.Of(new FailsSchema("project.patchstudio", 12, 5, "bad")).ShouldBe(Punctuation.Labeled("project.patchstudio:12:5", "bad"));
        ProblemText.Of(new FailsSchema("project.patchstudio", 0, 0, "bad")).ShouldBe(Punctuation.Labeled("project.patchstudio", "bad"));
    }

    [Fact]
    public void AnEditLeftOutSaysWhyForEachCause() =>
        Enum.GetValues<UnexpressedCause>().Select(c => ProblemText.Of(new Unexpressible(new Edit(Sword, new SetName("Blade")), c))).Distinct().Count()
            .ShouldBe(Enum.GetValues<UnexpressedCause>().Length);

    [Fact]
    public void ARuleReadDifferentlyNamesTheTestsOnlyOneSideMakes() =>
        ProblemText.Of(
                new RuleReadsDifferently(
                    3, Kid, [new HasKeyword(new KeywordForm(Guild)), new TextMatches(TextSource.Name, TextMatch.Equals, "Guard", TextCase.AsciiInsensitive)],
                    [new DefinedIn("Dawnguard.esm", TextCase.Exact)]),
                form => form == Guild ? "GuildKeyword" : "?")
            .ShouldBe(
                "Rule matching 3 records: KID reads the filter differently; it matches the same records now, but may match different ones among records added later; "
                + "also tested in game: has keyword GuildKeyword, name is \"Guard\"; not tested in game: defined in Dawnguard.esm, matching case");

    [Fact]
    public void ATestOnALinkedRecordNamesTheLink() =>
        FilterText.Of(new LinkedRecord(RecordLink.Race, "Race", new HasKeyword(new KeywordForm(Guild))), _ => "GuildKeyword")
            .ShouldBe($"{RecordLabels.Link(RecordLink.Race)}: has keyword GuildKeyword");

    [Fact]
    public void FindsEveryFormTheProblemsName() =>
        ProblemText.Forms([new FromWriter(Kid, new Unexpressible(new Edit(Sword, new AddEntry(RecordList.Factions, Guild, 1)), UnexpressedCause.NotByFormat)), new NotOurs("Out.esp")])
            .ShouldBe([Sword, Guild], ignoreOrder: true);
}
