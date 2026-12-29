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

/// <summary>What a BodySlide layer has built, kept with the project like any other part of a layer.</summary>
public sealed class OutfitChoicesTests
{
    private static readonly OutfitId Dress = new("women/a.osp", "Dress & \"Co\"");

    private static OutfitChoices Choices => new()
    {
        Groups = new HashSet<string> { "3BA", "Vanilla" },
        Bodies = new HashSet<BodyType>(Enum.GetValues<BodyType>()),
        Outfits = new HashSet<OutfitId> { Dress, new("b.osp", "Boots") },
        Preset = new("p.xml", "Slim"),
        Morphs = true,
    };

    private static OutfitSettings Settings => new()
    {
        Preset = new("p.xml", "Slim"),
        Morphs = true,
        Sliders = new Dictionary<string, SliderValue> { ["Waist"] = new(12.5f, null), ["Arms & \"Legs\""] = new(0, -30) },
        Zaps = new Dictionary<string, bool> { ["Belt"] = true, ["Hood"] = false },
    };

    private static OutfitChoices Custom(OutfitSettings settings) => new() { Custom = new Dictionary<OutfitId, OutfitSettings> { [Dress] = settings, [new("b.osp", "Boots")] = new() } };

    [Fact]
    public void TheyAreSavedAndReadBackAndOnlyTheirLayersFileIsWrittenWhenTheyChange()
    {
        using var tree = new TempTree();
        var path = tree.Path("P");
        var project = LayerOperations.Choose(With(OutfitChoices.None), "b", Choices);

        ProjectFolder.Create(path, project);
        var read = ProjectFolder.Load(path).Unwrap().Project;

        read.SameAs(project).ShouldBeTrue();
        read.Layers.First(l => l.Id == "b").Settings.ShouldBe(Choices);
        var manifest = File.GetLastWriteTimeUtc(Path.Combine(path, "project.xml"));
        ProjectFolder.Save(path, LayerOperations.Choose(read, "b", Choices with { Morphs = false }));

        ProjectFolder.Load(path).Unwrap().Project.Layers.First(l => l.Id == "b").Settings.ShouldBe(Choices with { Morphs = false });
        File.GetLastWriteTimeUtc(Path.Combine(path, "project.xml")).ShouldBe(manifest);
    }

    [Fact]
    public void ACustomLayersSettingsAreSavedAndReadBack() => SavedAndRead(Custom(Settings)).ShouldBe(Custom(Settings));

    [Fact]
    public void ALayerWithNothingChosenYetStaysTheBodySlideLayerItIs()
    {
        SavedAndRead(OutfitChoices.None).ShouldBe(OutfitChoices.None);
        SavedAndRead(OutfitChoices.NoneCustom).ShouldBe(OutfitChoices.NoneCustom);
    }

    private static OutfitChoices? SavedAndRead(OutfitChoices choices)
    {
        using var tree = new TempTree();
        ProjectFolder.Create(tree.Path("P"), With(choices));
        return ProjectFolder.Load(tree.Path("P")).Unwrap().Project.Layers.First(l => l.Id == "b").Settings as OutfitChoices;
    }

    [Fact]
    public void EachDifferenceCounts()
    {
        OutfitChoices[] others =
        [
            Choices with { Morphs = false },
            Choices with { Preset = null },
            Choices with { Groups = new HashSet<string> { "3BA", "Other" } },
            Choices with { Bodies = new HashSet<BodyType> { BodyType.Cbbe } },
            Choices with { Outfits = new HashSet<OutfitId> { Dress } },
            Choices with { Custom = new Dictionary<OutfitId, OutfitSettings>() },
        ];
        OutfitSettings[] settings =
        [
            Settings with { Morphs = false },
            Settings with { Preset = null },
            Settings with { Sliders = new Dictionary<string, SliderValue> { ["Waist"] = new(12.5f, null), ["Arms & \"Legs\""] = new(0, 30) } },
            Settings with { Zaps = new Dictionary<string, bool> { ["Belt"] = false, ["Hood"] = false } },
        ];

        others.ShouldAllBe(o => o != Choices);
        Choices.ShouldBe(Choices);
        settings.ShouldAllBe(s => Custom(s) != Custom(Settings));
        Custom(Settings).ShouldBe(Custom(Settings));
    }

    [Fact]
    public void ChangingThemIsUndoneAndRedoneAndTheLayerTakesNoEdits()
    {
        using var tree = new TempTree();
        var session = new ProjectSession(GameData.Load(TestAmethyst.Profile(tree, "")), With(OutfitChoices.None), tree.Path("project"), []);
        session.Activate("b");
        OutfitChoices? Now() => session.Project.Layers.First(l => l.Id == "b").Settings as OutfitChoices;

        session.Edit(p => LayerOperations.Choose(p, "b", Choices));
        Now().ShouldBe(Choices);
        session.Undo();
        Now().ShouldBe(OutfitChoices.None);
        session.Redo();
        Now().ShouldBe(Choices);

        Should.Throw<InexpressibleStepException>(() => session.Do([new AddRule(Rule.For(new Edit(FormKey.Factory("000801:Base.esm"), new SetName("Boots"))))])).Generated.ShouldBeTrue();
    }

    private static Project With(OutfitChoices choices) =>
        new("P", null, [new RulesLayer("hand", "Hand", EspWriter.Id), new RulesLayer("b", "Bodies", EspWriter.Id) { Settings = choices }], [new LayerItem("hand"), new LayerItem("b")]);
}
