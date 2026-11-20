// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Subjects;
using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Records;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Projects.Filters;
using Shouldly;

namespace PatchStudio.Tests.Projects;

public sealed class RecordFilterTests
{
    private static readonly ModKey Armory = ModKey.FromFileName("Armory.esp");
    private static readonly RecordKind Armor = new(typeof(Mutagen.Bethesda.Skyrim.IArmorGetter), "Armor", "ARMO");
    private static readonly FormKey Nord = new(ModKey.FromFileName("Skyrim.esm"), 0x13746);
    private static readonly FormKey Khajiit = new(ModKey.FromFileName("Skyrim.esm"), 0x13745);

    [Fact]
    public void AStackShowsAsItsLeadWhenAnyOfItsRecordsMatchesAndItsMembersNeverAlone()
    {
        var lead = Row("PlateCuirass", "Plate Cuirass", 1);
        var member = Row("ToughCuirass", "Tough Cuirass", 2);
        (lead.Stacked, member.StackedUnder) = ([member], lead);
        var filter = new RecordFilter("tough", _ => true);

        filter.Shows(lead).ShouldBeTrue();
        filter.Shows(member).ShouldBeFalse();
        (filter with { Search = "boots" }).Shows(lead).ShouldBeFalse();
        new RecordFilter("", r => r == member).Shows(lead).ShouldBeTrue();
    }

    [Fact]
    public Task AChipPassesRowsWithAnyOfItsValuesOrTurnedAroundThoseWithNoneAndEveryChipMustPass() => Headless.Run(async () =>
    {
        using var bench = new Bench();
        await bench.Passes("every row with no chips", bench.NordBody, bench.CatBody, bench.Ring, bench.Hood).ConfigureAwait(true);
        var race = bench.Filters.Add(await bench.Offer(FilterKinds.Race, "NordRace").ConfigureAwait(true));
        await bench.Passes("the Nord's", bench.NordBody).ConfigureAwait(true);
        race.Include(await bench.Offer(FilterKinds.Race, "KhajiitRace").ConfigureAwait(true));
        await bench.Passes("the Nord's or the Khajiit's", bench.NordBody, bench.CatBody, bench.Ring).ConfigureAwait(true);
        var neck = bench.Filters.Add(await bench.Offer(FilterKinds.Uses, "50 Neck").ConfigureAwait(true), negated: true);
        neck.Text.ShouldBe("Doesn't Use Slot: 50 Neck");
        await bench.Passes("a race's and not on the neck", bench.NordBody).ConfigureAwait(true);
        await race.Flip.Execute().ToTask().ConfigureAwait(true);
        await bench.Passes("neither race's and not on the neck", bench.Hood).ConfigureAwait(true);
        bench.Filters.Remove(neck);
        await bench.Passes("neither race's", bench.Hood).ConfigureAwait(true);
        bench.Filters.Add(await bench.Offer(FilterKinds.UsesOnly, "50 Neck").ConfigureAwait(true), negated: true).Text.ShouldBe("Also Uses Other Slots: 50 Neck");
        await bench.Passes("neither race's and more than the neck", bench.Hood).ConfigureAwait(true);
    });

    [Fact]
    public Task AUsesOnlyChipTakesItsSlotsTogetherSoARecordPassesWhenEverySlotItUsesIsAmongThem() => Headless.Run(async () =>
    {
        using var bench = new Bench();
        var only = bench.Filters.Add(await bench.Offer(FilterKinds.UsesOnly, "32 Body").ConfigureAwait(true));
        await bench.Passes("only the body", bench.NordBody).ConfigureAwait(true);
        only.Include(await bench.Offer(FilterKinds.UsesOnly, "50 Neck").ConfigureAwait(true));
        only.Text.ShouldBe("Uses Only Slots: 32 Body, 50 Neck");
        await bench.Passes("body and neck together", bench.NordBody, bench.CatBody, bench.Ring).ConfigureAwait(true);
        await only.Flip.Execute().ToTask().ConfigureAwait(true);
        only.Text.ShouldBe("Also Uses Other Slots: 32 Body, 50 Neck");
        await bench.Passes("a slot outside them, or none", bench.Hood).ConfigureAwait(true);
    });

