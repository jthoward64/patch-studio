// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.NpcAppearance;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.BodySlide;
using PatchStudio.ViewModels.NpcAppearance;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.BodySlide;
using PatchStudio.Views.NpcAppearance;
using PatchStudio.Views.Projects;
using Shouldly;

namespace PatchStudio.Tests.Views;

/// <summary>A row focused by anything but the grid is scrolled to, also when the grid has yet to lay its rows out.</summary>
public sealed class FocusedRowTests
{
    private const int Count = 60;
    private const int Far = 45;

    [Theory]
    [InlineData("Armor")]
    [InlineData("Weapon")]
    public Task ARecordJumpedToIsOnScreenAlsoWhenItsTypeIsListedForIt(string type) => Headless.Run(async () =>
    {
        using var game = Listed(out var mod);
        using var project = ProjectSetup.Open(game.Write());
        var list = await Records(project).ConfigureAwait(true);
        var window = Shown(new RecordListView { DataContext = list });
        await OnScreen(window, list.Rows[0]).ConfigureAwait(true);

        Jump(list, type, type == "Armor" ? mod.Armors.ElementAt(Far).FormKey : mod.Weapons.ElementAt(Far).FormKey);

        await Ui.Until(() => list.Selected?.EditorId == $"{type}{Far}", "the record selected").ConfigureAwait(true);
        await OnScreen(window, list.Selected!).ConfigureAwait(true);
        window.Close();
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task ARecordJumpedToWhileTheListIsOutOfSightIsOnScreenOnceItShows(bool inWindow) => Headless.Run(async () =>
    {
        using var game = Listed(out var mod);
        using var project = ProjectSetup.Open(game.Write());
        var list = await Records(project).ConfigureAwait(true);
        var view = new RecordListView { DataContext = list };
        var host = new Border { IsVisible = false, Child = inWindow ? view : null };
        var window = Shown(host);

        Jump(list, "Armor", mod.Armors.ElementAt(Far).FormKey);
        Dispatcher.UIThread.RunJobs();
        host.Child = view;
        host.IsVisible = true;

        await OnScreen(window, list.Selected!).ConfigureAwait(true);
        window.Close();
    });

    [Fact]
    public Task AListScrolledAwayFromItsFocusedRowIsAsItWasWhenComeBackTo() => Headless.Run(async () =>
    {
        using var game = Listed(out var mod);
        using var project = ProjectSetup.Open(game.Write());
        var list = await Records(project).ConfigureAwait(true);
        var view = new RecordListView { DataContext = list };
        var host = new Border { Child = view };
        var window = Shown(host);
        Jump(list, "Armor", mod.Armors.ElementAt(Far).FormKey);
        await OnScreen(window, list.Selected!).ConfigureAwait(true);
        window.GetVisualDescendants().OfType<DataGrid>().Single().ScrollIntoView(list.Rows[0], null);
        await OnScreen(window, list.Rows[0]).ConfigureAwait(true);

        host.Child = null;
        Dispatcher.UIThread.RunJobs();
        host.Child = view;

        await OnScreen(window, list.Rows[0]).ConfigureAwait(true);
        for (var i = 0; i < 5; i++)
        {
            Dispatcher.UIThread.RunJobs();
            await Task.Delay(10).ConfigureAwait(true);
        }
        Rows(window).ShouldNotContain(list.Selected);
        window.Close();
    });

    [Fact]
    public Task AnNpcSelectedWhileTheListIsOutOfSightIsOnScreenOnceItShows() => Headless.Run(async () =>
    {
        var plugin = ModKey.FromFileName("People.esp");
        using var list = new NpcListViewModel();
        list.Read(new(
            [.. Enumerable.Range(0, Count).Select(i => new NpcOptions(new FormKey(plugin, (uint)(0x800 + i)), Numbered("Npc", i), [], plugin, null, null))],
            null!, new Dictionary<FormKey, Core.Records.RecordSummary>(), form => form.ToString(), [], []));
        list.Filters.Remove(list.Filters.Chips.Single());
        var host = new Border { IsVisible = false, Child = new NpcListView { DataContext = list } };
        var window = Shown(host);

        list.Selected = list.Rows[Far];
        Dispatcher.UIThread.RunJobs();
        host.IsVisible = true;

        await OnScreen(window, list.Selected).ConfigureAwait(true);
        window.Close();
    });

    [Fact]
    public Task AnOutfitSelectedWhileTheListIsOutOfSightIsOnScreenOnceItShows() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        const string Root = "CalienteTools/BodySlide";
        game.Files("Outfits", $"{Root}/ShapeData/S/s.nif", "shape");
        game.Files("Outfits", $"{Root}/SliderSets/all.osp", $"""<SliderSetInfo version="1">{string.Concat(Enumerable.Range(0, Count).Select(i =>
            $"""<SliderSet name="{Numbered("Outfit", i)}"><DataFolder>S</DataFolder><SourceFile>s.nif</SourceFile><OutputPath>meshes</OutputPath><OutputFile>o{i}</OutputFile><Shape target="S">S</Shape></SliderSet>"""))}</SliderSetInfo>""");
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null, "the project").ConfigureAwait(true);
        await project.Layers.AddBodySlide.Execute().ToTask().ConfigureAwait(true);
        var list = (OutfitListViewModel)project.Workspaces!.Current.List;
        await Ui.Until(() => list.Rows.Count == Count, "the outfits listed").ConfigureAwait(true);
        var host = new Border { IsVisible = false, Child = new OutfitListView { DataContext = list } };
        var window = Shown(host);

        list.Selected = list.Rows[Far];
        Dispatcher.UIThread.RunJobs();
        host.IsVisible = true;

        await OnScreen(window, list.Selected).ConfigureAwait(true);
        window.Close();
    });

    private static string Numbered(string name, int number) => name + number.ToString("00", CultureInfo.InvariantCulture);

    // more armors and weapons than fit on screen
    private static SkyrimMo2 Listed(out SkyrimMod mod)
    {
        var game = new SkyrimMo2();
        mod = game.Mod("Armory");
        for (var i = 0; i < Count; i++)
        {
            mod.Armors.AddNew(Numbered("Armor", i)).Name = Numbered("Armor ", i);
            mod.Weapons.AddNew(Numbered("Weapon", i)).Name = Numbered("Weapon ", i);
        }
        return game;
    }

    private static async Task<RecordListViewModel> Records(ProjectViewModel project)
    {
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == Count, "the armors listed").ConfigureAwait(true);
        return project.Records!;
    }

    // as opening a record from Health does
    private static void Jump(RecordListViewModel list, string type, FormKey record)
    {
        var kind = list.Kinds.First(k => k.Name == type);
        list.Kind = kind;
        list.Reveal(kind, record);
    }

    private static Window Shown(Control content)
    {
        var window = new Window { Width = 1000, Height = 400, Content = content };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    private static Task OnScreen(Window window, object row) =>
        Ui.Until(() => Rows(window).Contains(row), "the row on screen", () => $"{Rows(window).Count} others are");

    private static List<object?> Rows(Window window) =>
        [.. window.GetVisualDescendants().OfType<DataGridRow>().Where(r => r.IsVisible && r.Bounds.Height > 0).Select(r => r.DataContext)];
}
