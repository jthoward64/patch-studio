// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Traits;

namespace PatchStudio.Tests.Traits;

/// <summary>A project over two armors, a Plate Cuirass weighing 30 and an Iron Helmet weighing 5, and an Iron Sword weighing 9.</summary>
internal static class ArmoryProject
{
    public static SkyrimMo2 Game()
    {
        var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        var plate = armory.Armors.AddNew("PlateCuirass");
        (plate.Name, plate.Weight) = ("Plate Cuirass", 30);
        var helmet = armory.Armors.AddNew("IronHelmet");
        (helmet.Name, helmet.Weight) = ("Iron Helmet", 5);
        var sword = armory.Weapons.AddNew("IronSword");
        sword.Name = "Iron Sword";
        sword.BasicStats = new() { Weight = 9 };
        return game;
    }

    public static async Task<ProjectViewModel> Opened(SkyrimMo2 game)
    {
        var project = ProjectSetup.Open(game.Write(), game.Tree.Path("layouts"));
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 2, "the armors to be listed").ConfigureAwait(true);
        return project;
    }

    public static RecordRowViewModel Row(ProjectViewModel project, string name) => project.Records!.Rows.Single(r => r.Name == name);

    public static RecordFieldViewModel Weight(TraitsViewModel traits) => traits.Record.Numbers.Single(n => n.Label == Resources.Strings.EditWeight);
}
