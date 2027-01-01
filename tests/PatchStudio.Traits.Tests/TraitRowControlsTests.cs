// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Subjects;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using PatchStudio.Contract.Layout;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.ViewModels.Previews;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Traits.Layout;
using PatchStudio.Views.Traits;
using ReactiveUI.Reactive;
using Shouldly;
using BindingErrors = PatchStudio.Tests.Views.BindingErrors;

namespace PatchStudio.Tests.Traits;

public sealed class TraitRowControlsTests
{
    [Fact]
    public Task RadiosShowOnlyRadioButtonsCheckboxesOnlyCheckBoxesAndClickingARadioAppliesItsTrait() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Cuirass");
        var modlist = game.Write();
        var patcher = new FakePatcher(
            "p",
            [new FakeTrait("snug", _ => [], exclusiveGroup: "fit"), new FakeTrait("loose", _ => [], exclusiveGroup: "fit"), new FakeTrait("padded", _ => [])],
            layout: new TraitSection(null, [new TraitRadios("Fit", ["snug", "loose"]), new TraitCheckboxes("Extras", ["padded"])]));
        var session = await Task.Run(() => new ProjectSession(GameData.Load(modlist.Open().Source), Project.Of([]), game.Tree.Path("project"), [patcher])).ConfigureAwait(true);
        var armor = session.Records.Kind("Armor");
        var row = new RecordRowViewModel(armor, session.Records.Catalog(armor).Records.Single(), new Dictionary<int, string>());
        List<ProjectAction> acted = [];
        using var act = ReactiveCommand.Create<IReadOnlyList<ProjectAction>>(acted.AddRange);
        using var plan = ReactiveCommand.Create<Func<ProjectSession, IReadOnlyList<ProjectAction>>>(p => acted.AddRange(p(session)));
        using var targets = new BehaviorSubject<TraitsTarget>(new([row]));
        var icons = new IconFiles(_ => Task.FromResult<Core.Assets.Swf.SwfMovie?>(null), _ => Task.FromResult<Svg.SvgPicture?>(null));
        using var tab = new TraitsTab("Traits", () => Task.FromResult(session), targets, act, plan, icons, _ => { }, new ViewModels.Traits.Folds(), Projects.TestFilters.Presets());
        var window = new Window { Width = 800, Height = 600, Content = new TraitsView { DataContext = tab.Traits } };
        window.Show();

        await Ui.Until(() => Group(window, radio: true) is not null && Group(window, radio: false) is not null, "both groups on screen").ConfigureAwait(true);
        var radios = Group(window, radio: true)!.GetVisualDescendants().ToList();
        radios.OfType<RadioButton>().Select(r => r.GetVisualDescendants().OfType<TextBlock>().First().Text).ShouldBe(["snug", "loose"]);
        radios.OfType<CheckBox>().ShouldBeEmpty();
        var checks = Group(window, radio: false)!.GetVisualDescendants().ToList();
        checks.OfType<CheckBox>().ShouldHaveSingleItem().Theme.ShouldBeSameAs(Application.Current!.FindResource("TraitCheckBox"));
        checks.OfType<RadioButton>().ShouldBeEmpty();

        var loose = radios.OfType<RadioButton>().Last();
        loose.BringIntoView();
        window.UpdateLayout();
        Point Centre() => loose.TranslatePoint(new Point(loose.Bounds.Width / 2, loose.Bounds.Height / 2), window)!.Value;
        // what a click finds is what was last drawn, which trails the scroll, and the bar shown while working moves the rows
        await Ui.Until(() => !tab.Traits.Working && window.InputHitTest(Centre()) is Visual hit && hit.GetSelfAndVisualAncestors().Contains(loose), "the radio under the pointer").ConfigureAwait(true);
        var centre = Centre();
        window.MouseDown(centre, MouseButton.Left);
        window.MouseUp(centre, MouseButton.Left);
        await Ui.Until(() => acted.Count > 0, "the click to act").ConfigureAwait(true);
        acted.ShouldHaveSingleItem().ShouldBeOfType<ApplyTrait>().Trait.ShouldBe("p:loose");
        window.Close();
        errors.Logged.ShouldBeEmpty();
    });

    private static ItemsControl? Group(Window window, bool radio) =>
        window.GetVisualDescendants().OfType<ItemsControl>().FirstOrDefault(i => i.DataContext is TraitChecksViewModel c && c.Radio == radio && i.ItemsSource == c.Rows);
}
