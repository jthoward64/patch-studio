// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class EffectiveContextTests
{
    [Fact]
    public void AKeywordNamedByEditorIdIsFoundOnAddedOrLoadedKeywordsWithoutAllocating()
    {
        var loaded = FakeRecords.Keyword("LoadedTag");
        var record = FakeRecords.Armor("Asked", "Asked", loaded);
        var modlist = new TestModlist(GameRelease.SkyrimSE);
        var effective = EffectiveContext.Of(record, [new Edit(record.FormKey, new AddKeyword(new RuntimeKeyword("AddedTag")))], modlist);
        (effective.HasKeyword("AddedTag"), effective.HasKeyword("Missing")).ShouldBe((true, false));
        // what the test modlist's own lookup allocates is left out
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1000; i++)
        {
            modlist.FindKeyword("AddedTag");
            modlist.FindKeyword("Missing");
        }
        var looking = GC.GetAllocatedBytesForCurrentThread() - before;
        before = GC.GetAllocatedBytesForCurrentThread();

        for (var i = 0; i < 1000; i++)
        {
            effective.HasKeyword("AddedTag");
            effective.HasKeyword("Missing");
        }

        (GC.GetAllocatedBytesForCurrentThread() - before).ShouldBe(looking);
    }

    [Fact]
    public void AKeywordAddedToARecordFromTheLoadOrderCopiesItsKeywordsOnce()
    {
        FormKey[] held = [.. Enumerable.Range(0, 40).Select(i => FakeRecords.Keyword($"Held{i}"))];
        var added = new AddKeyword(new KeywordForm(FakeRecords.Keyword("Added")));
        var modlist = new TestModlist(GameRelease.SkyrimSE);
        var warm = new EffectiveContext(FakeRecords.Armor("Warm", "Warm", held), modlist);
        warm.Apply(added);
        var record = FakeRecords.Armor("Copied", "Copied", held);
        var effective = new EffectiveContext(record, modlist);
        // the record's own keywords, read once and kept with it, are not a copy
        var copies = Copies(record.Keywords);

        var before = GC.GetAllocatedBytesForCurrentThread();
        effective.Apply(added);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        effective.KeywordRefs.Count.ShouldBe(41);
        allocated.ShouldBeLessThan(copies + 256);
    }

    // what one copy each of the keywords as refs and as forms takes, with room to grow
    private static long Copies(IReadOnlySet<FormKey> keywords)
    {
        var before = GC.GetAllocatedBytesForCurrentThread();
        var refs = new HashSet<KeywordRef>(keywords.Count + 16);
        foreach (var keyword in keywords)
        {
            refs.Add(new KeywordForm(keyword));
        }
        var forms = new HashSet<FormKey>(keywords.Count + 16);
        forms.UnionWith(keywords);
        return GC.GetAllocatedBytesForCurrentThread() - before;
    }

    [Fact]
    public void AKeywordOrFieldChangeAppliesWithoutAllocating()
    {
        var record = FakeRecords.Armor("Applied", "Applied");
        var effective = EffectiveContext.Of(record, [], new TestModlist(GameRelease.SkyrimSE));
        Change[] changes = [new AddKeyword(new RuntimeKeyword("AppliedTag")), new SetField(RecordField.Weight, 2)];
        foreach (var change in changes)
        {
            effective.Apply(change);
        }
        var before = GC.GetAllocatedBytesForCurrentThread();

        for (var i = 0; i < 1000; i++)
        {
            effective.Apply(changes[i % 2]);
        }

        // a few bytes once, never per change
        (GC.GetAllocatedBytesForCurrentThread() - before).ShouldBeLessThan(1000);
        (effective.HasKeyword("AppliedTag"), effective.Field(RecordField.Weight)).ShouldBe((true, 2));
    }

    [Fact]
    public void EditsApplyInOrderOnTopOfTheLoadOrder()
    {
        var old = FakeRecords.Keyword("Old");
        var added = FakeRecords.Keyword("Added");
        var record = FakeRecords.Armor("Effective", "Iron Helmet", old);
        var other = FakeRecords.Armor("Elsewhere", "Elsewhere").FormKey;
        Edit[] edits =
        [
            new Edit(record.FormKey, new AddKeyword(new KeywordForm(added))),
            new Edit(record.FormKey, new AddKeyword(new RuntimeKeyword("SLA_Helmet"))),
            new Edit(record.FormKey, new RemoveKeyword(new KeywordForm(old))),
            new Edit(record.FormKey, new SetName("Rusty Helmet")),
            new Edit(record.FormKey, new AddNameTag(NameTagPosition.Prefix, "[H]")),
            new Edit(record.FormKey, new AddNameTag(NameTagPosition.Suffix, "(worn)")),
            new Edit(record.FormKey, new SetField(RecordField.Weight, 3)),
            new Edit(record.FormKey, new SetField(RecordField.Weight, 4)),
            new Edit(other, new DistributeItem(record.FormKey)),
            new Edit(other, new SetName("Not this one")),
        ];

        var effective = EffectiveContext.Of(record, edits, new TestModlist(GameRelease.SkyrimSE));

        effective.KeywordRefs.ShouldBe([new KeywordForm(added), new RuntimeKeyword("SLA_Helmet")], ignoreOrder: true);
        effective.Name.ShouldBe("[H] Rusty Helmet (worn)");
        effective.ChangedFields.ShouldBe(new Dictionary<RecordField, double> { [RecordField.Weight] = 4 });
    }

    [Fact]
    public void ReplacingAFormsLinksSwapsItWhereverTheRecordLinksToItThenAndInLaterChangesAndReplacementsChain()
    {
        var master = new Mutagen.Bethesda.Fallout4.Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Mutagen.Bethesda.Fallout4.Fallout4Release.Fallout4);
        var old = master.Keywords.AddNew("WeaponTypeOld");
        var tagged = master.Keywords.AddNew("WeaponTypeNew");
        var bullets = master.Ammunitions.AddNew("Ammo308");
        var shells = master.Ammunitions.AddNew("AmmoShells");
        var slugs = master.Ammunitions.AddNew("AmmoSlugs");
        var rifle = master.Weapons.AddNew("Rifle");
        rifle.Keywords = [old.ToLink()];
        rifle.Ammo.SetTo(bullets);
        var modlist = new TestModlist(GameRelease.Fallout4, master);
        EffectiveContext Of(params Change[] changes) => EffectiveContext.Of(modlist.Context(rifle), [.. changes.Select(c => new Edit(rifle.FormKey, c))], modlist);

        var replaced = Of(new ReplaceLinks(old.FormKey, tagged.FormKey), new ReplaceLinks(bullets.FormKey, shells.FormKey));
        replaced.Keywords.ShouldBe([tagged.FormKey]);
        replaced.Link(RecordLink.Ammo).ShouldBe(shells.FormKey);

        var later = Of(new ReplaceLinks(bullets.FormKey, shells.FormKey), new SetLink(RecordLink.Ammo, null), new SetLink(RecordLink.Ammo, bullets.FormKey),
            new RemoveKeyword(new KeywordForm(old.FormKey)), new ReplaceLinks(old.FormKey, tagged.FormKey), new AddKeyword(new KeywordForm(old.FormKey)));
        later.Link(RecordLink.Ammo).ShouldBe(shells.FormKey);
        later.Keywords.ShouldBe([tagged.FormKey]);

        var chained = Of(new ReplaceLinks(bullets.FormKey, shells.FormKey), new ReplaceLinks(shells.FormKey, slugs.FormKey));
        chained.Link(RecordLink.Ammo).ShouldBe(slugs.FormKey);
        chained.Replaced.ShouldBe(new Dictionary<FormKey, FormKey> { [bullets.FormKey] = slugs.FormKey, [shells.FormKey] = slugs.FormKey }, ignoreOrder: true);
        Of(new ReplaceLinks(bullets.FormKey, shells.FormKey), new ReplaceLinks(shells.FormKey, bullets.FormKey)).Link(RecordLink.Ammo).ShouldBe(bullets.FormKey);
    }

    [Fact]
    public void AnNpcsLevelItsMultipleOfThePlayersAndTheFlagTellingWhichChangeAsTheOneNumberTheGameKeeps()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var guard = master.Npcs.AddNew("Guard");
        guard.Configuration.Level = new NpcLevel { Level = 10 };
        var follower = master.Npcs.AddNew("Follower");
        follower.Configuration.Level = new PcLevelMult { LevelMult = 1.5f };
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);
        EffectiveContext Of(Npc npc, params Change[] changes) => EffectiveContext.Of(modlist.Context(npc), [.. changes.Select(c => new Edit(npc.FormKey, c))], modlist);

        var followed = Of(guard, new SetRecordFlag(RecordFlagKind.PcLevelMult, true));
        followed.Flag(RecordFlagKind.PcLevelMult).ShouldBe(true);
        followed.Field(RecordField.LevelMult).ShouldBe(0.01f);
        followed.Field(RecordField.Level).ShouldBeNull();
        var fixedAgain = Of(guard, new SetRecordFlag(RecordFlagKind.PcLevelMult, true), new SetField(RecordField.Level, 20));
        fixedAgain.Flag(RecordFlagKind.PcLevelMult).ShouldBe(false);
        fixedAgain.Field(RecordField.LevelMult).ShouldBeNull();
        fixedAgain.ChangedFields.ShouldBe(new Dictionary<RecordField, double> { [RecordField.Level] = 20 });
        fixedAgain.ChangedFlags.ShouldBeEmpty();
        Of(follower, new SetRecordFlag(RecordFlagKind.PcLevelMult, false)).ChangedFields.ShouldBe(new Dictionary<RecordField, double> { [RecordField.Level] = 1500 });
        Of(follower, new SetRecordFlag(RecordFlagKind.PcLevelMult, true)).ChangedFields.ShouldBeEmpty();
    }
}
