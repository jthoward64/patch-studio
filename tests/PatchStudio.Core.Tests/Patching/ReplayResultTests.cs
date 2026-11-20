// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class ReplayResultTests
{
    private readonly Core.Records.RecordContext _cuirass = FakeRecords.Armor("Cuirass", "Iron Cuirass");
    private readonly Core.Records.RecordContext _boots = FakeRecords.Armor("Boots", "Iron Boots");
    private readonly Core.Records.RecordContext _list = FakeRecords.Armor("List", "Stand-in list");

    [Fact]
    public void EachResultHasOneLookupByRecordAndTheNextResultANewOne()
    {
        var none = PatcherSessions.Open([], null!);
        var engine = new ReplayEngine(Find, null, null);
        var named = new Edit(_cuirass.FormKey, new SetName("Plate"));
        var weighed = new Edit(_cuirass.FormKey, new SetField(RecordField.Weight, 1));

        var first = engine.Apply([new AddRule(named), new AddRule(weighed)], none, []);
        var second = engine.Apply([new AddRule(named)], none, []);

        first.EditsOn.ShouldBeSameAs(first.EditsOn);
        first.EditsOn[_cuirass.FormKey].Select(e => e.Edit).ShouldBe([named, weighed]);
        first.EditsOn.Contains(_boots.FormKey).ShouldBeFalse();
        first.EditsOn[_boots.FormKey].ShouldBeEmpty();
        second.EditsOn.ShouldNotBeSameAs(first.EditsOn);
        second.EditsOn[_cuirass.FormKey].Select(e => e.Edit).ShouldBe([named]);
        first.EditsOn[_cuirass.FormKey].Count().ShouldBe(2);
    }

    [Fact]
    public void ATraitsEditsOnAnotherRecordShowUnderItInTheRecordsOrderAndGoWithTheRuleApplyingIt()
    {
        var sessions = Listing();
        var engine = new ReplayEngine(Find, null, null);
        var listed = new Rule(new FormIs(_boots.FormKey), [new HasTrait("p:list")]);
        var own = new Edit(_list.FormKey, new SetName("Own"));
        var cuirass = Applying(_cuirass);

        var both = engine.Apply([new AddRule(own), new AddRule(cuirass), new AddRule(listed)], sessions, []);

        both.EditsOn[_list.FormKey].Select(e => e.Edit.Change).ShouldBe([new SetName("Own"), Listed(_cuirass), Listed(_boots)]);
        both.Edits.Select(e => e.Edit.Change).ShouldBe(
            [new SetName("Own"), Listed(_cuirass), new AddKeyword(new KeywordForm(_cuirass.FormKey)), Listed(_boots), new AddKeyword(new KeywordForm(_boots.FormKey))]);
        both.Changed.ShouldBeNull();

        var one = engine.Apply([new AddRule(own), new AddRule(cuirass), new AddRule(listed), new RemoveRule(cuirass)], sessions, []);

        one.EditsOn[_list.FormKey].Select(e => e.Edit.Change).ShouldBe([new SetName("Own"), Listed(_boots)]);
        one.EditsOn.Contains(_cuirass.FormKey).ShouldBeFalse();
        one.Changed.ShouldBe([_cuirass.FormKey, _list.FormKey], ignoreOrder: true);
        one.Traits.Keys.ShouldBe([_boots.FormKey]);
    }

    [Fact]
    public void RecordsAreInTheOrderOfTheFirstStepApplyingToEachThenAsThatStepFindsThem()
    {
        var tagged = new Rule(new RecordTypeIs("Armor"), [new AddNameTag(NameTagPosition.Suffix, "[A]")]);
        var boots = new Edit(_boots.FormKey, new SetName("Shoes"));

        var result = ProjectReplay.Replay([new AddRule(boots), new AddRule(tagged)], PatcherSessions.Open([], null!), Find, null, _ => [_list, _cuirass, _boots]);

        result.Edits.Select(e => e.Edit.Target).ShouldBe([_boots.FormKey, _boots.FormKey, _list.FormKey, _cuirass.FormKey]);
        result.Matched[tagged].ShouldBe([_boots.FormKey, _list.FormKey, _cuirass.FormKey]);
    }

    // a Trait putting each record it applies to on the list record, and giving the record a keyword naming itself
    private PatcherSessions Listing() => PatcherSessions.Open(
        [new FakePatcher("p", [new FakeTrait("list", r => [new Edit(_list.FormKey, Listed(r)), new Edit(r.FormKey, new AddKeyword(new KeywordForm(r.FormKey)))])])],
        null!);

    private static AddToFormList Listed(IRecordContext record) => new(record.FormKey);

    private static Rule Applying(Core.Records.RecordContext record) => new(new FormIs(record.FormKey), [new HasTrait("p:list")]);

    private IRecordContext? Find(FormKey key) => new IRecordContext[] { _cuirass, _boots, _list }.FirstOrDefault(r => r.FormKey == key);
}
