// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Projects;

/// <summary>The faces an NPC Appearance layer gives, kept with the project like any other part of a layer.</summary>
public sealed class NpcFaceChoicesTests
{
    private static readonly FormKey Piper = FormKey.Factory("002F1E:Fallout4.esm");
    private static readonly FormKey Nick = FormKey.Factory("002F25:Fallout4.esm");
    private static readonly FormKey Cait = FormKey.Factory("079305:Fallout4.esm");

    private static NpcFaceChoices Choices => new()
    {
        Chosen = new Dictionary<FormKey, NpcFaceChoice>
        {
            [Piper] = new(ModKey.FromFileName("NPC Visuals CR.esp"), "Fens Sheriff's Department - Bleachers 2 FaceGen"),
            [Nick] = new(ModKey.FromFileName("HighPoly_Base.esp")),
            [Cait] = new(ModKey.FromFileName("NPC Visuals CR.esp")) { Donor = Piper, TakesRace = false },
        },
        Mods = new Dictionary<string, FaceModSettings>
        {
            ["NPC Visuals & \"CR\""] = new() { KeepAsMaster = true, Added = new HashSet<string> { "Race", "DefaultOutfit" }, Removed = new HashSet<string> { "Weight" } },
            ["High Poly NPC Patches"] = FaceModSettings.Default,
        },
    };

    [Fact]
    public void TheyAreSavedAndReadBackAndOnlyTheirLayersFileIsWrittenWhenTheyChange()
    {
        using var tree = new TempTree();
        var path = tree.Path("P");
        var project = LayerOperations.Choose(With(NpcFaceChoices.None), "f", Choices);

        ProjectFolder.Create(path, project);
        var read = ProjectFolder.Load(path).Unwrap().Project;

        read.SameAs(project).ShouldBeTrue();
        read.Layers.First(l => l.Id == "f").Settings.ShouldBe(Choices);
        var manifest = File.GetLastWriteTimeUtc(Path.Combine(path, "project.xml"));
        var fewer = Choices with { Chosen = new Dictionary<FormKey, NpcFaceChoice> { [Nick] = new(ModKey.FromFileName("Fallout4.esm")) } };
        ProjectFolder.Save(path, LayerOperations.Choose(read, "f", fewer));

        ProjectFolder.Load(path).Unwrap().Project.Layers.First(l => l.Id == "f").Settings.ShouldBe(fewer);
        File.GetLastWriteTimeUtc(Path.Combine(path, "project.xml")).ShouldBe(manifest);
    }

    [Fact]
    public void AModLeftAsItIsTakenIsNotWrittenAndReadsBackAsTheDefault()
    {
        var read = SavedAndRead(Choices).ShouldNotBeNull();

        read.Mods.Keys.ShouldBe(["NPC Visuals & \"CR\""]);
        read.SettingsOf("High Poly NPC Patches").ShouldBe(FaceModSettings.Default);
        read.SettingsOf("npc visuals & \"cr\"").KeepAsMaster.ShouldBeTrue();
    }

    [Fact]
    public void ALayerWithNothingChosenYetStaysTheNpcAppearanceLayerItIs() => SavedAndRead(NpcFaceChoices.None).ShouldBe(NpcFaceChoices.None);

    [Fact]
    public void EachDifferenceCounts()
    {
        var mod = Choices.Mods["NPC Visuals & \"CR\""];
        NpcFaceChoices[] others =
        [
            Choices with { Chosen = new Dictionary<FormKey, NpcFaceChoice> { [Piper] = Choices.Chosen[Piper], [Nick] = new(ModKey.FromFileName("Other.esp")) } },
            Choices with { Chosen = new Dictionary<FormKey, NpcFaceChoice> { [Piper] = Choices.Chosen[Piper] with { FaceGenMod = null }, [Nick] = Choices.Chosen[Nick] } },
            Choices with { Chosen = new Dictionary<FormKey, NpcFaceChoice> { [Piper] = Choices.Chosen[Piper] } },
            Choices with { Mods = new Dictionary<string, FaceModSettings> { ["NPC Visuals & \"CR\""] = mod with { KeepAsMaster = false } } },
            Choices with { Mods = new Dictionary<string, FaceModSettings> { ["NPC Visuals & \"CR\""] = mod with { Added = new HashSet<string> { "Race" } } } },
            Choices with { Mods = new Dictionary<string, FaceModSettings> { ["NPC Visuals & \"CR\""] = mod with { Removed = new HashSet<string>() } } },
        ];

        others.ShouldAllBe(o => o != Choices);
        Choices.ShouldBe(Choices);
        (Choices with { Mods = new Dictionary<string, FaceModSettings>(StringComparer.OrdinalIgnoreCase) { ["NPC Visuals & \"CR\""] = mod } }).ShouldBe(Choices);
    }

    [Fact]
    public void ChangingThemIsUndoneAndRedoneAndTheLayerTakesNoEdits()
    {
        using var tree = new TempTree();
        var session = new ProjectSession(GameData.Load(TestAmethyst.Profile(tree, "")), With(NpcFaceChoices.None), tree.Path("project"), []);
        session.Activate("f");
        NpcFaceChoices? Now() => session.Project.Layers.First(l => l.Id == "f").Settings as NpcFaceChoices;

        session.Edit(p => LayerOperations.Choose(p, "f", Choices));
        Now().ShouldBe(Choices);
        session.Undo();
        Now().ShouldBe(NpcFaceChoices.None);
        session.Redo();
        Now().ShouldBe(Choices);

        Should.Throw<InexpressibleStepException>(() => session.Do([new AddRule(Rule.For(new Edit(FormKey.Factory("000801:Base.esm"), new SetName("Piper"))))])).Generated.ShouldBeTrue();
        LayerOperations.FirstActive(session.Project).ShouldBe("hand");
    }

    private static NpcFaceChoices? SavedAndRead(NpcFaceChoices choices)
    {
        using var tree = new TempTree();
        ProjectFolder.Create(tree.Path("P"), With(choices));
        return ProjectFolder.Load(tree.Path("P")).Unwrap().Project.Layers.First(l => l.Id == "f").Settings as NpcFaceChoices;
    }

    private static Project With(NpcFaceChoices choices) =>
        new("P", null, [new RulesLayer("hand", "Hand", EspWriter.Id), new RulesLayer("f", "NPC Appearance", EspWriter.Id) { Settings = choices }], [new LayerItem("hand"), new LayerItem("f")]);
}
