// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests;

/// <summary>DSD's installed strings shown on records, taken into the project as rules, saved, reopened and exported as DSD's own JSON again.</summary>
public sealed class DsdEndToEndTests
{
    private const string File = "SKSE/Plugins/DynamicStringDistributor/Levers.esp/icons.json";

    [Fact]
    public void InstalledStringsShowOnRecordsAndTakenInTheyExportAsTheSameJsonAfterAReopen()
    {
        using var game = new SkyrimMo2();
        var levers = game.Mod("Levers");
        var lever = levers.Activators.AddNew("Lever");
        lever.ActivateTextOverride = "Pull";
        var sword = levers.Weapons.AddNew("Sword");
        game.Files("DSD", "SKSE/Plugins/DynamicStringDistributor.dll", "");
        game.Files("Icons", File, $$"""
            [
                {"form_id": "0x{{lever.FormKey.ID:X}}|Levers.esp", "type": "ACTI RNAM", "string": "<font face='$Iconographia'>G</font>"},
                {"form_id": "0x{{sword.FormKey.ID:X}}|Levers.esp", "type": "WEAP FULL", "string": "Blade"}
            ]
            """);
        var session = SkyrimMo2.Open(game.Write(), Project.Of([]));
        var activator = session.Contexts(session.Records.Kind("Activator"), session.Records.Catalog(session.Records.Kind("Activator")).Records).Single();
        var shown = new SetText(RecordText.ActivateText, "<font face='$Iconographia'>G</font>");

        activator.Text(RecordText.ActivateText, null).ShouldBe("Pull");
        var baseline = session.Baseline(activator).ShouldHaveSingleItem();
        baseline.Edit.Change.ShouldBe(shown);
        baseline.Origin.ShouldBeOfType<RuntimeOrigin>().ShouldBe(new RuntimeOrigin("Dynamic String Distributor (DSD)", new RuleSource(File, 2), "Icons"));
        var file = session.RuleFiles().ShouldHaveSingleItem();
        (file.Path, file.Mod, file.Unimportable, file.Writer).ShouldBe((File, "Icons", null, "dsd"));

        session.Import([file]);
        session.Replay.All.Select(e => e.Edit).ShouldBe([new Edit(lever.FormKey, shown), new Edit(sword.FormKey, new SetName("Blade"))], ignoreOrder: true);
        var path = game.Tree.Path("project");
        ProjectFolder.Save(path, session.Project);
        var reopened = SkyrimMo2.Open(game.Write(), ProjectFolder.Load(path).Unwrap().Project);
        reopened.Replay.All.Select(e => e.Edit).ShouldBe([new Edit(lever.FormKey, shown), new Edit(sword.FormKey, new SetName("Blade"))], ignoreOrder: true);
        var result = reopened.ExportAs(ExportFormat.Plugin, game.Tree.Path("out"), "Out", zip: false);

        result.Problems.ShouldAllBe(p => p is RuleRecordByRecord && ((RuleRecordByRecord)p).Reason == RuleSplitReason.WriterCannotWrite);
        result.Files.ShouldBe(["SKSE/Plugins/DynamicStringDistributor/overwrite/Out.json", "meta.ini"]);
        System.IO.File.ReadAllText(game.Tree.Path("out/SKSE/Plugins/DynamicStringDistributor/overwrite/Out.json")).ReplaceLineEndings("\n").ShouldBe($$"""
            [
              {
                "form_id": "0x{{lever.FormKey.ID:X6}}|Levers.esp",
                "type": "ACTI RNAM",
                "string": "<font face='$Iconographia'>G</font>"
              },
              {
                "form_id": "0x{{sword.FormKey.ID:X6}}|Levers.esp",
                "type": "WEAP FULL",
                "string": "Blade"
              }
            ]
            """);
    }
}
