// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using Shouldly;

namespace PatchStudio.Core.Tests.Rules;

public sealed class RuleScopeTests
{
    private static readonly FormKey A = FormKey.Factory("000801:Base.esm");
    private static readonly FormKey B = FormKey.Factory("000802:Base.esm");
    private static readonly RuleFilter Heavy = new HasKeyword(new RuntimeKeyword("ArmorHeavy"));

    [Fact]
    public void FormsAreWhatEveryLimitedPartSharesOrEachAlternativeNames()
    {
        RuleScope.Forms(new FormIs(A)).ShouldBe([A]);
        RuleScope.Forms(new AllOf([new FormIs(A), Heavy])).ShouldBe([A]);
        RuleScope.Forms(new AllOf([new AnyOf([new FormIs(A), new FormIs(B)]), new FormIs(B)])).ShouldBe([B]);
        RuleScope.Forms(new AnyOf([new FormIs(A), new FormIs(B)])).ShouldBe([A, B], ignoreOrder: true);
        RuleScope.Forms(new AnyOf([])).ShouldBeEmpty();
        RuleScope.Forms(new AnyOf([new FormIs(A), Heavy])).ShouldBeNull();
        RuleScope.Forms(new Negated(new FormIs(A))).ShouldBeNull();
        RuleScope.Forms(new AllOf([])).ShouldBeNull();
    }

    [Fact]
    public void RecordTypesLimitTheSameWay()
    {
        RuleScope.RecordTypes(new AllOf([new RecordTypeIs("Armor"), Heavy])).ShouldBe(["Armor"]);
        RuleScope.RecordTypes(new AnyOf([new RecordTypeIs("Armor"), new RecordTypeIs("Weapon")])).ShouldBe(["Armor", "Weapon"], ignoreOrder: true);
        RuleScope.RecordTypes(Heavy).ShouldBeNull();
    }
}
