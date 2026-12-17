// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using PatchStudio.Contract;
using PatchStudio.Core.Patching;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.Projects;
using Shouldly;

namespace PatchStudio.Tests.Views;

public sealed class RunRecipesWindowTests
{
    [Fact]
    public Task ListsTheTypesAndShowsThePickedOnesSettingsThenRunsIt() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        var owner = new Window();
        owner.Show();
        var sessions = Sessions();
        var run = new RunRecipesViewModel(sessions, new Dictionary<string, int> { ["Armor"] = 4 });
        var window = new RunRecipesWindow(run);

        var answer = window.ShowDialog<bool>(owner);
        ListBox? list = null;
        await Ui.Until(() => (list = window.GetVisualDescendants().OfType<ListBox>().FirstOrDefault())?.GetVisualDescendants().OfType<ListBoxItem>().Count() == 3, "three types listed")
            .ConfigureAwait(true);
        list!.GetVisualDescendants().OfType<ListBoxItem>().Select(i => i.IsEnabled).ShouldBe([true, true, false]);
        Shown(window).ShouldContain(Strings.ApplySuggestionsName);
        Shown(window).ShouldNotContain("Only what is clearly covered");

        run.Selected = run.Types[1];
        await Ui.Until(() => window.GetVisualDescendants().OfType<CheckBox>().Any(c => Equals(c.Content, "Only what is clearly covered")), "the type's setting").ConfigureAwait(true);
        Shown(window).ShouldContain(Formats.Format(Formats.RunRecipesApplies, 4, 4));
        window.GetVisualDescendants().OfType<NumericUpDown>().ShouldHaveSingleItem().Value.ShouldBe(2);
        var prefix = window.GetVisualDescendants().OfType<TextBox>().Single(t => t.Text == "Breakdown");
        prefix.Text = "BD_";
        run.Ask(sessions).Picked["prefix"].ShouldBe("BD_");
        window.GetVisualDescendants().OfType<Button>().Single(b => Equals(b.Content, Strings.RunRecipesRun)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

        (await answer.ConfigureAwait(true)).ShouldBeTrue();
        owner.Close();
        errors.Logged.ShouldBeEmpty();
    });

    private static List<string?> Shown(Window window) => [.. window.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible).Select(t => t.Text)];

    private static PatcherSessions Sessions()
    {
        var meshShape = new RecipeType(RecipeType.MeshShape, "Mesh Shape", "What armor covers");
        RecipeSetting[] settings = [new ToggleSetting("strict", "Only what is clearly covered", false), new NumberSetting("depth", "Depth", 2, 0, 9), new TextSetting("prefix", "Prefix", "Breakdown")];
        return PatcherSessions.Open(
        [
            new FakePatcher("outfit", [new FakeTrait("bra", _ => [])], [new FakeRecipe("cover", _ => [], new HashSet<string> { "outfit:bra" }, type: meshShape, settings: settings)]),
            new FakePatcher("vanilla", [], [new FakeRecipe("blade", _ => [], type: new RecipeType("vanilla:blade", "Weapon Material"), recordTypes: new HashSet<string> { "Weapon" })]),
        ], new TestModlist(GameRelease.SkyrimSE));
    }
}
