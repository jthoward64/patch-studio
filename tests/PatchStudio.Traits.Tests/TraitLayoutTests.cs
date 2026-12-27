// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Rendering;
using Avalonia.Automation;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Tests.Projects;
using BindingErrors = PatchStudio.Tests.Views.BindingErrors;
using PatchStudio.Views.Traits;
using Shouldly;

namespace PatchStudio.Tests.Traits;

public sealed class TraitLayoutTests
{
    [Fact]
    public Task PickingAWeightClassInItsSelectSwapsItAndUndoSwapsItBack() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy", "ArmorLight");
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        plate.Name = "Plate Cuirass";
        plate.Keywords = [new FormLink<IKeywordGetter>(game.Keyword("ArmorLight"))];
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows.Single());
        await Shows(project, "Light").ConfigureAwait(true);

        var weight = TraitTree.Select(project.Traits!, "Heavy")!;
        weight.Selected = weight.Options.Single(o => o.Label == "Heavy");
        // the select shows a pick at once; the change it starts finishes later
        await Ui.Until(() => project.IsDirty, "the pick to change the project").ConfigureAwait(true);
        await Shows(project, "Heavy").ConfigureAwait(true);

        project.Project.Actions(TestOrder.Plain).ShouldBe([Actions.Applied("vanilla:ArmorHeavy", plate.FormKey)], Actions.Comparer);
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => !project.IsDirty, "the change to be undone").ConfigureAwait(true);
        await Shows(project, "Light").ConfigureAwait(true);
        project.Project.Actions(TestOrder.Plain).ShouldBeEmpty();
    });

    [Fact]
    public Task ASelectsTraitOptionsSayWhatTheirTraitsCheckRowsWould() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy", "ArmorLight");
        game.Mod("Armory").Armors.AddNew("PlateCuirass").Name = "Plate Cuirass";
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows.Single());
        await Ui.Until(() => TraitTree.Select(project.Traits!, "Heavy") is not null, "the weight select").ConfigureAwait(true);

        var weight = TraitTree.Select(project.Traits!, "Heavy")!;

        var heavy = weight.Options.Single(o => o.Label == "Heavy");
        var description = project.Session!.Patchers.FindTrait(heavy.Key!)!.Trait.Info.Description;
        description.ShouldNotBeNullOrEmpty();
        heavy.Tip.ShouldBe(description);
        weight.Options.Single(o => o.IsNone).Tip.ShouldBeNull();
    });

    [Fact]
    public Task SortsKeywordsTheRecordsTypeUsesFirstAndShowsWhatUsesEach() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        using var game = new SkyrimMo2("DaedricArtifact", "MagicDisallowEnchanting");
        var armory = game.Mod("Armory");
        armory.Armors.AddNew("Ring").Name = "Ring";
        var mask = armory.Armors.AddNew("Mask");
        mask.Name = "Mask";
        mask.Keywords = [new FormLink<IKeywordGetter>(game.Keyword("MagicDisallowEnchanting"))];
        armory.Weapons.AddNew("Blade").Keywords = [new FormLink<IKeywordGetter>(game.Keyword("DaedricArtifact"))];
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 2, "the armors to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows.Single(r => r.Name == "Ring"));
        await Ui.Until(() => TraitTree.Checks(project.Traits!, "DaedricArtifact") is not null, "the keywords to show").ConfigureAwait(true);

        TraitTree.Checks(project.Traits!, "DaedricArtifact")!.Rows.Select(r => (r.State.Trait.Trait.Info.Name, string.Join(",", r.UsedOn!))).ShouldBe(
            [("MagicDisallowEnchanting", "Armor"), ("DaedricArtifact", "Weapon")]);
        var window = new Window { Width = 800, Height = 900, Content = new TraitsView { DataContext = project.Traits } };
        window.Show();
        var weapon = UsageIcons.GlyphOf(new HashSet<string> { "Weapon" }).ShouldNotBeNull();
        await Ui.Until(() => Glyph(window, weapon) is { IsEffectivelyVisible: true }, "the weapon glyph on screen").ConfigureAwait(true);
        var glyph = Glyph(window, weapon)!;
        AutomationProperties.GetName(glyph).ShouldBe(UsageIcons.TipOf(new HashSet<string> { "Weapon" }));
        glyph.Foreground.ShouldNotBeNull().ShouldBe(glyph.FindAncestorOfType<CheckBox>()!.Foreground);
        // the whole square answers the pointer, not only the glyph's strokes
        var square = glyph.ShouldBeAssignableTo<ICustomHitTest>()!;
        foreach (var point in new[] { new Point(0.5, 0.5), new Point(13.5, 0.5), new Point(0.5, 13.5), new Point(13.5, 13.5), new Point(7, 7) })
        {
            square.HitTest(point).ShouldBeTrue($"at {point}");
        }
        square.HitTest(new Point(15, 7)).ShouldBeFalse();
        window.Close();
        errors.Logged.ShouldBeEmpty();
    });

    private static UsageGlyph? Glyph(Window window, Avalonia.Media.Geometry glyph) =>
        window.GetVisualDescendants().OfType<UsageGlyph>().FirstOrDefault(g => ReferenceEquals(g.Glyph, glyph));

    private static Task Shows(ViewModels.Projects.ProjectViewModel project, string weight) =>
        Ui.Until(
            () => TraitTree.Select(project.Traits!, weight)?.Selected?.Label == weight,
            $"the weight class select to show {weight}",
            () => $"it shows {TraitTree.Select(project.Traits!, weight)?.Selected?.Label ?? "nothing"}");
}
