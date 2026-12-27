// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Layout;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.Traits;
using Shouldly;

namespace PatchStudio.Tests.Traits;

/// <summary>The Editor says how many of the selected records have each Trait only some of them have.</summary>
public sealed class TraitCountsTests
{
    [Fact]
    public Task ATraitSomeSelectedRecordsHaveCountsThemAmongEveryRecordSelected() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        using var project = await Open(game).ConfigureAwait(true);
        var window = new Window { Width = 600, Height = 800, Content = new TraitsView { DataContext = project.Traits } };
        window.Show();

        await Select(project, "A", "B", "C").ConfigureAwait(true);

        TraitTree.Row(project.Traits!, "padded")!.Count.ShouldBe(Count(2, 3));
        TraitTree.Row(project.Traits!, "plain")!.Count.ShouldBeNull();
        var gated = TraitTree.Row(project.Traits!, "gated")!;
        (gated.IsChecked, gated.Count, gated.Tip).ShouldBe((true, Count(1, 3), Formats.Format(Formats.TraitsFits, 1, 3)));
        await Ui.Until(() => window.GetVisualDescendants().OfType<TextBlock>().Count(t => t.IsEffectivelyVisible && t.Text == Count(2, 3)) == 1, "the count beside its row").ConfigureAwait(true);

        await Select(project, "A", "B").ConfigureAwait(true);
        TraitTree.Row(project.Traits!, "padded")!.Count.ShouldBeNull();
        TraitTree.Row(project.Traits!, "gated")!.Count.ShouldBe(Count(1, 2));
        window.Close();
    });

    [Fact]
    public Task ADropdownCountsEachEntryAndListsWhatIsMixedAsTheSelectionChanges() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        using var project = await Open(game).ConfigureAwait(true);
        await Select(project, "A", "B", "C").ConfigureAwait(true);
        var fit = TraitTree.SelectNamed(project.Traits!, "Fit")!.Dropdown;
        string? Counted(string label) => fit.Options.Single(o => o.Label == label).Count;

        (Counted("snug"), Counted("loose"), Counted("wide")).ShouldBe((Count(1, 3), Count(1, 3), null));
        (fit.Selected!.Label, fit.Selected.Tip).ShouldBe((Strings.TraitsMixed, $"{Formats.Format(Formats.TraitsCountOf, "snug", 1, 3)}\n{Formats.Format(Formats.TraitsCountOf, "loose", 1, 3)}"));

        await Select(project, "A", "C").ConfigureAwait(true);
        (Counted("snug"), Counted("loose")).ShouldBe((Count(1, 2), null));
        fit.Selected!.Tip.ShouldBe(Formats.Format(Formats.TraitsCountOf, "snug", 1, 2));
    });

    private static string Count(int some, int all) => Formats.Format(Formats.TraitsCount, some, all);

    private static async Task Select(ProjectViewModel project, params string[] names)
    {
        ProjectSetup.Select(project, [.. names.Select(n => project.Records!.Rows.Single(r => r.Record.EditorId == n))]);
        await Ui.Until(() => TraitTree.Row(project.Traits!, "plain") is { } row && row.Selected == names.Length && !project.Traits!.Working, "the Editor to show " + string.Join(", ", names)).ConfigureAwait(true);
    }

    // A is padded, snug and the only one gated fits; B is padded and loose; C has nothing
    private static async Task<ProjectViewModel> Open(SkyrimMo2 game)
    {
        var armory = game.Mod("Armory");
        var (a, b) = (armory.Armors.AddNew("A").FormKey, armory.Armors.AddNew("B").FormKey);
        armory.Armors.AddNew("C");
        FakeTrait Tag(string name, string? group = null, Func<IRecordContext, bool>? applies = null) =>
            new(name, r => [new Edit(r.FormKey, new AddNameTag(NameTagPosition.Suffix, $"[{name}]"))], exclusiveGroup: group, applies: applies);
        var patcher = new FakePatcher(
            "p", [Tag("padded"), Tag("plain"), Tag("gated", applies: r => r.FormKey == a), Tag("snug", "fit"), Tag("loose", "fit"), Tag("wide", "fit")],
            layout: new TraitSection(null, [new TraitCheckboxes("Extras", ["padded", "plain", "gated"]), new TraitSelect("Fit", ["snug", "loose", "wide"])]));
        var project = ProjectSetup.Open(game.Write(), patchers: [patcher]);
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 3, "the armors listed").ConfigureAwait(true);
        await project.Act.Execute([new ApplyTrait("p:padded", [a, b]), new ApplyTrait("p:gated", [a]), new ApplyTrait("p:snug", [a]), new ApplyTrait("p:loose", [b])]).ToTask().ConfigureAwait(true);
        return project;
    }
}
