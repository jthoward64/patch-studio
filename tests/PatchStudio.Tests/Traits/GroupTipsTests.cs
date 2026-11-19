// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.Traits;
using Shouldly;
using BindingErrors = PatchStudio.Tests.Views.BindingErrors;

namespace PatchStudio.Tests.Traits;

public sealed class GroupTipsTests
{
    private static readonly string Ocf = Formats.Format(Formats.GroupStandsFor, "OCF", "Object Categorization Framework");

    [Fact]
    public Task TraitsPanelHeadersNamingAGroupByAcronymSpellItOutInTheirTips() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        using var game = Game();
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows.Single());
        await Ui.Until(() => TraitTree.Named(project.Traits!, "OCF").Any(), "the OCF Traits to show").ConfigureAwait(true);

        TraitTree.Named(project.Traits!, "OCF").ShouldAllBe(n => n.Tip == Ocf);
        TraitTree.Named(project.Traits!, "").Where(n => !n.Name!.Contains("OCF", StringComparison.Ordinal)).ShouldAllBe(n => n.Tip == null);
        var window = new Window { Width = 800, Height = 900, Content = new TraitsView { DataContext = project.Traits } };
        window.Show();
        await Ui.Until(() => Header(window, "OCF") is not null, "an OCF header on screen").ConfigureAwait(true);
        ToolTip.GetTip(Header(window, "OCF")!).ShouldBe(Ocf);

        project.Traits!.Search = "Enchanted";
        await Ui.Until(() => project.Traits.Groups.Any(g => g.Title.Contains("OCF", StringComparison.Ordinal)), "the search to list the OCF Trait").ConfigureAwait(true);
        project.Traits.Groups.Single(g => g.Title.Contains("OCF", StringComparison.Ordinal)).Tip.ShouldBe(Ocf);
        window.Close();
        errors.Logged.ShouldBeEmpty();
    });

    [Fact]
    public Task TheRuleEditorsTraitChoicesAndChipsSpellOutTheirGroup() => Headless.Run(async () =>
    {
        using var game = Game();
        var modlist = game.Write();
        using var editor = await RuleEditorViewModel.OpenAsync(SkyrimMo2.Open(modlist, new Project(modlist.Id, [])), "Armor", null, _ => 0).ConfigureAwait(true);
        var enchanted = Formats.Format(Formats.RuleEditorTraitChoice, "Enchanted", "OCF");

        editor.Traits.Chips.Choices.Single(c => c.Label == enchanted).Tip.ShouldBe(Ocf);
        editor.Traits.Chips.Adding = editor.Traits.Chips.Choices.Single(c => c.Label == enchanted);
        await Ui.Until(() => editor.Traits.Chips.Chips.Count == 1, "the Trait to be picked").ConfigureAwait(true);

        editor.Traits.Chips.Chips.Single().Tip.ShouldBe(Ocf);
        editor.Traits.Chips.Choices.Where(c => !c.Label.Contains("OCF", StringComparison.Ordinal)).ShouldAllBe(c => c.Tip == null);
    });

    private static SkyrimMo2 Game()
    {
        var game = new SkyrimMo2();
        game.Mod("OCF").Keywords.AddNew("OCF_HasEnchantmentT");
        game.Mod("Armory").Armors.AddNew("Ring").Name = "Ring";
        return game;
    }

    private static TextBlock? Header(Window window, string text) =>
        window.GetVisualDescendants().OfType<TextBlock>().FirstOrDefault(t => t.Text?.Contains(text, StringComparison.Ordinal) == true && t.IsEffectivelyVisible);
}
