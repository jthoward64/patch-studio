// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Projects;

public sealed class RuleFormTests
{
    private readonly SkyrimMod _mod = new(ModKey.FromFileName("Keywords.esp"), SkyrimRelease.SkyrimSE);

    [Fact]
    public void AFormBuildsARuleThatReadsBackAsTheSameForm()
    {
        foreach (var id in new[] { "ArmorLight", "ArmorCuirass", "ArmorHeavy", "VendorItemArmor", "Old" })
        {
            _mod.Keywords.AddNew(id);
        }
        var modlist = new TestModlist(GameRelease.SkyrimSE, _mod);
        var form = new RuleForm(
            "Armor", ["ArmorCuirass"], ["ArmorLight", "ArmorHeavy"], ["Old"], "iron", [32, 33], ["Armory.esp", "Plates.esp"],
            [new InRange(RecordField.ArmorRating, 10, null), new InRange(RecordField.Weight, null, 5)], ["VendorItemArmor", "PS_New"], ["Old"], ["vanilla:ArmorHeavy"]);

        var rule = form.Build(modlist).Unwrap();

        rule.Changes.ShouldContain(new AddKeyword(new RuntimeKeyword("PS_New")));
        RuleForm.Of(rule, modlist).ShouldBe(form, new FormComparer());
    }

    [Fact]
    public void AKeywordNoPluginDefinesInATestOrNothingToChangeIsRefused()
    {
        var modlist = new TestModlist(GameRelease.SkyrimSE, _mod);

        new RuleForm("Armor", ["Nowhere"], [], [], "", [], [], [], ["PS_New"], [], []).Build(modlist).Problem.ShouldBe(new UnknownKeywords(["Nowhere"]));
        new RuleForm("Armor", [], [], [], "", [], [], [], [], [], []).Build(modlist).Problem.ShouldBe(new RuleChangesNothing());
    }

    [Fact]
    public void ARuleWithMoreThanTheEditorShowsHasNoForm()
    {
        var modlist = new TestModlist(GameRelease.SkyrimSE, _mod);

        RuleForm.Of(new Rule(new AllOf([new RecordTypeIs("Armor"), new Chance(50)]), [new AddKeyword(new RuntimeKeyword("X"))]), modlist).ShouldBeNull();
        RuleForm.Of(new Rule(new RecordTypeIs("Armor"), [new SetName("X")]), modlist).ShouldBeNull();
    }

    // forms hold lists, so compare what they say
    private sealed class FormComparer : IEqualityComparer<RuleForm>
    {
        public bool Equals(RuleForm? x, RuleForm? y) => x is not null && y is not null && Text(x) == Text(y);

        public int GetHashCode(RuleForm obj) => Text(obj).GetHashCode(StringComparison.Ordinal);

        private static string Text(RuleForm f) =>
            string.Join(
                '/', f.RecordType, string.Join(',', f.All), string.Join(',', f.Any), string.Join(',', f.None), f.NameContains, string.Join(',', f.Slots), string.Join(',', f.Plugins),
                string.Join(',', f.Ranges), string.Join(',', f.Add), string.Join(',', f.Remove), string.Join(',', f.Traits));
    }
}
