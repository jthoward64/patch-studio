// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class SessionRecordsTests
{
    [Fact]
    public async Task RecordsReadOnSeveralThreadsAtOnceAreEachOneContext()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        for (var i = 0; i < 4000; i++)
        {
            master.Armors.AddNew($"Armor{i}");
        }
        var session = Open(tree, master);
        var armor = session.Records.Kind("Armor");
        var all = session.Records.Catalog(armor).Records;

        foreach (var chunk in all.Chunk(200))
        {
            using var start = new Barrier(3);
            var read = await Task.WhenAll(Enumerable.Range(0, 3).Select(_ => Task.Run(() =>
            {
                start.SignalAndWait(TestContext.Current.CancellationToken);
                return session.Contexts(armor, chunk);
            }, TestContext.Current.CancellationToken))).WaitAsync(TimeSpan.FromMinutes(1), TestContext.Current.CancellationToken).ConfigureAwait(true);

            var again = session.Contexts(armor, chunk);
            read.ShouldAllBe(r => r.Count == chunk.Length && r.Zip(again).All(p => ReferenceEquals(p.First, p.Second)));
        }
    }

    [Fact]
    public async Task ARecordTheProjectCreatesIsNeverAmongThoseFoundOnTheModlistWhileItIsMadeAndTakenBack()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var iron = master.Armors.AddNew("Iron");
        var session = Open(tree, master);
        var records = new SessionRecords(session.Records, session.Modlist, new Dictionary<FormKey, string>(), () => session.Replay);
        records.Resolve([iron.FormKey]);
        var made = new FormKey(ProjectRecords.Plugin, 0x800);
        IReadOnlyList<ProjectAction> creating = [new CreateRecord("Armor", made, "Made")];
        var done = false;

        var toggling = Task.Run(() =>
        {
            for (var i = 0; i < 3000; i++)
            {
                records.Create(creating);
                records.Create([]);
            }
            done = true;
        }, TestContext.Current.CancellationToken);
        var found = 0;
        while (!Volatile.Read(ref done))
        {
            var types = records.FoundTypes();
            types.ShouldContainKey(iron.FormKey);
            found += types.ContainsKey(made) ? 1 : 0;
        }
        await toggling.WaitAsync(TimeSpan.FromMinutes(1), TestContext.Current.CancellationToken).ConfigureAwait(true);

        found.ShouldBe(0);
    }

    [Fact]
    public async Task TheRecordsKnownHoldTheRecordsTheProjectCreatesAsWhenAskedWhileTheyAreMadeAgain()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var iron = master.Armors.AddNew("Iron");
        var session = Open(tree, master);
        var records = new SessionRecords(session.Records, session.Modlist, new Dictionary<FormKey, string>(), () => session.Replay);
        records.Resolve([iron.FormKey]);
        var made = new FormKey(ProjectRecords.Plugin, 0x800);
        IReadOnlyList<ProjectAction> creating = [new CreateRecord("Armor", made, "Made")];
        records.Create(creating);
        var known = records.KnownRecords();
        var context = known[made];
        var done = false;

        var toggling = Task.Run(() =>
        {
            for (var i = 0; i < 2000; i++)
            {
                records.Create([]);
                records.Create(creating);
            }
            done = true;
        }, TestContext.Current.CancellationToken);
        var differed = 0;
        while (!Volatile.Read(ref done))
        {
            differed += known.TryGetValue(made, out var now) && ReferenceEquals(now, context) && known.Values.Count(r => r.Plugin == ProjectRecords.Plugin) == 1
                && known.ContainsKey(iron.FormKey) ? 0 : 1;
        }
        await toggling.WaitAsync(TimeSpan.FromMinutes(1), TestContext.Current.CancellationToken).ConfigureAwait(true);

        differed.ShouldBe(0);
    }

    [Fact]
    public void TheModlistGivesARecordOfATypeAsOneObjectAndNoneAsAnotherType()
    {
        using var tree = new TempTree();
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var iron = master.Armors.AddNew("Iron");
        var session = Open(tree, master);

        var found = session.Modlist.Record(iron.FormKey, "Armor").ShouldNotBeNull();

        session.Modlist.Record(iron.FormKey, "Armor").ShouldBeSameAs(found);
        session.Modlist.Record(iron.FormKey, "Weapon").ShouldBeNull();
        session.Contexts(session.Records.Kind("Armor"), session.Records.Catalog(session.Records.Kind("Armor")).Records).ShouldHaveSingleItem().ShouldBeSameAs(found);
    }

    [Fact]
    public void ANamingRulesSetsAreReadOnce()
    {
        var master = new Mutagen.Bethesda.Fallout4.Fallout4Mod(ModKey.FromFileName("Base.esm"), Mutagen.Bethesda.Fallout4.Fallout4Release.Fallout4);
        var scope = master.Keywords.AddNew("Scope");
        var naming = master.InstanceNamingRules.AddNew("dn_CommonGun");
        naming.RuleSets.Add(new Mutagen.Bethesda.Fallout4.InstanceNamingRuleSet
        {
            Names = [new Mutagen.Bethesda.Fallout4.InstanceNamingRule { Name = "Scoped", Keywords = [scope.ToLink()] }],
        });
        var context = new Core.Records.RecordContext(naming, "InstanceNamingRules", master.ModKey, _ => null);

        var sets = context.NamingRuleSets.ShouldNotBeNull();

        sets.ShouldHaveSingleItem().ShouldHaveSingleItem().Text.ShouldBe("Scoped");
        context.NamingRuleSets.ShouldBeSameAs(sets);
    }

    private static ProjectSession Open(TempTree tree, SkyrimMod master)
    {
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        return new ProjectSession(GameData.Load(TestAmethyst.Profile(tree, "+Base\n")), Project.Of([]), tree.Path("project"), []);
    }
}
