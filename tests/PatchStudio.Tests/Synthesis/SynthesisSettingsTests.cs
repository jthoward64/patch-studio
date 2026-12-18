// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.Synthesis;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Synthesis;
using PatchStudio.Views.Controls;
using PatchStudio.Views.Projects;
using PatchStudio.Views.Synthesis;
using Shouldly;

namespace PatchStudio.Tests.Synthesis;

/// <summary>A patcher's settings as a form: each row writing its setting, and the JSON view beside it.</summary>
public sealed class SynthesisSettingsTests : IDisposable
{
    private readonly TempTree _tree = new();
    private readonly PreparedPatcher _patcher;
    private readonly SkyrimMo2 _game = new();
    private readonly SynthesisModlist _modlist;
    private readonly FormKey _cuirass;
    private readonly FormKey _tag;

    public SynthesisSettingsTests()
    {
        var built = PatcherBuild.Build(FixturePatchers.Folder("SynthesisFixture"), "SynthesisFixture.csproj", _tree.Path("builds"), cancel: TestContext.Current.CancellationToken);
        _patcher = new PreparedPatcher(new PatcherSource(null, "", "", null, "Fixture"), PatcherAssembly.Load(built), "1");
        var armory = _game.Mod("Armory");
        (var cuirass, var tag) = (armory.Armors.AddNew("SteelCuirass"), armory.Keywords.AddNew("ArmoryTag"));
        cuirass.Name = "Cuirass";
        (_cuirass, _tag) = (cuirass.FormKey, tag.FormKey);
        _modlist = new SynthesisModlist(SkyrimMo2.Open(_game.Write(), Project.Of([])));
    }

    public void Dispose()
    {
        _patcher.Dispose();
        _game.Dispose();
        _tree.Dispose();
    }

    [Fact]
    public Task TheFormAndTheJsonShowTheSameSettingsAndTextThatDoesNotReadKeepsTheJson() => Headless.Run(() =>
    {
        var settings = new SynthesisSettingsViewModel(_patcher, _modlist, null);
        settings.IsJson.ShouldBeFalse();
        settings.Row<SynthesisNumberViewModel>("Rounds").Number = 4;

        settings.IsJson = true;
        settings.Text.ShouldContain("\"Rounds\": 4");
        settings.Text = settings.Text.Replace("\"Rounds\": 4", "\"Rounds\": \"many\"", StringComparison.Ordinal);
        settings.IsJson = false;

        settings.IsJson.ShouldBeTrue();
        settings.Error.ShouldNotBeNull();
        settings.Check().ShouldBeFalse();
        settings.Text = settings.Text.Replace("\"many\"", "6", StringComparison.Ordinal);
        settings.IsJson = false;
        (settings.IsJson, settings.Error, settings.Row<SynthesisNumberViewModel>("Rounds").Number).ShouldBe((false, null, 6));
        settings.Json.ShouldContain("\"Revision\": 7");
        return Task.CompletedTask;
    });

    [Fact]
    public Task ResetPutsThePatchersDefaultsBackInEitherView() => Headless.Run(async () =>
    {
        var settings = new SynthesisSettingsViewModel(_patcher, _modlist, """{ "Rounds": 5, "Revision": 9 }""");
        settings.Row<SynthesisNumberViewModel>("Rounds").Number.ShouldBe(5);

        await settings.Reset.Execute().ToTask().ConfigureAwait(true);
        settings.Row<SynthesisNumberViewModel>("Rounds").Number.ShouldBe(1);
        settings.Json.ShouldContain("\"Revision\": 7");

        settings.IsJson = true;
        settings.Text = "{";
        await settings.Reset.Execute().ToTask().ConfigureAwait(true);
        settings.Text.ShouldContain("\"Rounds\": 1");
        settings.Check().ShouldBeTrue();
    });

    [Fact]
    public Task SavedSettingsThatNoLongerReadOpenAsJsonSayingWhy() => Headless.Run(() =>
    {
        var settings = new SynthesisSettingsViewModel(_patcher, _modlist, """{ "Rounds": "many" }""");

        (settings.IsJson, settings.Text).ShouldBe((true, """{ "Rounds": "many" }"""));
        settings.Error.ShouldNotBeNull();
        return Task.CompletedTask;
    });

