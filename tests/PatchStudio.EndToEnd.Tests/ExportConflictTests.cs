// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests;

public sealed class ExportConflictTests
{
    [Theory]
    [InlineData(ExportFormat.Plugin, null, true)]
    [InlineData(ExportFormat.PatcherConfig, "kid", true)]
    // SkyPatcher reads the armor folder's own files before its subfolders, so the export's file comes after the installed one
    [InlineData(ExportFormat.PatcherConfig, "skypatcher", false)]
    public void AnExportedEditIsWarnedOfWhenAFrameworkAfterItInGameUndoesIt(ExportFormat format, string? writer, bool undone)
    {
        using var game = new SkyrimMo2("ArmorHeavy", "ArmorLight");
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        plate.Name = "Plate Cuirass";
        plate.BodyTemplate = new BodyTemplate { ArmorType = ArmorType.HeavyArmor, FirstPersonFlags = BipedObjectFlag.Body };
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher.ini", "[Patcher]\niEnableArmorPatching=1\n");
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher/armor/a.ini", $"filterByArmors=Armory.esp|{plate.FormKey.ID:X}:keywordsToRemove=ArmorHeavy\n");
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, new Project(modlist.Id, []));
        session.Do([new AddRule(new Edit(plate.FormKey, new AddKeyword(new KeywordForm(game.Keyword("ArmorHeavy")))))]);
        if (writer is not null)
        {
            session.ChooseFormat(new EditType(nameof(AddKeyword), "Armor"), writer);
        }

        var conflicts = session.RuntimeConflicts(format, "Out");

        conflicts.ShouldBe(undone ? [new RuntimeConflict(plate.FormKey, "Plate Cuirass", new KeywordAspect(new KeywordForm(game.Keyword("ArmorHeavy"))),
            new RuntimeOrigin("SkyPatcher", new RuleSource("SKSE/Plugins/SkyPatcher/armor/a.ini", 1), "SkyPatcher"))] : []);
    }
}
