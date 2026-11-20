// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Threading.Tasks;
using System.Xml.Linq;
using Avalonia.Controls;
using Avalonia.VisualTree;
using PatchStudio.Core.Patchers;
using PatchStudio.Resources;
using PatchStudio.ViewModels;
using PatchStudio.ViewModels.About;
using PatchStudio.Views;
using Shouldly;

namespace PatchStudio.Tests.Views;

public sealed class AboutTests
{
    [Theory]
    [InlineData("1.0.0+0123456789abcdef", "1.0.0 (0123456)")]
    [InlineData("2.1.0-beta+abc", "2.1.0-beta (abc)")]
    [InlineData("1.0.0", "1.0.0")]
    [InlineData("1.0.0+", "1.0.0")]
    public void AVersionShowsItsCommitShortened(string informational, string shown) => AppVersion.Of(informational).ShouldBe(shown);

    [Fact]
    public void EveryPackageTheAppShipsIsCreditedAndEveryCreditIsShipped()
    {
        var shipped = Repo.Sources("src", ".csproj")
            .SelectMany(p => XDocument.Load(p).Descendants("PackageReference"))
            .Where(r => (string?)r.Attribute("PrivateAssets") != "all")
            .Select(r => (string)r.Attribute("Include")!)
            .ToHashSet();
        var credited = Credits.All.SelectMany(c => c.Packages).ToList();

        credited.ShouldBeUnique();
        credited.ShouldBe(shipped, ignoreOrder: true);
    }

    [Fact]
    public Task HelpOffersAboutWhichShowsTheVersionTheLicenceAndEveryComponent() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var data = new UserData(game.Tree.Path("modlists.xml"), game.Tree.Path("settings.xml"), game.Tree.Path("gui.xml"), () => []);
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), data);
        var window = new MainWindow { ViewModel = main };
        var shown = 0;
        main.ShowAbout.RegisterHandler(context =>
        {
            shown++;
            context.SetOutput(Unit.Default);
        });
        window.Show();

        var help = window.GetVisualDescendants().OfType<MenuItem>().Single(m => (string?)m.Header == Strings.MenuHelp);
        var about = help.Items.OfType<MenuItem>().Single();
        about.Header.ShouldBe(Strings.MenuAbout);
        about.Command.ShouldBeSameAs(main.About);
        await main.About.Execute().ToTask().ConfigureAwait(true);
        shown.ShouldBe(1);
        window.Close();

        using var errors = BindingErrors.Capture();
        var dialog = new AboutWindow();
        dialog.Show();
        var texts = dialog.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text).ToList();
        texts.ShouldContain(Formats.Format(Formats.AboutVersion, AppVersion.Current));
        texts.ShouldContain(Strings.AboutLicence);
        AppVersion.Current.ShouldNotBeNullOrWhiteSpace();
        foreach (var credit in Credits.All)
        {
            texts.ShouldContain(credit.Name);
            texts.ShouldContain(credit.Licence);
        }
        dialog.Close();
        errors.Logged.ShouldBeEmpty();
    });
}