    [Fact]
    public Task EachValueIsCountedWithEveryOtherKindsChipsAppliedButNotItsOwn() => Headless.Run(async () =>
    {
        using var bench = new Bench();
        var nord = await bench.Offer(FilterKinds.Race, "NordRace").ConfigureAwait(true);
        var khajiit = await bench.Offer(FilterKinds.Race, "KhajiitRace").ConfigureAwait(true);
        var neck = await bench.Offer(FilterKinds.Uses, "50 Neck").ConfigureAwait(true);
        var body = await bench.Offer(FilterKinds.Uses, "32 Body").ConfigureAwait(true);
        await Ui.Until(() => (bench.Filters.CountOf(nord), bench.Filters.CountOf(khajiit), bench.Filters.CountOf(neck), bench.Filters.CountOf(body)) == (1, 2, 2, 3), "every record counted")
            .ConfigureAwait(true);

        bench.Filters.Set(neck, FacetState.Include);
        bench.Filters.StateOf(neck).ShouldBe(FacetState.Include);
        // the slot chip narrows the races' counts but not the slots' own
        await Ui.Until(() => (bench.Filters.CountOf(nord), bench.Filters.CountOf(khajiit), bench.Filters.CountOf(body)) == (0, 2, 3), "races counted among the neck's records")
            .ConfigureAwait(true);
        bench.Filters.Set(khajiit, FacetState.Exclude);
        bench.Filters.Chips.Select(c => c.Text).ShouldBe(["Uses Slot: 50 Neck", "Doesn't Fit Race: Khajiit (KhajiitRace)"]);
        await Ui.Until(() => (bench.Filters.CountOf(neck), bench.Filters.CountOf(body)) == (0, 2), "slots counted among the records not for Khajiit").ConfigureAwait(true);
        bench.Filters.Cycle(khajiit);
        bench.Filters.StateOf(khajiit).ShouldBe(FacetState.Off);
        bench.Filters.Chips.ShouldHaveSingleItem();
        await bench.Filters.ClearAll.Execute().ToTask().ConfigureAwait(true);
        bench.Filters.Chips.ShouldBeEmpty();
    });

    [Fact]
    public Task ACountFailingForTheTypeListedBeforeLeavesTheTypeListedNowAndTheFiltersTypedForIt() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        armory.Armors.AddNew("Cuirass");
        armory.Weapons.AddNew("Sword");
        var data = GameData.Load(game.Write().Open().Source);
        var weapon = RecordKinds.For(GameRelease.SkyrimSE).Single(k => k.Name == "Weapon");
        var (armors, weapons) = (RecordCatalog.Read(data, Armor), RecordCatalog.Read(data, weapon));
        var cuirass = Row("Cuirass", "Cuirass", 1);
        var sword = new RecordRowViewModel(weapon, weapons.Records.Single(), new Dictionary<int, string>());
        using var counting = new SemaphoreSlim(0);
        using var armorCounted = new ManualResetEventSlim();
        using var weaponCounted = new ManualResetEventSlim();
        using var filters = new RecordFilters(StubLookups.With(), new Dictionary<int, string>(), [], _ => { });
        filters.Show(armors);
        using var scopes = new BehaviorSubject<FilterScope?>(new FilterScope(armors, 0, 0, true, [cuirass]));
        using var tests = filters.Tests(scopes).Subscribe(_ => { });
        filters.Add(new FilterOffer(FilterKinds.Plugin, "Gated", "Gated", new GatedTest(row =>
        {
            counting.Release();
            if (row == cuirass)
            {
                armorCounted.Wait(TestContext.Current.CancellationToken);
                throw new InvalidOperationException("the armors could not be counted");
            }
            weaponCounted.Wait(TestContext.Current.CancellationToken);
            return true;
        })));
        await counting.WaitAsync(TestContext.Current.CancellationToken).ConfigureAwait(true);

        // the armors' failure waits to be shown until the weapons are listed
        armorCounted.Set();
#pragma warning disable CA1849 // the UI thread must not run the failure's answer before the weapons are shown
        Thread.Sleep(500);
#pragma warning restore CA1849
        filters.Show(weapons);
        scopes.OnNext(new FilterScope(weapons, 0, 0, true, [sword]));
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        filters.Reads.ShouldBe(new FilterReads(weapons, filters.Reads.Kinds));
        filters.Reads.Kinds.ShouldBeEmpty();
        var typed = filters.AddTypedAsync("plugin:Armory.esp", TestContext.Current.CancellationToken);
        typed.IsCompleted.ShouldBeFalse();