    [Fact]
    public Task ANumberKeepsToItsTypeAndOneTheFieldCannotShowStaysUntilAnotherIsTyped() => Headless.Run(() =>
    {
        var settings = new SynthesisSettingsViewModel(_patcher, _modlist, null);
        var (rounds, seed, reach) = (settings.Row<SynthesisNumberViewModel>("Rounds"), settings.Row<SynthesisNumberViewModel>("Seed"), settings.Row<SynthesisNumberViewModel>("Reach"));

        rounds.Number = 2.7m;
        rounds.Number.ShouldBe(2);
        rounds.Number = decimal.MaxValue;
        rounds.Number.ShouldBe(int.MaxValue);
        rounds.Number = null;
        rounds.Held.ShouldBe("2147483647");
        settings.Json.ShouldContain("\"Rounds\": 2147483647");
        seed.Number = ulong.MaxValue;
        seed.Number++;
        settings.Json.ShouldContain("\"Seed\": 18446744073709551615");
        (reach.Number, reach.Held).ShouldBe((null, "3.4028235E+38"));
        settings.Json.ShouldContain("\"Reach\": 3.4028235E+38");
        reach.Number = 0.3m;
        (reach.Held, reach.Number).ShouldBe((null, 0.3m));
        settings.Json.ShouldContain("\"Reach\": 0.3");
        return Task.CompletedTask;
    });

    [Fact]
    public Task TheWindowShowsARowForEachSettingFoldsGroupsAndStaysOnJsonThatDoesNotRead() => Headless.Run(async () =>
    {
        using var errors = Views.BindingErrors.Capture();
        var owner = new Window();
        owner.Show();
        var settings = new SynthesisSettingsViewModel(_patcher, _modlist, null);
        var window = new SynthesisSettingsWindow(settings);
        var answer = window.ShowDialog<bool>(owner);
        await Ui.Until(() => Shown<NumericUpDown>(window).Count >= 4, "the form's rows").ConfigureAwait(true);

        var labels = Shown<TextBlock>(window).Select(t => t.Text).ToList();
        labels.ShouldContain("Look");
        labels.ShouldContain("Extra");
        labels.ShouldContain("Depth");
        labels.ShouldContain(Strings.SynthesisSettingsRaw);
        labels.ShouldNotContain("Revision");
        Shown<NumericUpDown>(window).ShouldContain(n => n.PlaceholderText == "3.4028235E+38");
        var rounds = Shown<NumericUpDown>(window).Single(n => n.Value == 1 && n.Maximum == int.MaxValue && n.DataContext == settings.Row<SynthesisNumberViewModel>("Rounds"));
        rounds.Text = "2.7";
        settings.Json.ShouldContain("\"Rounds\": 1");
        rounds.Text = "99999999999";
        settings.Json.ShouldContain("\"Rounds\": 2147483647");
        rounds.Text = "2";
        rounds.Text = "";
        await Ui.Until(() => rounds.PlaceholderText == "2", "the number still held").ConfigureAwait(true);
        Shown<CheckBox>(window).Single(c => Equals(c.Content, "Report")).IsChecked = true;
        Shown<TextBox>(window).Single(t => t.Text == "FixtureKeyword").Text = "Typed";
        settings.Json.ShouldContain("\"Report\": true");
        settings.Json.ShouldContain("\"Keyword\": \"Typed\"");
        settings.Row<SynthesisGroupViewModel>("Extra").IsOpen = false;
        await Ui.Until(() => !Shown<TextBlock>(window).Any(t => t.Text == "Depth"), "the group folded").ConfigureAwait(true);

        var view = Shown<SegmentedSwitch>(window).Single();
        var json = Shown<Segment>(window).Single(s => Equals(s.Content, Strings.SynthesisSettingsJsonView));
        window.KeyPressQwerty(PhysicalKey.J, RawInputModifiers.Alt);
        (view.SelectedValue, json.IsChecked).ShouldBe((true, true));
        await Ui.Until(() => Shown<TextBox>(window).Any(t => t.AcceptsReturn), "the JSON").ConfigureAwait(true);
        Shown<TextBox>(window).Single(t => t.AcceptsReturn).Text = "{";
        window.KeyPressQwerty(PhysicalKey.F, RawInputModifiers.Alt);
        (view.SelectedValue, json.IsChecked, settings.IsJson).ShouldBe((true, true, true));
        var run = Shown<Button>(window).Single(b => Equals(b.Content, Strings.SynthesisRun));
        run.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Ui.Until(() => Shown<TextBlock>(window).Any(t => t.Text == settings.Error), "why it does not read").ConfigureAwait(true);
        answer.IsCompleted.ShouldBeFalse();
        Shown<TextBox>(window).Single(t => t.AcceptsReturn).Text = "{}";
        run.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

        (await answer.ConfigureAwait(true)).ShouldBeTrue();
        owner.Close();
        errors.Logged.ShouldBeEmpty();
    });

