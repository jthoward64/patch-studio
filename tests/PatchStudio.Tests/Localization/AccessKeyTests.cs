// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using System.Xml.Linq;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using PatchStudio.Views;
using Shouldly;

namespace PatchStudio.Tests.Localization;

/// <summary>Access keys: every dialog's buttons, checkboxes and radios and every main menu item carry one, unique where they are shown together, in every language.</summary>
public sealed partial class AccessKeyTests
{
    private static readonly string[] Languages = ["", "de", "es", "fr", "ru", "ja", "zh-Hans", "zh-Hant"];

    private static readonly string[] Controls = ["Button", "CheckBox", "RadioButton", "ToggleButton", "DropDownButton", "SplitButton"];

    private static readonly Dictionary<string, string> Views = Repo.Sources(Path.Combine("src", "PatchStudio.App", "Views"), ".axaml")
        .ToDictionary(p => Path.GetFileNameWithoutExtension(p), p => p);

    [Fact]
    public void EveryDialogsButtonsCheckBoxesAndRadiosHaveAnAccessKeyNoOtherOfItsControlsShares()
    {
        var dialogs = Views.Keys.Where(v => v.EndsWith("Window", StringComparison.Ordinal) && v != "MainWindow").ToList();
        List<(string Where, IReadOnlyList<string> Keys)> shown =
        [
            .. dialogs.SelectMany(d => Pages(d).DefaultIfEmpty(null).Select(p => ($"{d} {p}".Trim(), (IReadOnlyList<string>)[.. KeysIn(d, []), .. p is null ? [] : KeysIn(p, [])]))),
        ];

        dialogs.Count.ShouldBeGreaterThan(15);
        shown.Sum(s => s.Keys.Count).ShouldBeGreaterThan(60);
        Problems(shown).ShouldBeEmpty();
    }

    [Fact]
    public void EveryMainMenuItemHasAnAccessKeyNoItemBesideItShares()
    {
        var menu = XDocument.Load(Views["MainWindow"]).Descendants().Single(e => e.Name.LocalName == "Menu");
        List<(string Where, IReadOnlyList<string> Keys)> shown =
        [
            .. menu.DescendantsAndSelf().Where(e => e.Elements().Any(IsMenuItem))
                .Select(e => (KeyOf(e) ?? "menu bar", (IReadOnlyList<string>)[.. e.Elements().Where(IsMenuItem).Select(KeyOf).OfType<string>()])),
        ];

        shown.Single(s => s.Where == "MenuPanels").Keys.Count.ShouldBe(11);
        Problems(shown).ShouldBeEmpty();
    }

    [Fact]
    public void AStringWithAnAccessKeyInEnglishHasOneInEveryLanguage()
    {
        var neutral = Strings("");
        var keyed = neutral.Where(e => AccessKey(e.Value) is not null).Select(e => e.Key).ToList();

        keyed.Count.ShouldBeGreaterThan(60);
        Languages.Skip(1).SelectMany(l => keyed.Where(k => AccessKey(Strings(l)[k]) is null).Select(k => $"{l} {k}: {Strings(l)[k]}")).ShouldBeEmpty();
    }

    [Fact]
    public Task AltAndADialogButtonsAccessKeyPressesIt() => Headless.Run(async () =>
    {
        var owner = new Window();
        owner.Show();
        var dialog = new SaveChangesWindow("Save the changes?");
        var answer = dialog.ShowDialog<bool?>(owner);
        dialog.KeyPressQwerty(PhysicalKey.D, RawInputModifiers.Alt);

        (await answer.WaitAsync(TestContext.Current.CancellationToken).ConfigureAwait(true)).ShouldBe(false);
        owner.Close();
    });

    // each language's controls shown together without an access key or sharing one
    private static List<string> Problems(IEnumerable<(string Where, IReadOnlyList<string> Keys)> shown) =>
    [
        .. Languages.SelectMany(l => shown.SelectMany(s =>
        {
            var values = s.Keys.Select(k => (Key: k, Value: Strings(l)[k], Access: AccessKey(Strings(l)[k]))).ToList();
            return values.Where(v => v.Access is null).Select(v => $"{s.Where} [{l}] {v.Key} has none: {v.Value}")
                .Concat(values.Where(v => v.Access is not null).GroupBy(v => v.Access).Where(g => g.Count() > 1)
                    .Select(g => $"{s.Where} [{l}] {string.Join(", ", g.Select(v => v.Key))} share {g.Key}"));
        })),
    ];

    // the views a window shows one at a time in place of each other, each a template of its own
    private static List<string> Pages(string window) =>
    [
        .. XDocument.Load(Views[window]).Root!.Elements().Where(e => e.Name.LocalName == "Window.DataTemplates")
            .SelectMany(e => e.Elements()).SelectMany(e => e.Elements()).Select(e => e.Name.LocalName).Where(Views.ContainsKey),
    ];

    // the string keys of the controls a view always shows, with those of the views it holds; templates repeated per item are left out
    private static IEnumerable<string> KeysIn(string view, HashSet<string> seen)
    {
        if (!seen.Add(view))
        {
            return [];
        }
        var shown = Shown(XDocument.Load(Views[view]).Root!).ToList();
        return shown.Where(e => Controls.Contains(e.Name.LocalName)).Select(e => StringKey((string?)e.Attribute("Content"))).OfType<string>()
            .Concat(shown.Select(e => e.Name.LocalName).Where(n => n != view && Views.ContainsKey(n)).SelectMany(n => KeysIn(n, seen)));
    }

    private static IEnumerable<XElement> Shown(XElement element) =>
        element.Elements().Where(e => !e.Name.LocalName.EndsWith("Templates", StringComparison.Ordinal) && !e.Name.LocalName.EndsWith("Template", StringComparison.Ordinal))
            .SelectMany(e => Shown(e).Prepend(e));

    private static bool IsMenuItem(XElement element) => element.Name.LocalName == "MenuItem";

    private static string? KeyOf(XElement item) => StringKey((string?)item.Attribute("Header"));

    private static string? StringKey(string? value) => value is null ? null : StringKeyRegex().Match(value) is { Success: true } m ? m.Groups["key"].Value : null;

    private static Dictionary<string, string> Strings(string language) =>
        ResxFile.Read(Path.Combine(Repo.Root(), "src", "PatchStudio.App", "Resources", language.Length == 0 ? "Strings.resx" : $"Strings.{language}.resx"));

    // the letter after the first single underscore, as Avalonia's AccessText reads it; a doubled underscore is a literal one
    private static char? AccessKey(string text)
    {
        for (var i = 0; i < text.Length - 1; i++)
        {
            if (text[i] != '_')
            {
                continue;
            }
            if (text[i + 1] != '_')
            {
                return char.ToUpperInvariant(text[i + 1]);
            }
            i++;
        }
        return null;
    }

    [GeneratedRegex("""^\{x:Static res:Strings\.(?<key>\w+)\}$""")]
    private static partial Regex StringKeyRegex();
}
