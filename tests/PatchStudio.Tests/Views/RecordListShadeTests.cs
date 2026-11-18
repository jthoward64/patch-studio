// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using PatchStudio.Core.Projects;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.Projects;
using Shouldly;

namespace PatchStudio.Tests.Views;

public sealed class RecordListShadeTests
{
    [Fact]
    public Task RowsAreShadedForTheProjectsEditsOverAnotherPluginsOverride() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var armory = game.Mod("Armory");
        var plain = armory.Armors.AddNew("Plain");
        plain.Name = "Plain";
        var patched = armory.Armors.AddNew("Patched");
        patched.Name = "Patched";
        var edited = armory.Armors.AddNew("Edited");
        edited.Name = "Edited";
        game.Mod("Patch").Armors.GetOrAddAsOverride(patched);
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 3, "the armors to be listed").ConfigureAwait(true);
        await project.Act.Execute([new ApplyTrait("vanilla:ArmorHeavy", [edited.FormKey])]).ToTask().ConfigureAwait(true);
        var view = new RecordListView { DataContext = project.Records };
        var window = new Window { Width = 1000, Height = 600, Content = view };
        window.Show();
        RowShade Shade(string name) => project.Records!.Rows.Single(r => r.Name == name).Shade;

        await Ui.Until(() => Shade("Edited") == RowShade.Edited, "the edited armor shaded").ConfigureAwait(true);
        Shade("Patched").ShouldBe(RowShade.Overridden);
        Shade("Plain").ShouldBe(RowShade.None);
        RowShades.BrushOf(RowShade.Edited).ShouldNotBeNull();
        RowShades.BrushOf(RowShade.Overridden).ShouldNotBeNull();
        await Ui.Until(() => window.GetVisualDescendants().OfType<DataGridRow>().Count(r => r.DataContext is RecordRowViewModel) == 3, "the rows drawn").ConfigureAwait(true);
        foreach (var row in window.GetVisualDescendants().OfType<DataGridRow>().Where(r => r.DataContext is RecordRowViewModel))
        {
            row.Background.ShouldBe(RowShades.BrushOf(((RecordRowViewModel)row.DataContext!).Shade));
        }
        window.Close();
    });
}
