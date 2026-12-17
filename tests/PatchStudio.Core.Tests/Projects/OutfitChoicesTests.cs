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
        Outfits = new HashSet<OutfitId> { Dress, new("b.osp", "Boots") },
        Preset = new("p.xml", "Slim"),
        Morphs = true,
        Zaps = new Dictionary<OutfitId, IReadOnlyDictionary<string, bool>> { [Dress] = new Dictionary<string, bool> { ["Belt"] = true, ["Hood"] = false } },
    };

    [Fact]
    public void TheyAreSavedAndReadBackAndOnlyTheirLayersFileIsWrittenWhenTheyChange()
    {
        using var tree = new TempTree();
        var path = tree.Path("P");
        var project = LayerOperations.Choose(With(OutfitChoices.None), "b", Choices);

        ProjectFolder.Save(path, project);
        var read = ProjectFolder.Load(path).Unwrap().Project;

        read.SameAs(project).ShouldBeTrue();
        read.Layers.First(l => l.Id == "b").Outfits.ShouldBe(Choices);
        var manifest = File.GetLastWriteTimeUtc(Path.Combine(path, "project.xml"));
        ProjectFolder.Save(path, LayerOperations.Choose(read, "b", Choices with { Morphs = false }));

        ProjectFolder.Load(path).Unwrap().Project.Layers.First(l => l.Id == "b").Outfits.ShouldBe(Choices with { Morphs = false });
        File.GetLastWriteTimeUtc(Path.Combine(path, "project.xml")).ShouldBe(manifest);
    }

    [Fact]
    public void ALayerWithNothingChosenYetStaysABodySlideLayer()
    {
        using var tree = new TempTree();
        ProjectFolder.Save(tree.Path("P"), With(OutfitChoices.None));

        ProjectFolder.Load(tree.Path("P")).Unwrap().Project.Layers.First(l => l.Id == "b").Outfits.ShouldBe(OutfitChoices.None);
    }

    [Fact]
    public void EachDifferenceCounts()
    {
        OutfitChoices[] others =
        [
            Choices with { Morphs = false },
            Choices with { Preset = null },
            Choices with { Groups = new HashSet<string> { "3BA", "Other" } },
            Choices with { Outfits = new HashSet<OutfitId> { Dress } },
            Choices with { Zaps = new Dictionary<OutfitId, IReadOnlyDictionary<string, bool>> { [Dress] = new Dictionary<string, bool> { ["Belt"] = false, ["Hood"] = false } } },
        ];

        others.ShouldAllBe(o => o != Choices);
        Choices.ShouldBe(Choices);
    }

    [Fact]
    public void ChangingThemIsUndoneAndRedoneAndTheLayerTakesNoEdits()
    {
        using var tree = new TempTree();
        var session = new ProjectSession(GameData.Load(TestAmethyst.Profile(tree, "")), With(OutfitChoices.None) with { ActiveLayer = "b" }, []);
        OutfitChoices? Now() => session.Project.Layers.First(l => l.Id == "b").Outfits;

        session.Edit(p => LayerOperations.Choose(p, "b", Choices));
        Now().ShouldBe(Choices);
        session.Undo();
        Now().ShouldBe(OutfitChoices.None);
        session.Redo();
        Now().ShouldBe(Choices);

        Should.Throw<InexpressibleStepException>(() => session.Do([new AddRule(Rule.For(new Edit(FormKey.Factory("000801:Base.esm"), new SetName("Boots"))))])).Generated.ShouldBeTrue();
    }

    private static Project With(OutfitChoices choices) =>
        new("P", null, [new RulesLayer("hand", "Hand", EspWriter.Id), new RulesLayer("b", "Bodies", EspWriter.Id) { Outfits = choices }], [new LayerItem("hand"), new LayerItem("b")], "hand");
}
