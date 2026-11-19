// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Import;
using PatchStudio.Core.Patching;
using Shouldly;

namespace PatchStudio.Core.Tests.Import;

public sealed class TraitPromotionTests
{
    private static readonly FormKey Heavy = FakeRecords.Keyword("ArmorHeavy");
    private static readonly FormKey Light = FakeRecords.Keyword("ArmorLight");
    private static readonly FormKey Vendor = FakeRecords.Keyword("VendorItemArmor");
    private static readonly FormKey Sturdy = FakeRecords.Keyword("Sturdy");

    private static readonly PatcherSessions Sessions = PatcherSessions.Open(
        [
            new FakePatcher("v", [
                new FakeTrait("heavy", r => [new Edit(r.FormKey, new AddKeyword(new KeywordForm(Heavy)))], exclusiveGroup: "weight"),
                new FakeTrait("light", r => [new Edit(r.FormKey, new AddKeyword(new KeywordForm(Light)))], exclusiveGroup: "weight"),
                new FakeTrait("vendor", r => [new Edit(r.FormKey, new AddKeyword(new KeywordForm(Vendor))), new Edit(r.FormKey, new SetName("Sold"))]),
                new FakeTrait("sturdy", r => r.Name == "Iron Cuirass" ? [new Edit(r.FormKey, new AddKeyword(new KeywordForm(Sturdy)))] : []),
            ]),
        ],
        null!);

    private readonly Core.Records.RecordContext _cuirass = FakeRecords.Armor("Cuirass", "Iron Cuirass");
    private readonly Core.Records.RecordContext _robe = FakeRecords.Armor("Robe", "Mage Robe");

    private static Rule Adding(params FormKey[] keywords) => new(new RecordTypeIs("Armor"), [.. keywords.Select(k => (Change)new AddKeyword(new KeywordForm(k)))]);

    [Fact]
    public void AKeywordATraitAddsAloneOnEveryRecordBecomesThatTrait() =>
        new TraitPromotion(Sessions).Promote(Adding(Heavy, Vendor), [_cuirass, _robe]).Changes
            .ShouldBe([new HasTrait("v:heavy"), new AddKeyword(new KeywordForm(Vendor))]);

    [Fact]
    public void TwoTraitsOfOneExclusiveGroupStayKeywords() =>
        new TraitPromotion(Sessions).Promote(Adding(Heavy, Light), [_cuirass]).Changes
            .ShouldBe([new AddKeyword(new KeywordForm(Heavy)), new AddKeyword(new KeywordForm(Light))]);

    [Fact]
    public void ATraitAddingTheKeywordOnlyOnSomeRecordsIsNotUsed()
    {
        var promotion = new TraitPromotion(Sessions);

        promotion.Promote(Adding(Sturdy), [_cuirass]).Changes.ShouldBe([new HasTrait("v:sturdy")]);
        promotion.Promote(Adding(Sturdy), [_cuirass, _robe]).Changes.ShouldBe([new AddKeyword(new KeywordForm(Sturdy))]);
    }
}
