// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Projects;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Export;
using PatchStudio.Views.Export;
using PatchStudio.Views.Projects;
using PatchStudio.Views.Traits;
using Shouldly;

namespace PatchStudio.Tests.Views;

public sealed class ViewBindingTests
{
    [Fact]
    public Task TheRecordListAndTraitsShowALoadedProjectWithoutBindingErrors() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        using var game = Armory(out _);
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows.Single());
        var window = new Window
        {
            Width = 1400,
            Height = 900,
            Content = new Grid
            {
                ColumnDefinitions = ColumnDefinitions.Parse("*,*"),
                Children = { new RecordListView { DataContext = project.Records }, new TraitsView { DataContext = project.Traits, [Grid.ColumnProperty] = 1 } },
            },
        };

        window.Show();
        await Ui.Until(() => Shows(window, "Plate Cuirass") && Shows(window, "Light"), "the armor and its Traits on screen").ConfigureAwait(true);
        window.Close();

        errors.Logged.ShouldBeEmpty();
    });

    [Fact]
    public Task TheExportWindowShowsItsPlanAndFormatChoicesWithoutBindingErrors() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        using var game = Armory(out var plate);
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, new Project(modlist.Id, []));
        session.Do([new ApplyTrait("vanilla:ArmorHeavy", [plate])]);
        var export = new ExportViewModel(session, session.ChooseFormat, game.Tree.Path("out"), "Out");
        var window = new ExportWindow { ViewModel = export };

        window.Show();
        await Ui.Until(() => export.Plan.CanWrite && export.Plan.Lines.All(l => Shows(window, l)), "the plan on screen").ConfigureAwait(true);
        export.ToPatcherConfig = true;
        await Ui.Until(() => export.HasChoices && export.Choices.All(c => Shows(window, c.Label)), "the format choices on screen").ConfigureAwait(true);
        window.Close();

        errors.Logged.ShouldBeEmpty();
    });

    private static bool Shows(Window window, string text) => window.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == text);

    // a heavy-or-light armor wrongly keyworded light
    private static SkyrimMo2 Armory(out FormKey plate)
    {
        var game = new SkyrimMo2("ArmorHeavy", "ArmorLight");
        var armor = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        armor.Name = "Plate Cuirass";
        armor.Keywords = [new FormLink<IKeywordGetter>(game.Keyword("ArmorLight"))];
        plate = armor.FormKey;
        return game;
    }
}
