// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using PatchStudio.Resources;
using PatchStudio.Synthesis;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Synthesis;
using PatchStudio.Views.Synthesis;
using Shouldly;

namespace PatchStudio.Tests.Synthesis;

/// <summary>A patcher's settings as a form: each row writing its setting, and the JSON view beside it.</summary>
public sealed class SynthesisSettingsTests : IDisposable
{
    private readonly TempTree _tree = new();
    private readonly PreparedPatcher _patcher;

    public SynthesisSettingsTests()
    {
        var built = PatcherBuild.Build(FixturePatchers.Folder("SynthesisFixture"), "SynthesisFixture.csproj", _tree.Path("builds"), TestContext.Current.CancellationToken);
        _patcher = new PreparedPatcher(new PatcherSource(null, "", "", null, "Fixture"), PatcherAssembly.Load(built), "1");
    }

    public void Dispose()
    {
        _patcher.Dispose();
        _tree.Dispose();
    }

    [Fact]
    public Task TheFormAndTheJsonShowTheSameSettingsAndTextThatDoesNotReadKeepsTheJson() => Headless.Run(() =>
    {
        var settings = new SynthesisSettingsViewModel(_patcher, null);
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
        var settings = new SynthesisSettingsViewModel(_patcher, """{ "Rounds": 5, "Revision": 9 }""");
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
        var settings = new SynthesisSettingsViewModel(_patcher, """{ "Rounds": "many" }""");

        (settings.IsJson, settings.Text).ShouldBe((true, """{ "Rounds": "many" }"""));
        settings.Error.ShouldNotBeNull();
        return Task.CompletedTask;
    });

    [Fact]
    public Task ANumberKeepsToItsTypeAndOneTheFieldCannotShowStaysUntilAnotherIsTyped() => Headless.Run(() =>
    {
        var settings = new SynthesisSettingsViewModel(_patcher, null);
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
        var settings = new SynthesisSettingsViewModel(_patcher, null);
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

        var json = Shown<CheckBox>(window).Single(c => Equals(c.Content, Strings.SynthesisSettingsJson));
        window.KeyPressQwerty(PhysicalKey.J, RawInputModifiers.Alt);
        json.IsChecked.ShouldBe(true);
        await Ui.Until(() => Shown<TextBox>(window).Any(t => t.AcceptsReturn), "the JSON").ConfigureAwait(true);
        Shown<TextBox>(window).Single(t => t.AcceptsReturn).Text = "{";
        window.KeyPressQwerty(PhysicalKey.J, RawInputModifiers.Alt);
        (json.IsChecked, settings.IsJson).ShouldBe((true, true));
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
        var settings = new SynthesisSettingsViewModel(_patcher, """{ "Places": { "Riften": { "Depth": 2 } } }""");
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
        var settings = new SynthesisSettingsViewModel(_patcher, """{ "Names": ["one", "two"], "Rules": [{ "Called": "Iron", "Words": ["deep"] }, {}] }""");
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

    private static List<T> Shown<T>(Window window)
        where T : Control => [.. window.GetVisualDescendants().OfType<T>().Where(c => c.IsEffectivelyVisible)];
}
