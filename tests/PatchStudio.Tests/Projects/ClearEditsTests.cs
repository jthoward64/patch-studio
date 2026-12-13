// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Tests.Projects;

/// <summary>Clear Edits takes everything the project does to a record off it, leaving rules over many records be.</summary>
public sealed class ClearEditsTests
{
    [Fact]
    public Task TheRecordLeavesEveryRuleNamingItAndRulesOverManyRecordsStay() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var armory = game.Mod("Armory");
        var robe = armory.Armors.AddNew("Robe");
        robe.Name = "Robe";
        var boots = armory.Armors.AddNew("Boots");
        boots.Name = "Boots";
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 2, "the armors listed").ConfigureAwait(true);
        var broad = new Rule(new RecordTypeIs("Armor"), [new AddNameTag(NameTagPosition.Suffix, "[A]")]);
        await project.Act.Execute([new ApplyTrait("vanilla:ArmorHeavy", [robe.FormKey, boots.FormKey])]).ToTask().ConfigureAwait(true);
        await project.Act.Execute([new AddRule(new Edit(robe.FormKey, new SetName("Fine Robe"))), new AddRule(broad)]).ToTask().ConfigureAwait(true);
        IReadOnlyList<Rule> Rules() => project.Session!.Replay.Rules;
        IReadOnlyCollection<FormKey>? Named(Rule rule) => RuleScope.Forms(rule.Filter);
        Rules().Count(r => Named(r)?.Contains(robe.FormKey) ?? false).ShouldBe(2);

        await project.Records!.ClearEdits.Execute(project.Records.Rows.Single(r => r.Name == "Robe")).ToTask().ConfigureAwait(true);
        await Ui.Until(() => !Rules().Any(r => Named(r)?.Contains(robe.FormKey) ?? false), "the robe out of every rule naming it").ConfigureAwait(true);

        Rules().ShouldContain(broad);
        Named(Rules().Single(r => r.Changes.Any(c => c is HasTrait))).ShouldBe([boots.FormKey]);
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => Rules().Count(r => Named(r)?.Contains(robe.FormKey) ?? false) == 2, "undone").ConfigureAwait(true);
    });

    [Fact]
    public Task AnImportedRuleTestingMoreThanTheRecordIsNarrowedKeepingItsOtherTests() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("VendorItemArmor");
        var vendor = game.Keyword("VendorItemArmor");
        var armory = game.Mod("Armory");
        var robe = armory.Armors.AddNew("Robe");
        robe.Name = "Robe";
        var boots = armory.Armors.AddNew("Boots");
        boots.Name = "Boots";
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher.ini", "[Patcher]\niEnableArmorPatching=1\n");
        game.Files("Tweaks", "SKSE/Plugins/SkyPatcher/armor/Tweaks/vendor.ini",
            $"filterByArmors=Armory.esp|{robe.FormKey.ID:X},Armory.esp|{boots.FormKey.ID:X}:keywordsToAdd=Skyrim.esm|{vendor.ID:X}\n");
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 2, "the armors listed").ConfigureAwait(true);
        await project.Act.Execute(project.Session!.ImportActions(project.Session.RuleFiles("skypatcher"))).ToTask().ConfigureAwait(true);
        Rule Imported() => project.Session!.Replay.Rules.Single();
        bool Has(FormKey record) => project.Session!.Replay.Edits.Any(e => e.Edit.Target == record && e.Edit.Change is AddKeyword { Keyword: KeywordForm k } && k.FormKey == vendor);
        Imported().Filter.ShouldBeOfType<AllOf>();
        (Has(robe.FormKey), Has(boots.FormKey)).ShouldBe((true, true));

        await project.Records!.ClearEdits.Execute(project.Records.Rows.Single(r => r.Name == "Robe")).ToTask().ConfigureAwait(true);
        await Ui.Until(() => !Has(robe.FormKey), "the robe's keyword gone").ConfigureAwait(true);

        Has(boots.FormKey).ShouldBeTrue();
        Imported().Filter.ShouldBeOfType<AllOf>().Filters.ShouldContain(f => f is RecordTypeIs || f is AnyOf);
        RuleScope.Forms(Imported().Filter).ShouldBe([boots.FormKey]);
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => Has(robe.FormKey), "undone").ConfigureAwait(true);
    });
}
