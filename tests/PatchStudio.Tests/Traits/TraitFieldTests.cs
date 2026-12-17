// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Reactive.Threading.Tasks;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Traits;
using PatchStudio.ViewModels.Traits.Layout;
using PatchStudio.Views.Traits;
using Shouldly;

namespace PatchStudio.Tests.Traits;

/// <summary>The box typing a Trait's value, with HHS's heel height.</summary>
public sealed class TraitFieldTests
{
    [Fact]
    public Task TypingAHeightIsOfferedAnHhsLayerShowsOnceHhsReadsItAndEmptyingTheBoxBringsTheInstalledOneBack() => Headless.Run(async () =>
    {
        using var tree = new TempTree();
        using var project = await Opened(tree).ConfigureAwait(true);
        using var offers = project.AskLayer.RegisterHandler(context =>
        {
            context.Input.Selected = context.Input.Options.Single(o => o.Target?.Id == "hhs");
            context.SetOutput(true);
        });
        var field = Field(project)!;
        (field.Field.Label, field.Field.Text, field.Row.IsOwn).ShouldBe(("Heel height", Shown(7.5), false));

        await Type(field, Shown(9.25)).ConfigureAwait(true);
        await project.Session!.Settled().ConfigureAwait(true);
        await Ui.Until(() => field.Row.IsOwn && field.Field.Text == Shown(9.25), "the height HHS reads from the layer", () => field.Field.Text).ConfigureAwait(true);
        project.Session.Project.Active!.Target.ShouldBe("hhs");
        project.Session.Project.Active.Rules.ShouldHaveSingleItem().Changes.ShouldBe([new HasTrait("hhs:HeelHeight", Value: TraitValue.Of(9.25))]);

        await Type(field, "").ConfigureAwait(true);
        await project.Session.Settled().ConfigureAwait(true);
        await Ui.Until(() => !field.Row.IsOwn && field.Field.Text == Shown(7.5), "the installed height again", () => field.Field.Text).ConfigureAwait(true);
        project.Session.Replay.Traits.ShouldBeEmpty();
    });

    [Fact]
    public Task WhatIsNotANumberIsRefusedAndKeptForCorrecting() => Headless.Run(async () =>
    {
        using var tree = new TempTree();
        using var project = await Opened(tree).ConfigureAwait(true);
        var field = Field(project)!;

        field.Field.Text = "high";
        await Should.ThrowAsync<FormatException>(field.Field.Commit.Execute().ToTask()).ConfigureAwait(true);

        await Ui.Until(() => field.Refused is not null, "the refusal").ConfigureAwait(true);
        (field.Field.Text, field.Refused).ShouldBe(("high", Formats.Format(Formats.EditInvalidNumber, "Heel height")));
        project.IsDirty.ShouldBeFalse();
    });

    [Fact]
    public Task SearchingFindsItAsABoxAndTheBoxIsNamedForScreenReaders() => Headless.Run(async () =>
    {
        using var tree = new TempTree();
        using var project = await Opened(tree).ConfigureAwait(true);
        var window = new Window { Width = 800, Height = 900, Content = new TraitsView { DataContext = project.Traits } };
        window.Show();
        int Boxes() => window.GetVisualDescendants().OfType<TextBox>().Count(b => b.IsEffectivelyVisible && AutomationProperties.GetName(b) == "Heel height");
        await Ui.Until(() => Boxes() == 1, "one heel height box", () => $"{Boxes()} shown").ConfigureAwait(true);

        project.Traits!.Search = "heel";
        await Ui.Until(() => project.Traits.Groups.Count == 1 && Boxes() == 1, "the box among the results", () => $"{project.Traits.Groups.Count} groups, {Boxes()} shown").ConfigureAwait(true);

        var group = project.Traits.Groups.Single();
        (group.Rows.Count, group.Fields.Single()).ShouldBe((0, Field(project)));
        window.Close();
    });

    [Fact]
    public void ASuggestionNamesTheValueItWouldSet()
    {
        var sessions = PatcherSessions.Open([new FakePatcher("p", [new FakeValueTrait("weight")], [new FakeRecipe("r", _ => [])])], null!);
        SuggestionState State(double value) => new(sessions.Recipes.Single(), sessions.FindTrait("p:weight")!, [FormKey.Factory("000801:A.esp")], "why", Value: TraitValue.Of(value));
        IReadOnlyList<ProjectAction> accepted = [];

        var one = new SuggestionViewModel([State(2.5)], null, a => accepted = a);
        var two = new SuggestionViewModel([State(2.5), State(3)], null, _ => { });
        one.Accept.Execute().Subscribe();

        (one.DisplayName, two.DisplayName).ShouldBe((Punctuation.Labeled("weight", Shown(2.5)), Punctuation.Labeled("weight", Strings.TraitsMixed)));
        accepted.ShouldHaveSingleItem().ShouldBeOfType<ApplyTrait>().Value.ShouldBe(TraitValue.Of(2.5));
    }

    private static string Shown(double height) => height.ToString(CultureInfo.CurrentCulture);

    private static async Task Type(TraitFieldViewModel field, string text)
    {
        field.Field.Text = text;
        await field.Field.Commit.Execute().ToTask().ConfigureAwait(true);
    }

    private static TraitFieldViewModel? Field(ProjectViewModel project) => TraitTree.Field(project.Traits!, "HeelHeight");

    // heels of one mesh HHS lifts by 7.5, selected
    private static async Task<ProjectViewModel> Opened(TempTree tree)
    {
        tree.Dir("game/Data/F4SE/Plugins");
        tree.Dir("game/Data/Meshes/Shoes");
        new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4).WriteToBinary(tree.Path("game/Data/Fallout4.esm"));
        var shoes = new Fallout4Mod(ModKey.FromFileName("Shoes.esp"), Fallout4Release.Fallout4);
        var addon = new ArmorAddon(shoes) { EditorID = "HeelsAA", WorldModel = new GenderedItem<Model?>(null, new Model { File = "Shoes\\Heels.nif" }) };
        shoes.ArmorAddons.Add(addon);
        var heels = shoes.Armors.AddNew("Heels");
        heels.Name = "Heels";
        heels.Armatures.Add(new ArmorAddonModel { ArmorAddon = addon.ToNullableLink() });
        shoes.WriteToBinary(tree.Path("game/Data/Shoes.esp"));
        await File.WriteAllBytesAsync(tree.Path("game/Data/F4SE/Plugins/HHS.dll"), []).ConfigureAwait(true);
        await File.WriteAllTextAsync(tree.Path("game/Data/Meshes/Shoes/Heels.txt"), "Height=7.5").ConfigureAwait(true);
        var project = ProjectSetup.Open(Modlist.Discovered(new GameDataFolder(GameRelease.Fallout4, tree.Path("game"), tree.File("plugins.txt", "*Shoes.esp\n"))));
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows.Single());
        await Ui.Until(() => Field(project) is not null, "the heel height box").ConfigureAwait(true);
        return project;
    }
}
