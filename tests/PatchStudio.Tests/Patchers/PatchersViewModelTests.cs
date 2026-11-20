// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patchers;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Settings;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Patchers;
using Shouldly;

namespace PatchStudio.Tests.Patchers;

// turning a patcher on or off saves to the user's own settings file, so these only read
public sealed class PatchersViewModelTests
{
    [Fact]
    public void ListsTheInstalledPatchersByNameAndShowsThoseTurnedOffAsOff()
    {
        using var tree = new TempTree();
        var settings = CoreSettings.Load(tree.File("settings.xml", """<settings xmlns="urn:patchstudio:settings" version="0"><patchers><disabled id="kid" /></patchers></settings>"""));

        var patchers = new PatchersViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), settings);

        patchers.HasFailures.ShouldBeFalse();
        patchers.Patchers.Select(p => p.Name).ShouldBe(patchers.Patchers.Select(p => p.Name).Order(StringComparer.CurrentCulture));
        patchers.Patchers.Count.ShouldBe(BuiltPatchers.All.Count);
        patchers.Patchers.Single(p => p.Name == BuiltPatchers.Get("kid").Manifest.Name).Enabled.ShouldBeFalse();
        patchers.Patchers.Count(p => !p.Enabled).ShouldBe(1);
        patchers.Patchers.ShouldAllBe(p => p.Details.Length > 0);
    }

    [Fact]
    public void ShowsQuietPatchersCoverageAndMissingModsAndRestoresSuggestingWithoutEither()
    {
        using var tree = new TempTree();
        var settings = CoreSettings.Load(tree.File("settings.xml",
            """<settings xmlns="urn:patchstudio:settings" version="0"><patchers><quiet id="kid" /></patchers><coverage enabled="true" /><missing offered="true" /></settings>"""));

        var patchers = new PatchersViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), settings);

        patchers.Coverage.ShouldBeTrue();
        patchers.OffersMissing.ShouldBeTrue();
        patchers.Patchers.Where(p => !p.Suggests).Select(p => p.Id).ShouldBe(["kid"]);
        patchers.IsDefault.ShouldBeFalse();
        patchers.IsDirty.ShouldBeFalse();

        patchers.RestoreDefaults();

        patchers.Coverage.ShouldBeFalse();
        patchers.OffersMissing.ShouldBeFalse();
        patchers.Patchers.ShouldAllBe(p => p.Enabled && p.Suggests);
        patchers.IsDefault.ShouldBeTrue();
        patchers.IsDirty.ShouldBeTrue();
    }

    [Fact]
    public void OfferingMissingModsTraitsIsSavedOnApply()
    {
        using var tree = new TempTree();
        var path = tree.Path("settings.xml");
        var patchers = new PatchersViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), CoreSettings.Load(path)) { OffersMissing = true };

        patchers.IsDirty.ShouldBeTrue();
        patchers.Apply();

        patchers.IsDirty.ShouldBeFalse();
        CoreSettings.Load(path).OffersMissing.ShouldBeTrue();
    }

    [Fact]
    public Task WithAProjectOpenEachPatcherSaysWhatItReadsInGameAndWhatItWritesAndNothingOtherwise() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var modlist = game.Write();
        var open = SkyrimMo2.Open(modlist, new Project(modlist.Id, [])).Patchers;
        var (loaded, settings) = (PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), CoreSettings.Load(game.Tree.Path("none.xml")));

        var patchers = new PatchersViewModel(loaded, settings, open);
        // each patcher is read on its own, so every row is waited for
        var described = open.Sessions.ToDictionary(
            s => s.Patcher.Id, s => s.Session.RuntimeLayers.Count(l => l.Info.Description is not null) + s.Session.Writers.Count(w => w.Info.Description is not null));
        await Ui.Until(() => described.All(d => patchers.Patchers.Single(p => p.Id == d.Key).Parts.Count == d.Value), "what the patchers read and write",
            () => string.Join(", ", described.Select(d => $"{d.Key} {patchers.Patchers.Single(p => p.Id == d.Key).Parts.Count}/{d.Value}"))).ConfigureAwait(true);

        var kid = open.Writers.Single(w => w.Info.Id == "kid").Info;
        patchers.Patchers.Single(p => p.Id == "kid").Parts.ShouldContain(Formats.Format(Formats.PatcherPart, WriterText.Name(kid), "A _KID.ini that adds keywords in game; KID cannot remove keywords"));
        patchers.Patchers.Where(p => p.Inactive is not null).ShouldAllBe(p => p.Parts.Count == 0);
        patchers.Patchers.Sum(p => p.Parts.Count).ShouldBeGreaterThan(1);
        new PatchersViewModel(loaded, settings).Patchers.ShouldAllBe(p => p.Parts.Count == 0 && p.Inactive == null);
    });

    [Fact]
    public Task APatchersLayersAreReadOffTheUiThreadAndOneThatFailsToReadSaysWhyInItsOwnRow() => Headless.Run(async () =>
    {
        using var slow = new SlowLayersPatcher("slow", throws: false);
        using var broken = new SlowLayersPatcher("broken", throws: true);
        var open = PatcherSessions.Open([slow, broken], null!);
        using var tree = new TempTree();

        // the gate is shut, so a read on this thread would block until the test failed
        var patchers = new PatchersViewModel(new PatcherLoadResult([new LoadedPatcher(slow, "slow"), new LoadedPatcher(broken, "broken")], []), CoreSettings.Load(tree.Path("none.xml")), open);
        IReadOnlyList<string> Parts(string id) => patchers.Patchers.Single(p => p.Id == id).Parts;

        await Ui.Until(() => Parts("broken").Count > 0, "the failure to read").ConfigureAwait(true);
        Parts("broken").ShouldHaveSingleItem().ShouldContain(SlowLayersPatcher.Failure);
        Parts("slow").ShouldBeEmpty();
        slow.Release();
        await Ui.Until(() => Parts("slow").Count > 0, "the slow layer read").ConfigureAwait(true);
        Parts("slow").ShouldBe([Formats.Format(Formats.PatcherPart, "Slow", SlowLayersPatcher.Description)]);
    });

    [Fact]
    public void APatcherFolderThatFailsToLoadIsListedAsAFailure()
    {
        using var tree = new TempTree();
        tree.File("patchers/Broken/Broken.dll", "not an assembly");

        var patchers = new PatchersViewModel(PatcherLoader.LoadAll(tree.Path("patchers")), CoreSettings.Load(tree.Path("none.xml")));

        patchers.Patchers.ShouldBeEmpty();
        patchers.HasFailures.ShouldBeTrue();
        patchers.Failures.ShouldHaveSingleItem().ShouldStartWith("Broken: ");
    }
}
