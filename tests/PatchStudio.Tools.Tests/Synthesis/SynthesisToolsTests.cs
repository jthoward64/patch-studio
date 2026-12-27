// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using PatchStudio.Resources;
using PatchStudio.Synthesis;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Synthesis;
using PatchStudio.Views.Synthesis;
using Shouldly;
using BindingErrors = PatchStudio.Tests.Views.BindingErrors;

namespace PatchStudio.Tests.Synthesis;

/// <summary>The dialog that says which programs Synthesis needs are missing: when it is asked, and what it offers in the Flatpak and out of it.</summary>
public sealed class SynthesisToolsTests
{
    private static readonly PatcherTools All = new(new Version(11, 0, 100), true, true);
    private static readonly PatcherTools None = new(null, false, false);
    private static readonly string[] Buttons = ["GetDotnet", "GetGit", "GetWinFsp", "Again", "Continue"];

    [Fact]
    public Task AMissingProgramIsAskedAboutBeforeThePickerWhichOpensOnlyOnGoingOn() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Cuirass");
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null, "the project to open").ConfigureAwait(true);
        project.SynthesisRegistryAsync = _ => Task.FromResult<IReadOnlyList<RegistryPatcher>>([]);
        List<string> asked = [];
        var goOn = false;
        using var tools = project.AskSynthesisTools.RegisterHandler(context =>
        {
            asked.Add("tools");
            context.Input.GitNeeded.ShouldBeFalse();
            context.SetOutput(goOn);
        });
        using var picking = project.AskSynthesisPatcher.RegisterHandler(context =>
        {
            asked.Add("picker");
            context.SetOutput(false);
        });
        async Task<string> Asked(PatcherTools found, bool then)
        {
            asked.Clear();
            (project.SynthesisTools, goOn) = (() => found, then);
            await project.Layers.AddSynthesis.Execute().ToTask().ConfigureAwait(true);
            return string.Join(", ", asked);
        }

        (await Asked(None, false).ConfigureAwait(true)).ShouldBe("tools");
        (await Asked(All with { Git = false }, true).ConfigureAwait(true)).ShouldBe("tools, picker");
        (await Asked(All with { Mounts = false }, false).ConfigureAwait(true)).ShouldBe("tools");
        (await Asked(All, false).ConfigureAwait(true)).ShouldBe("picker");
    });

    [Fact]
    public Task CheckingAgainFindsWhatWasInstalledAndLetsTheUserGoOn() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        var found = None;
        var tools = new SynthesisToolsViewModel(found, () => found, gitNeeded: false, inFlatpak: false, onWindows: false);
        var window = new SynthesisToolsWindow(tools);
        window.Show();
        Shown(window).ShouldBe(["GetDotnet", "GetGit", "Again", "Continue"]);
        (Text(window, "Sdk"), Text(window, "Git")).ShouldBe((Strings.SynthesisToolsMissing, Strings.SynthesisToolsMissingGit));
        window.FindControl<Button>("Continue")!.IsEffectivelyEnabled.ShouldBeFalse();

        found = new PatcherTools(new Version(8, 0, 404), true, false);
        await tools.CheckAgain.Execute().ToTask().ConfigureAwait(true);

        Shown(window).ShouldBe(["GetDotnet", "Again", "Continue"]);
        (Text(window, "Sdk"), Text(window, "Git")).ShouldBe((Formats.Format(Formats.SynthesisToolsOld, "8.0.404", 10), Strings.SynthesisToolsFound));
        window.FindControl<Button>("Continue")!.IsEffectivelyEnabled.ShouldBeFalse();

        found = All with { Mounts = false };
        await tools.CheckAgain.Execute().ToTask().ConfigureAwait(true);

        Text(window, "Mounts").ShouldBe(Strings.SynthesisToolsMissingFuse);
        window.FindControl<Button>("Continue")!.IsEffectivelyEnabled.ShouldBeFalse();

        found = All;
        await tools.CheckAgain.Execute().ToTask().ConfigureAwait(true);

        Shown(window).ShouldBe(["Again", "Continue"]);
        Text(window, "Sdk").ShouldBe(Formats.Format(Formats.SynthesisToolsFoundVersion, "11.0.100"));
        Text(window, "Mounts").ShouldBe(Strings.SynthesisToolsFound);
        window.FindControl<Button>("Continue")!.IsEffectivelyEnabled.ShouldBeTrue();
        window.Close();
        errors.Logged.ShouldBeEmpty();
    });

    [Fact]
    public Task TheFlatpakOffersItsExtensionInPlaceOfTheDownloads() => Headless.Run(() =>
    {
        var window = new SynthesisToolsWindow(new SynthesisToolsViewModel(new PatcherTools(null, true, true), () => None, gitNeeded: false, inFlatpak: true, onWindows: false));
        window.Show();

        window.FindControl<StackPanel>("Extension")!.IsEffectivelyVisible.ShouldBeTrue();
        Shown(window).ShouldBeEmpty();
        window.GetVisualDescendants().OfType<SelectableTextBlock>().Select(t => t.Text).ShouldContain(SynthesisToolsViewModel.InstallCommand);
        window.Close();
        return Task.CompletedTask;
    });

    [Fact]
    public Task OnWindowsItAsksForWinFspAndOffersItsPage() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        var found = All with { Mounts = false };
        var tools = new SynthesisToolsViewModel(found, () => found, gitNeeded: false, inFlatpak: false, onWindows: true);
        var window = new SynthesisToolsWindow(tools);
        window.Show();

        window.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text).ShouldContain("WinFsp");
        Text(window, "Mounts").ShouldBe(Strings.SynthesisToolsMissingWinFsp);
        Shown(window).ShouldBe(["GetWinFsp", "Again", "Continue"]);
        window.FindControl<Button>("Continue")!.IsEffectivelyEnabled.ShouldBeFalse();

        found = All;
        await tools.CheckAgain.Execute().ToTask().ConfigureAwait(true);

        Text(window, "Mounts").ShouldBe(Strings.SynthesisToolsFound);
        Shown(window).ShouldBe(["Again", "Continue"]);
        window.Close();
        errors.Logged.ShouldBeEmpty();
    });

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void OnlyAPatcherFromARepositoryNeedsGitToGoOn(bool repository, bool goesOn) =>
        new SynthesisToolsViewModel(All with { Git = false }, () => All, repository, inFlatpak: false, onWindows: false).CanContinue.ShouldBe(goesOn);

    [Fact]
    public void TheExtensionOfferedIsTheOneTheFlatpakTakesAndItsLinkKeepsItsCapitals()
    {
        var manifest = File.ReadAllLines(Path.Combine(Repo.Root(), "build", "flatpak", "dev.jthoward.PatchStudio.yml")).Select(l => l.Trim()).ToList();
        var at = manifest.IndexOf(SynthesisToolsViewModel.Extension + ":");
        at.ShouldBeGreaterThan(0);
        var branch = manifest.Skip(at).First(l => l.StartsWith("version:", StringComparison.Ordinal)).Split('\'')[1];

        SynthesisToolsViewModel.InstallCommand.ShouldBe($"flatpak install flathub {SynthesisToolsViewModel.Extension}//{branch}");
        SynthesisToolsViewModel.SoftwareCenterPage.AbsoluteUri.ShouldBe($"appstream:{SynthesisToolsViewModel.Extension}");
    }

    private static string? Text(SynthesisToolsWindow window, string name) => window.FindControl<TextBlock>(name)!.Text;

    private static List<string> Shown(SynthesisToolsWindow window) =>
        [.. Buttons.Where(n => window.FindControl<Button>(n)!.IsEffectivelyVisible)];
}
