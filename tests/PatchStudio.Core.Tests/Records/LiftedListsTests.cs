// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Core.Tests.Records;

/// <summary>Lists a record holds as the project's Edits leave them.</summary>
public sealed class LiftedListsTests
{
    private readonly SkyrimMod _mod = new(ModKey.FromFileName("Lists.esp"), SkyrimRelease.SkyrimSE);

    [Fact]
    public void ALeveledListsEntriesTakeEditsInOrderAsTheExportWritesThem()
    {
        var (a, b) = (_mod.Armors.AddNew("ListA").FormKey, _mod.Armors.AddNew("ListB").FormKey);
        var list = _mod.LeveledItems.AddNew("ListLevelled");
        list.Entries = [Entry(a, 1, 1), Entry(b, 5, 2), Entry(a, 10, 1)];
        var modlist = new TestModlist(GameRelease.SkyrimSE, _mod);
        IReadOnlyList<RecordItem>? Items(params Change[] changes) => EffectiveContext.Of(modlist.Context(list), [.. changes.Select(c => new Edit(list.FormKey, c))], modlist).Items;

        modlist.Context(list).Items.ShouldBe([new RecordItem(a, 1, 1), new RecordItem(b, 5, 2), new RecordItem(a, 10, 1)]);
        Items(new DistributeItem(b, 3, 4)).ShouldBe([new RecordItem(a, 1, 1), new RecordItem(b, 5, 2), new RecordItem(a, 10, 1), new RecordItem(b, 3, 4)]);
        Items(new DistributeItem(b, 3, 4, Once: true)).ShouldBe([new RecordItem(a, 1, 1), new RecordItem(b, 5, 2), new RecordItem(a, 10, 1)]);
        Items(new RemoveItem(a, First: true)).ShouldBe([new RecordItem(b, 5, 2), new RecordItem(a, 10, 1)]);
        Items(new RemoveItem(a, MinLevel: 5)).ShouldBe([new RecordItem(a, 1, 1), new RecordItem(b, 5, 2)]);
        Items(new ClearItems(), new DistributeItem(a)).ShouldBe([new RecordItem(a, 1, 1)]);
    }

    [Fact]
    public void AFormListsFormsAndAContainersEntriesTakeEdits()
    {
        var (a, b) = (_mod.Armors.AddNew("FormA").FormKey, _mod.Armors.AddNew("FormB").FormKey);
        var forms = _mod.FormLists.AddNew("Forms");
        forms.Items.Add(new FormLink<ISkyrimMajorRecordGetter>(a));
        forms.Items.Add(new FormLink<ISkyrimMajorRecordGetter>(a));
        var chest = _mod.Containers.AddNew("Chest");
        chest.Items = [new ContainerEntry { Item = new ContainerItem { Item = new FormLink<IItemGetter>(a), Count = 2 } }];
        var modlist = new TestModlist(GameRelease.SkyrimSE, _mod);

        EffectiveContext.Of(modlist.Context(forms), [new Edit(forms.FormKey, new AddToFormList(b)), new Edit(forms.FormKey, new RemoveFromFormList(a))], modlist)
            .FormListItems.ShouldBe([b]);
        EffectiveContext.Of(modlist.Context(chest), [new Edit(chest.FormKey, new DistributeItem(a, Count: 3, Once: true)), new Edit(chest.FormKey, new DistributeItem(b, Count: 3))], modlist)
            .Items.ShouldBe([new RecordItem(a, null, 2), new RecordItem(b, null, 3)]);
        modlist.Context(chest).FormListItems.ShouldBeNull();
        modlist.Context(forms).Items.ShouldBeNull();
    }

    [Fact]
    public void AnyRecordGivesItsKeywordsWithThoseNamedOnlyByEditorIdAndTheRecordAsTheLoadOrderLeavesIt()
    {
        var known = _mod.Keywords.AddNew("KnownWord").FormKey;
        var armor = _mod.Armors.AddNew("Worded");
        armor.Keywords = [new FormLink<IKeywordGetter>(known)];
        var modlist = new TestModlist(GameRelease.SkyrimSE, _mod);
        var plain = AsAny(modlist.Context(armor));
        var edited = EffectiveContext.Of(plain, [new Edit(armor.FormKey, new AddKeyword(new RuntimeKeyword("NotLoaded")))], modlist);
        var again = EffectiveContext.Of(edited, [new Edit(armor.FormKey, new SetName("Again"))], modlist);

        plain.KeywordRefs.ShouldBe([new KeywordForm(known)]);
        plain.Base.ShouldBeSameAs(plain);
        again.KeywordRefs.ShouldBe([new KeywordForm(known), new RuntimeKeyword("NotLoaded")], ignoreOrder: true);
        again.Base.ShouldBeSameAs(plain);
    }

    // the record as a patcher holding any record sees it
    private static IRecordContext AsAny(IRecordContext record) => record;

    private static LeveledItemEntry Entry(FormKey item, short level, short count) =>
        new() { Data = new LeveledItemEntryData { Reference = new FormLink<IItemGetter>(item), Level = level, Count = count } };
}
