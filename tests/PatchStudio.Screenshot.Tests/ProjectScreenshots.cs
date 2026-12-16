// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using PatchStudio.Tests;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.Projects;

namespace PatchStudio.Screenshot.Tests;

/// <summary>The project window's panels in each shipped layout, written as PNGs for looking at spacing and colour.</summary>
/// <remarks>Runs when <c>PATCHSTUDIO_SCREENSHOTS</c> names a folder to write them to.</remarks>
public sealed class ProjectScreenshots
{
    public static TheoryData<string, string> Layouts => [.. LayoutLibrary.Presets.SelectMany(p => new[] { (p, "light"), (p, "dark") })];

    [Theory]
    [MemberData(nameof(Layouts))]
    public Task AProjectWithAnArmorSelected(string preset, string theme) => Headless.Run(async () =>
    {
        Shots.Folder();
        using var game = Armory.Write();
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        project.Layouts.Default = new LayoutChoice(true, preset);
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 4, "the armors to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows.Single(r => r.Name == "Steel Plate Armor"));
        var window = new Window
        {
            Width = 1600,
            Height = 1000,
            RequestedThemeVariant = Shots.Theme(theme),
            Content = new ProjectView { DataContext = project },
        };
        window.Show();
        await Ui.Until(() => project.Traits!.Summary is not null, "the Traits for the armor").ConfigureAwait(true);

        Shots.Save(window, $"project-{preset}-{theme}");
        window.Close();
    });

    public static TheoryData<string> Themes => ["light", "dark"];

    [Theory]
    [MemberData(nameof(Themes))]
    public Task AKeptTraitsTabInFront(string theme) => Headless.Run(async () =>
    {
        Shots.Folder();
        using var game = Armory.Write();
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 4, "the armors to be listed").ConfigureAwait(true);
        var armor = project.Records!.Rows.Single(r => r.Name == "Steel Plate Armor");
        ProjectSetup.Select(project, armor);
        var window = new Window
        {
            Width = 1600,
            Height = 1000,
            RequestedThemeVariant = Shots.Theme(theme),
            Content = new ProjectView { DataContext = project },
        };
        window.Show();
        await project.Records.KeepTraits.Execute(armor).ToTask().ConfigureAwait(true);
        await Ui.Until(() => project.Kept.Count == 1 && project.Kept[0].Traits.Summary is not null, "the kept tab's Traits").ConfigureAwait(true);

        Shots.Save(window, $"project-kept-tab-{theme}");
        window.Close();
    });
}
