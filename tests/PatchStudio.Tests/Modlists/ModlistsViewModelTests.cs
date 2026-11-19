// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Core.Modlists.Storage;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Modlists;
using Shouldly;

namespace PatchStudio.Tests.Modlists;

public sealed class ModlistsViewModelTests
{
    [Fact]
    public Task AnAddedMo2ModlistLoadsItsModsAndIsAppliedWithItsExclusions() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory");
        game.Mod("Wardrobe");
        game.Write();
        var ini = game.Tree.Path("MO2/ModOrganizer.ini");
        var store = game.Tree.Path("modlists.xml");
        using var dialog = new ModlistsViewModel(store, Empty, []);
        dialog.IsDirty.ShouldBeFalse();

        await dialog.Add.Execute(Option(Strings.SourceMo2)).ToTask().ConfigureAwait(true);
        dialog.IsDirty.ShouldBeTrue();
        var item = dialog.Selected!;
        item.Name = "Test list";
        var editor = item.Source.ShouldBeOfType<Mo2EditorViewModel>();
        editor.Instance.Value = ini;
        editor.Profiles.ShouldBe(["P"]);
        editor.Profile = "P";
        await Ui.Until(() => item.Mods.Count == 2, "the mods to load", () => $"{item.Mods.Count} mods, error {item.LoadError}").ConfigureAwait(true);
        item.GameName.ShouldNotBe(Strings.UnknownGame);
        item.Mods.Single(m => m.Name == "Wardrobe").Excluded = true;
        await Ui.Until(() => item.HasDroppedPlugins, "the excluded mod's plugin to drop").ConfigureAwait(true);
        item.DroppedPlugins.ShouldHaveSingleItem().ShouldContain("Wardrobe.esp");

        dialog.Apply().ShouldBeNull();

        dialog.IsDirty.ShouldBeFalse();
        var saved = ModlistStore.Load(store).Unwrap().Modlists.ShouldHaveSingleItem();
        saved.Name.ShouldBe("Test list");
        saved.Source.ShouldBe(new Mo2Profile(ini, "P"));
        saved.ExcludedMods.ShouldBe(["Wardrobe"]);
    });

    [Fact]
    public Task AnAddedAmethystModlistOffersTheProfilesOfTheStagingFolderEntered() => Headless.Run(async () =>
    {
        using var tree = new TempTree();
        var staging = TestAmethyst.Staging(tree, TestAmethyst.Skyrim, "{}");
        using var dialog = new ModlistsViewModel(tree.Path("modlists.xml"), Empty, []);

        await dialog.Add.Execute(Option(Strings.SourceAmethyst)).ToTask().ConfigureAwait(true);
        var editor = dialog.Selected!.Source.ShouldBeOfType<AmethystEditorViewModel>();
        editor.Staging.Value = staging;

        editor.Profiles.ShouldBe(["P"]);
    });

    [Fact]
    public Task AModlistMissingItsSourceIsNotAppliedAndStaysAChange() => Headless.Run(async () =>
    {
        using var tree = new TempTree();
        var store = tree.Path("modlists.xml");
        using var dialog = new ModlistsViewModel(store, Empty, []);

        await dialog.Add.Execute(Option(Strings.SourceMo2)).ToTask().ConfigureAwait(true);
        dialog.Apply().ShouldBe(Strings.ModlistsIncomplete);

        dialog.IsDirty.ShouldBeTrue();
        File.Exists(store).ShouldBeFalse();
    });

    [Fact]
    public Task AnEditUndoneIsNoChangeAndAStoreFromANewerVersionIsNotApplied() => Headless.Run(() =>
    {
        using var tree = new TempTree();
        var discovered = Modlist.Discovered("Found", new GameDataFolder(Mutagen.Bethesda.GameRelease.SkyrimSE, tree.Dir("game"), tree.File("plugins.txt")));
        using var dialog = new ModlistsViewModel(tree.Path("modlists.xml"), Empty with { ReadOnly = true }, [discovered]);
        var item = dialog.Selected!;

        item.Starred = !item.Starred;
        dialog.IsDirty.ShouldBeTrue();
        item.Starred = !item.Starred;
        dialog.IsDirty.ShouldBeFalse();
        item.Starred = !item.Starred;

        dialog.Apply().ShouldBe(Strings.ModlistsReadOnly);
        dialog.IsDirty.ShouldBeTrue();
        return Task.CompletedTask;
    });

    [Fact]
    public Task DiscoveredModlistsCannotBeEditedOrDeletedButAddedOnesCan() => Headless.Run(async () =>
    {
        using var tree = new TempTree();
        var discovered = Modlist.Discovered("Found", new GameDataFolder(Mutagen.Bethesda.GameRelease.SkyrimSE, tree.Dir("game"), tree.File("plugins.txt")));
        using var dialog = new ModlistsViewModel(tree.Path("modlists.xml"), Empty, [discovered]);
        bool? canDelete = null;
        using var watch = dialog.Delete.CanExecute.Subscribe(c => canDelete = c);

        dialog.Selected!.Discovered.ShouldBeTrue();
        dialog.Selected.Source.ReadOnly.ShouldBeTrue();
        canDelete.ShouldBe(false);
        await dialog.Add.Execute(Option(Strings.SourceGameData)).ToTask().ConfigureAwait(true);

        dialog.Selected!.Source.ReadOnly.ShouldBeFalse();
        canDelete.ShouldBe(true);
    });

    private static StoredModlists Empty { get; } = new([], [], ReadOnly: false);

    private static NewModlistOption Option(string label) => ModlistsViewModel.NewOptions.Single(o => o.Label == label);
}
