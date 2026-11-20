// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Projects;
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
        var patcher = new FakePatcher(
            "Packs",
            [new FakeTrait("Enchanted", _ => [], category: "XYZ parts", group: "XYZ", groupName: "Ex Why Zed"), new FakeTrait("Plain", _ => [], category: "Other parts")]);
        var xyz = Formats.Format(Formats.GroupStandsFor, "XYZ", "Ex Why Zed");
        using var panel = await FakeTraitsPanel.Show(patcher).ConfigureAwait(true);
        await Ui.Until(() => Header(panel.Window, "XYZ parts") is not null && Header(panel.Window, "Other parts") is not null, "both headers on screen").ConfigureAwait(true);

        ToolTip.GetTip(Header(panel.Window, "XYZ parts")!).ShouldBe(xyz);
        ToolTip.GetTip(Header(panel.Window, "Other parts")!).ShouldBeNull();
        panel.Traits.Search = "Enchanted";
        await Ui.Until(() => panel.Traits.Groups.Count == 1, "the search to list the Trait").ConfigureAwait(true);
        panel.Traits.Groups.Single().Tip.ShouldBe(xyz);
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