        weaponCounted.Set();
        (await typed.ConfigureAwait(true)).ShouldNotBeNull().Problem.ShouldBeNull();
        filters.Chips.Count(c => c.Kind == FilterKinds.Plugin).ShouldBe(2);
    });

    // a value whose test is the one given
    private sealed class GatedTest(Func<RecordRowViewModel, bool> test) : IRowTest
    {
        public bool Ready(FilterScope scope) => true;

        public Task<Func<RecordRowViewModel, bool>> Prepare(FilterScope scope, CancellationToken cancel) => Task.FromResult(test);
    }

    private static RecordRowViewModel Row(string editorId, string name, uint id, int[]? slots = null) =>
        new(Armor, new RecordSummary(new FormKey(Armory, id), editorId, name, [Armory]), new Dictionary<int, string>()) { BipedSlots = slots?.ToHashSet() };

    // filters over four armors: a Nord's body, a Khajiit's body and neck, a ring on the neck for Khajiit, and a hood and body for no race
    private sealed class Bench : IDisposable
    {
        private readonly SkyrimMo2 _game = new();
        private readonly BehaviorSubject<FilterScope?> _scopes;
        private readonly IDisposable _tests;
        private Func<RecordRowViewModel, bool>? _test;

        public Bench()
        {
            _game.Mod("Armory").Armors.AddNew("Cuirass");
            var catalog = RecordCatalog.Read(GameData.Load(_game.Write().Open().Source), Armor);
            Rows = [NordBody, CatBody, Ring, Hood];
            var races = new Dictionary<FormKey, IReadOnlySet<FormKey>>
            {
                [NordBody.Record.FormKey] = new HashSet<FormKey> { Nord },
                [CatBody.Record.FormKey] = new HashSet<FormKey> { Khajiit },
                [Ring.Record.FormKey] = new HashSet<FormKey> { Khajiit },
            };
            var named = new Dictionary<FormKey, RecordSummary>
            {
                [Nord] = new(Nord, "NordRace", "Nord", [Nord.ModKey]),
                [Khajiit] = new(Khajiit, "KhajiitRace", "Khajiit", [Khajiit.ModKey]),
            };
            Filters = new RecordFilters(StubLookups.With(races: (_, _) => Task.FromResult(new RaceSupport(races, named))),
                new Dictionary<int, string> { [30] = "Head", [32] = "Body", [50] = "Neck" }, [], _ => { });
            Filters.Show(catalog);
            _scopes = new(new FilterScope(catalog, 0, 0, true, Rows));
            _tests = Filters.Tests(_scopes).Subscribe(t => _test = t);
        }

        public RecordRowViewModel NordBody { get; } = Row("NordBody", "Nord Body", 1, [32]);

        public RecordRowViewModel CatBody { get; } = Row("CatBody", "Cat Body", 2, [32, 50]);

        public RecordRowViewModel Ring { get; } = Row("Ring", "Ring", 3, [50]);

        public RecordRowViewModel Hood { get; } = Row("Hood", "Hood", 4, [30, 32]);

        public IReadOnlyList<RecordRowViewModel> Rows { get; }

        public RecordFilters Filters { get; }

        public async Task<FilterOffer> Offer(FilterKind kind, string term)
        {
            await Ui.Until(() => Filters.OffersOf(kind).Any(o => o.Terms.Contains(term)), $"{term} offered").ConfigureAwait(true);
            return Filters.OffersOf(kind).Single(o => o.Terms.Contains(term));
        }

        public async Task Passes(string what, params RecordRowViewModel[] wanted)
        {
            _test = null;
            _scopes.OnNext(_scopes.Value! with { Rows = [.. Rows] });
            await Ui.Until(() => _test is not null && Rows.Where(_test).SequenceEqual(wanted), what, () => string.Join(", ", Rows.Where(_test ?? (_ => false)).Select(r => r.Name)))
                .ConfigureAwait(true);
        }

        public void Dispose()
        {
            _tests.Dispose();
            Filters.Dispose();
            _scopes.Dispose();
            _game.Dispose();
        }
    }
}