    [Fact]
    public Task EntriesOfADictionaryNeedNamesOfTheirOwn() => Headless.Run(() =>
    {
        var settings = new SynthesisSettingsViewModel(_patcher, _modlist, """{ "Places": { "Riften": { "Depth": 2 } } }""");
        var places = settings.Row<SynthesisListViewModel>("Places").Order;
        places.Added<SynthesisGroupViewModel>();
        places.Selected!.Key = "Riften";

        settings.Check().ShouldBeFalse();
        settings.Error.ShouldBe(Formats.Format(Formats.SynthesisSettingsRepeated, "Riften"));
        settings.IsJson = true;
        settings.IsJson.ShouldBeFalse();
        places.Selected.Key = "Solitude";

        settings.Check().ShouldBeTrue(settings.Error);
        places.Selected = places.Rows[0];
        places.Remove.Execute().Subscribe();
        settings.Json.ShouldContain("Solitude");
        settings.Json.ShouldNotContain("Riften");
        return Task.CompletedTask;
    });

    [Fact]
    public Task TheWindowAddsToAListSelectsTheEntryBeingEditedAndNamesObjectsByWhatTheyHold() => Headless.Run(async () =>
    {
        using var errors = Views.BindingErrors.Capture();
        var settings = new SynthesisSettingsViewModel(_patcher, _modlist, """{ "Names": ["one", "two"], "Rules": [{ "Called": "Iron", "Words": ["deep"] }, {}] }""");
        var window = new SynthesisSettingsWindow(settings) { Height = 2000 };
        window.Show();
        await Ui.Until(() => Shown<TextBox>(window).Any(t => t.Text == "two"), "the list's entries").ConfigureAwait(true);
        var names = settings.Row<SynthesisListViewModel>("Names").Order;

        Shown<TextBox>(window).Single(t => t.Text == "two").Focus();
        names.Selected.ShouldBe(names.Rows[1]);
        Shown<Button>(window).Single(b => Equals(b.Content, Strings.TableMoveUp) && b.Command == names.MoveUp).Command!.Execute(null);
        names.Rows.Select(r => ((TextSettingViewModel)r.Row).Text).ShouldBe(["two", "one"]);
        names.Selected.ShouldBe(names.Rows[0]);

        var rules = settings.Row<SynthesisListViewModel>("Rules").Order;
        Shown<TextBlock>(window).ShouldContain(t => t.Text == "Iron");
        Shown<TextBlock>(window).ShouldContain(t => t.Text == Strings.SynthesisSettingsUnnamed);
        Shown<TextBox>(window).ShouldNotContain(t => t.Text == "deep");
        var iron = (SynthesisGroupViewModel)rules.Rows[0].Row;
        iron.IsOpen = true;
        await Ui.Until(() => Shown<TextBox>(window).Any(t => t.Text == "deep"), "the object's own list").ConfigureAwait(true);
        Shown<TextBox>(window).Single(t => t.Text == "Iron").Text = "Steel";
        await Ui.Until(() => Shown<TextBlock>(window).Any(t => t.Text == "Steel"), "the object's new name").ConfigureAwait(true);
        Shown<TextBox>(window).Single(t => t.Text == "deep").Focus();
        iron.Rows.Row<SynthesisListViewModel>("Words").Order.Selected.ShouldNotBeNull();
        rules.Selected.ShouldBe(rules.Rows[0]);

        window.Close();
        errors.Logged.ShouldBeEmpty();
    });

    [Fact]
    public Task ARecordIsPickedAmongThoseItsLinkTakesOrTypedAndOneTheModlistLacksIsKeptAndMarked() => Headless.Run(async () =>
    {
        var settings = new SynthesisSettingsViewModel(_patcher, _modlist, """{ "Tag": "012E46:Gone.esp", "Banned": ["012E47:Gone.esp"] }""");
        var tag = settings.Row<SynthesisRecordViewModel>("Tag");
        await tag.Named.ConfigureAwait(true);
        (tag.Text, tag.Note, tag.IsWrong).ShouldBe(("012E46:Gone.esp", Strings.SynthesisRecordMissing, true));
        settings.Check().ShouldBeTrue(settings.Error);
        settings.Json.ShouldContain("012E46:Gone.esp");
        settings.Json.ShouldContain("012E47:Gone.esp");
        List<string> offered = [];
        FormKey? wanted = _tag;
        using var picking = _modlist.AskRecord.RegisterHandler(context =>
        {
            offered = [.. context.Input.Choices.Select(c => c.Label)];
            context.Input.Picked = context.Input.Choices.FirstOrDefault(c => c.Form == wanted);
            context.SetOutput(wanted is not null);
        });

        await tag.Pick.Execute().ToTask().ConfigureAwait(true);
        await tag.Named.ConfigureAwait(true);
        offered.ShouldContain("ArmoryTag");
        offered.ShouldNotContain(o => o.Contains("Cuirass", StringComparison.Ordinal));
        (tag.Text, tag.Note, tag.IsWrong).ShouldBe((_tag.ToString(), "ArmoryTag", false));
        wanted = null;
        await tag.Pick.Execute().ToTask().ConfigureAwait(true);
        tag.Text.ShouldBe(_tag.ToString());

        tag.Text = _cuirass.ToString();
        await tag.Named.ConfigureAwait(true);
        tag.Note.ShouldBe(Strings.SynthesisRecordMissing);
        var form = settings.Row<SynthesisRecordViewModel>("Form");
        form.Text = _cuirass.ToString();
        await form.Named.ConfigureAwait(true);
        (form.Note, form.IsWrong).ShouldBe((LinkLabel, false));
        form.Text = "nonsense";
        (form.Note, form.IsWrong).ShouldBe((Strings.SynthesisRecordFormat, true));
        settings.Check().ShouldBeFalse();
        form.Text = "";
        (form.Note, form.IsWrong).ShouldBe((null, false));
        settings.Check().ShouldBeTrue(settings.Error);

        var banned = settings.Row<SynthesisListViewModel>("Banned").Order.Added<SynthesisRecordViewModel>();
        wanted = _cuirass;
        await banned.Pick.Execute().ToTask().ConfigureAwait(true);
        offered.ShouldContain(LinkLabel);
        offered.ShouldNotContain("ArmoryTag");
        settings.Json.ShouldContain(_cuirass.ToString());
    });

