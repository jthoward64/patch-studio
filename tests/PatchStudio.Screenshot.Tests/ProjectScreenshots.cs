// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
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
        var folder = Environment.GetEnvironmentVariable("PATCHSTUDIO_SCREENSHOTS");
        Assert.SkipWhen(string.IsNullOrEmpty(folder), "PATCHSTUDIO_SCREENSHOTS names no folder to write to");
        using var game = Armory();
        using var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        project.Layouts.Default = new LayoutChoice(true, preset);
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 4, "the armors to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows.Single(r => r.Name == "Steel Plate Armor"));
        var window = new Window
        {
            Width = 1600,
            Height = 1000,
            RequestedThemeVariant = theme == "dark" ? ThemeVariant.Dark : ThemeVariant.Light,
            Content = new ProjectView { DataContext = project },
        };
        window.Show();
        await Ui.Until(() => project.Traits!.Summary is not null, "the Traits for the armor").ConfigureAwait(true);

        Directory.CreateDirectory(folder!);
        window.CaptureRenderedFrame()!.Save(Path.Combine(folder!, $"project-{preset}-{theme}.png"), PngBitmapEncoderOptions.Default);
        window.Close();
    });

    // vanilla-like pieces: heavy or light, each with its slot's keyword and slot
    private static SkyrimMo2 Armory()
    {
        var game = new SkyrimMo2("ArmorHeavy", "ArmorLight", "ArmorCuirass", "ArmorHelmet", "ArmorBoots", "ArmorGauntlets");
        var armory = game.Mod("Armory");
        foreach (var (id, name, weight, kind, piece, slot) in new[]
        {
            ("SteelPlate", "Steel Plate Armor", 38f, "ArmorHeavy", "ArmorCuirass", 32),
            ("SteelHelmet", "Steel Plate Helmet", 5f, "ArmorHeavy", "ArmorHelmet", 31),
            ("LeatherBoots", "Leather Boots", 2f, "ArmorLight", "ArmorBoots", 37),
            ("ElvenGauntlets", "Elven Gauntlets", 1f, "ArmorLight", "ArmorGauntlets", 33),
        })
        {
            var armor = armory.Armors.AddNew(id);
            (armor.Name, armor.Weight) = (name, weight);
            armor.Keywords = [new FormLink<IKeywordGetter>(game.Keyword(kind)), new FormLink<IKeywordGetter>(game.Keyword(piece))];
            armor.BodyTemplate = new BodyTemplate { FirstPersonFlags = (BipedObjectFlag)Contract.BipedSlotFlags.Of([slot]) };
        }
        return game;
    }
}