    [Fact]
    public Task APluginIsPickedFromTheLoadOrderAndOneItLacksIsKeptAndMarked() => Headless.Run(() =>
    {
        var settings = new SynthesisSettingsViewModel(_patcher, _modlist, """{ "Master": "Gone.esp" }""");
        var master = settings.Row<SynthesisPluginViewModel>("Master");

        master.Selected.Label.ShouldBe(Formats.Format(Formats.SynthesisPluginMissing, "Gone.esp"));
        settings.Check().ShouldBeTrue(settings.Error);
        settings.Json.ShouldContain("\"Master\": \"Gone.esp\"");
        master.Choices.Select(c => c.Plugin).OfType<ModKey>().Skip(1).ShouldBe(_modlist.Plugins);
        master.Selected = master.Choices.Single(c => c.Label == "Armory.esp");
        settings.Json.ShouldContain("\"Master\": \"Armory.esp\"");
        master.Selected = master.Choices[0];
        settings.Check().ShouldBeTrue(settings.Error);
        new SynthesisSettingsViewModel(_patcher, _modlist, settings.Json).Row<SynthesisPluginViewModel>("Master").Selected.Label.ShouldBe(Strings.EditLinkNone);
        return Task.CompletedTask;
    });

    [Fact]
    public Task TheWindowPicksARecordInADialogOfItsOwn() => Headless.Run(async () =>
    {
        using var errors = Views.BindingErrors.Capture();
        var settings = new SynthesisSettingsViewModel(_patcher, _modlist, """{ "Tag": "012E46:Gone.esp", "Master": "Gone.esp" }""");
        var window = new SynthesisSettingsWindow(settings) { Height = 2000 };
        window.Show();
        var tag = settings.Row<SynthesisRecordViewModel>("Tag");
        await Ui.Until(() => Shown<TextBlock>(window).Any(t => t.Text == Strings.SynthesisRecordMissing && t.Classes.Contains("danger")), "the record marked missing").ConfigureAwait(true);
        Shown<TextBox>(window).ShouldContain(t => t.Text == "012E46:Gone.esp");
        Shown<SearchComboBox>(window).ShouldContain(c => c.SelectedText == Formats.Format(Formats.SynthesisPluginMissing, "Gone.esp"));

        Shown<Button>(window).Single(b => b.Command == tag.Pick).Command!.Execute(null);
        await Ui.Until(() => window.OwnedWindows.OfType<PickRecordWindow>().Any(), "the picker").ConfigureAwait(true);
        var picker = window.OwnedWindows.OfType<PickRecordWindow>().Single();
        var pick = (PickRecordViewModel)picker.DataContext!;
        pick.Title.ShouldBe("Tag");
        pick.Picked = pick.Choices.Single(c => c.Form == _tag);
        await Ui.Until(() => Shown<Button>(picker).Any(b => Equals(b.Content, Strings.SynthesisRecordUse) && b.IsEffectivelyEnabled), "the button to pick with").ConfigureAwait(true);
        Shown<Button>(picker).Single(b => Equals(b.Content, Strings.SynthesisRecordUse)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Ui.Until(() => Shown<TextBlock>(window).Any(t => t.Text == "ArmoryTag"), "the picked record's name").ConfigureAwait(true);
        Shown<TextBox>(window).ShouldContain(t => t.Text == _tag.ToString());

        window.Close();
        errors.Logged.ShouldBeEmpty();
    });

    private static string LinkLabel => Punctuation.Qualified("Cuirass", "SteelCuirass");

    private static List<T> Shown<T>(Window window)
        where T : Control => [.. window.GetVisualDescendants().OfType<T>().Where(c => c.IsEffectivelyVisible)];
}
