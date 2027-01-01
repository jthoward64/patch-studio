// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Subjects;
using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using PatchStudio.Core.Records.Sets;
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
        var filter = new RecordFilter("tough", _ => true, _ => false);

        filter.Shows(lead).ShouldBeTrue();
        filter.Shows(member).ShouldBeFalse();
        (filter with { Search = "boots" }).Shows(lead).ShouldBeFalse();
        new RecordFilter("", r => r == member, _ => false).Shows(lead).ShouldBeTrue();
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
        await Ui.Until(() => (bench.Filters.CountOf(nord).Left, bench.Filters.CountOf(khajiit).Left, bench.Filters.CountOf(neck).Left, bench.Filters.CountOf(body).Left) == (1, 2, 2, 3), "every record counted")
            .ConfigureAwait(true);

        bench.Filters.Set(neck, FacetState.Include);
        bench.Filters.StateOf(neck).ShouldBe(FacetState.Include);
        // the slot chip narrows the races' counts but not the slots' own
        await Ui.Until(() => (bench.Filters.CountOf(nord).Left, bench.Filters.CountOf(khajiit).Left, bench.Filters.CountOf(body).Left) == (0, 2, 3), "races counted among the neck's records")
            .ConfigureAwait(true);
        bench.Filters.Set(khajiit, FacetState.Exclude);
        bench.Filters.Chips.Select(c => c.Text).ShouldBe(["Uses Slot: 50 Neck", "Doesn't Fit Race: Khajiit (KhajiitRace)"]);
        await Ui.Until(() => (bench.Filters.CountOf(neck).Left, bench.Filters.CountOf(body).Left) == (0, 2), "slots counted among the records not for Khajiit").ConfigureAwait(true);
        bench.Filters.Set(khajiit, FacetState.Off);
        bench.Filters.StateOf(khajiit).ShouldBe(FacetState.Off);
        bench.Filters.Chips.ShouldHaveSingleItem();
        await bench.Filters.ClearAll.Execute().ToTask().ConfigureAwait(true);
        bench.Filters.Chips.ShouldBeEmpty();
    });

    [Fact]
    public Task AChipNeedingAllItsValuesPassesTheRowsWithEveryOneAndCountsWhatAnotherWouldLeave() => Headless.Run(async () =>
    {
        using var bench = new Bench();
        var body = await bench.Offer(FilterKinds.Uses, "32 Body").ConfigureAwait(true);
        var neck = await bench.Offer(FilterKinds.Uses, "50 Neck").ConfigureAwait(true);
        var head = await bench.Offer(FilterKinds.Uses, "30 Head").ConfigureAwait(true);
        bench.Filters.Set(body, FacetState.Include);
        bench.Filters.Set(neck, FacetState.Include);
        await bench.Passes("the body or the neck", bench.NordBody, bench.CatBody, bench.Ring, bench.Hood).ConfigureAwait(true);
        var chip = bench.Filters.Chips.ShouldHaveSingleItem();

        chip.NeedsAll = true;
        chip.Text.ShouldBe("Uses Slot: 32 Body and 50 Neck");
        await bench.Passes("the body and the neck", bench.CatBody).ConfigureAwait(true);
        // what is held stays as it was, so the values keep their order
        await Ui.Until(() => (bench.Filters.CountOf(body), bench.Filters.CountOf(neck), bench.Filters.CountOf(head)).Equals((new FacetCount(3, 1), new FacetCount(2, 1), new FacetCount(1, 0))), "what each slot would leave")
            .ConfigureAwait(true);

        await chip.Flip.Execute().ToTask().ConfigureAwait(true);
        chip.Text.ShouldBe("Doesn't Use Slot: 32 Body or 50 Neck");
        await bench.Passes("neither the body nor the neck").ConfigureAwait(true);
        await chip.Flip.Execute().ToTask().ConfigureAwait(true);
        await bench.Passes("the body and the neck again", bench.CatBody).ConfigureAwait(true);
    });

    [Fact]
    public Task AKindARecordHasOneValueOfCannotNeedAllOfThem() => Headless.Run(async () =>
    {
        using var bench = new Bench();
        var chip = bench.Filters.Add(await bench.Offer(FilterKinds.Plugin, "Armory.esp").ConfigureAwait(true));
        chip.NeedsAll = true;
        chip.NeedsAll.ShouldBeFalse();
    });

    [Fact]
    public Task TypingAnotherValueOfAKindJoinsItsChipAsClickingItDoes() => Headless.Run(async () =>
    {
        using var bench = new Bench();
        await bench.Offer(FilterKinds.Uses, "50 Neck").ConfigureAwait(true);
        bench.Filters.AddTyped("slot:32")!.Problem.ShouldBeNull();
        bench.Filters.AddTyped("slot:50")!.Problem.ShouldBeNull();
        bench.Filters.Chips.ShouldHaveSingleItem().Text.ShouldBe("Uses Slot: 32 Body or 50 Neck");
        bench.Filters.AddTyped("-slot:50")!.Problem.ShouldBeNull();
        bench.Filters.Chips.Select(c => c.Text).ShouldBe(["Uses Slot: 32 Body", "Doesn't Use Slot: 50 Neck"]);
    });

    // a list marked from the UI thread, as after every edit, has its filter values counted off it
    [Fact]
    public async Task TheValuesOnOfferAreCountedOffTheThreadThatMarkedTheList()
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Cuirass");
        var armors = RecordCatalog.Read(GameData.Load(game.Write().Open().Source), Armor);
        var counted = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var filters = new RecordFilters(
            StubLookups.With(races: (_, _) =>
            {
                counted.TrySetResult(Environment.CurrentManagedThreadId);
                return Task.FromResult(new RaceSupport(new Dictionary<FormKey, IReadOnlySet<FormKey>>(), new Dictionary<FormKey, RecordSummary>()));
            }),
            new Dictionary<int, string>(), [], _ => { })
        { Wanted = true };
        filters.Show(armors);
        using var scopes = new BehaviorSubject<FilterScope?>(null);
        using var tests = filters.Tests(scopes).Subscribe(_ => { });

        var marking = Environment.CurrentManagedThreadId;
        scopes.OnNext(new FilterScope(armors, 0, 0, true, [Row("Cuirass", "Cuirass", 1)]));

        (await counted.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken).ConfigureAwait(true)).ShouldNotBe(marking);
    }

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
        var failures = new List<string>();
        using var filters = new RecordFilters(StubLookups.With(), new Dictionary<int, string>(), [], failures.Add);
        filters.Show(armors);
        using var scopes = new BehaviorSubject<FilterScope?>(new FilterScope(armors, 0, 0, true, [cuirass]));
        using var tests = filters.Tests(scopes).Subscribe(_ => { });
        filters.Add(new RecordOffer(FilterKinds.Plugin, "Gated", "Gated", new GatedTest(row =>
        {
            if (row == cuirass)
            {
                counting.Release();
                armorCounted.Wait(TestContext.Current.CancellationToken);
                throw new InvalidOperationException("the armors could not be counted");
            }
            return true;
        })));
        await counting.WaitAsync(TestContext.Current.CancellationToken).ConfigureAwait(true);

        // the weapons are listed before the armors' count fails and before they are counted
        filters.Show(weapons);
        armorCounted.Set();
        await Ui.Until(() => failures.Any(f => f.Contains("the armors could not be counted", StringComparison.Ordinal)), "the armors' failure shown").ConfigureAwait(true);
        filters.Reads.ShouldBe(new FilterReads(weapons, filters.Reads.Kinds));
        filters.Reads.Kinds.ShouldBeEmpty();
        var typed = filters.AddTypedAsync("plugin:Armory.esp", TestContext.Current.CancellationToken);
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        typed.IsCompleted.ShouldBeFalse();

        scopes.OnNext(new FilterScope(weapons, 0, 0, true, [sword]));
        (await typed.ConfigureAwait(true)).ShouldNotBeNull().Problem.ShouldBeNull();
        filters.Chips.ShouldHaveSingleItem().Values.Select(v => v.Name).ShouldBe(["Gated", "Armory.esp"]);
    });

    [Theory]
    [InlineData("its values")]
    [InlineData("its sets")]
    [InlineData("the counts")]
    public Task ASavedValueNothingIsFoundOutAboutIsMarkedMissingAndTheListWaitsOnItNoLonger(string failing) => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Cuirass");
        var armors = RecordCatalog.Read(GameData.Load(game.Write().Open().Source), Armor);
        var cuirass = new RecordRowViewModel(Armor, armors.Records.Single(), new Dictionary<int, string>());
        var asked = new TaskCompletionSource();
        async Task<T> Fail<T>()
        {
            await asked.Task.ConfigureAwait(false);
            throw new InvalidOperationException("nothing could be read");
        }
        var failures = new List<string>();
        using var filters = new RecordFilters(
            StubLookups.With(facts: failing == "its values" ? (_, _, _) => Fail<RecordFacts>() : null, sameSet: failing == "its sets" ? _ => Fail<IReadOnlyList<ArmorSet>>() : null),
            new Dictionary<int, string>(), [], failures.Add);
        filters.Show(armors);
        using var scopes = new BehaviorSubject<FilterScope?>(new FilterScope(armors, 0, 0, true, [cuirass]));
        var answers = 0;
        using var tests = filters.Tests(scopes).Subscribe(_ => answers++);
        await Ui.Until(() => answers == 1, "the list with no filter").ConfigureAwait(true);

        filters.Apply(new SavedFilter("", [failing == "its sets"
            ? new SavedChip("sameSet", false, [new SavedValue(cuirass.Record.FormKey.ToString(), "Same set")])
            : new SavedChip("keyword", false, [new SavedValue("ArmorHeavy", "ArmorHeavy")])]));
        if (failing == "the counts")
        {
            filters.Add(new RecordOffer(FilterKinds.Plugin, "Failing", "Failing", new GatedTest(_ =>
            {
                asked.Task.Wait(TestContext.Current.CancellationToken);
                throw new InvalidOperationException("nothing could be read");
            })));
        }
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        (answers, filters.Preparing).ShouldBe((1, true));

        asked.SetResult();

        await Ui.Until(() => answers > 1 && !filters.Preparing, "the list filtered", () => $"{answers} answers, {string.Join("; ", failures)}").ConfigureAwait(true);
        filters.Chips[0].Missing.ShouldNotBeNull();
        failures.ShouldContain(f => f.Contains("nothing could be read", StringComparison.Ordinal));
    });

    [Fact]
    public Task AValueNoRecordLeftHoldsIsStillShownOnceItsKindIsReadAgain() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Cuirass");
        game.Mod("Wardrobe").Armors.AddNew("Boots");
        var armors = RecordCatalog.Read(GameData.Load(game.Write().Open().Source), Armor);
        IReadOnlyList<RecordRowViewModel> rows = [.. armors.Records.Select(r => new RecordRowViewModel(Armor, r, new Dictionary<int, string>()))];
        var none = new Dictionary<FormKey, IReadOnlySet<string>>();
        var marked = new Dictionary<FormKey, IReadOnlySet<string>> { [armors.Records.Single(r => r.EditorId == "Cuirass").FormKey] = new HashSet<string> { "Mark01" } };
        var read = new TaskCompletionSource<RecordFacts>(TaskCreationOptions.RunContinuationsAsynchronously);
        read.SetResult(new RecordFacts(marked, none, none, []));
        using var filters = new RecordFilters(StubLookups.With(facts: (_, _, _) => read.Task), new Dictionary<int, string>(), [], e => throw new InvalidOperationException(e)) { Wanted = true };
        filters.Show(armors);
        using var scopes = new BehaviorSubject<FilterScope?>(new FilterScope(armors, 0, 0, true, rows));
        using var tests = filters.Tests(scopes).Subscribe(_ => { });
        IEnumerable<(string, string?)> Keywords() => Chips.Section(filters, FilterKinds.Keyword).Values.Select(v => (v.Label, v.CountText));
        await Ui.Until(() => filters.Reads.Kinds.ContainsKey(FilterKinds.Keyword), "the keywords read").ConfigureAwait(true);
        Chips.Choose(filters, FilterKinds.Keyword);
        Keywords().ShouldBe([("Mark01", "1")]);
        filters.Add(filters.Offers.Single(o => o.Kind == FilterKinds.Plugin && o.Name == "Wardrobe.esp"));
        await Ui.Until(() => Keywords().SequenceEqual([("Mark01", "0")]), "none left counted").ConfigureAwait(true);

        read = new(TaskCreationOptions.RunContinuationsAsynchronously);
        scopes.OnNext(new FilterScope(armors, 1, 0, true, rows));
        await Ui.Until(() => Chips.Section(filters, FilterKinds.Keyword).Pending, "the keywords being read again").ConfigureAwait(true);
        Keywords().ShouldBeEmpty();
        read.SetResult(new RecordFacts(marked, none, none, []));
        await Ui.Until(() => !Chips.Section(filters, FilterKinds.Keyword).Pending, "the keywords read again").ConfigureAwait(true);
        Keywords().ShouldBe([("Mark01", "0")]);
    });

    // a value whose test is the one given
    private sealed class GatedTest(Func<RecordRowViewModel, bool?> test) : IRowTest
    {
        public bool Ready(FilterScope scope) => true;

        public Task<Func<RecordRowViewModel, bool?>> Prepare(FilterScope scope, CancellationToken cancel) => Task.FromResult(test);
    }

    private static RecordRowViewModel Row(string editorId, string name, uint id, int[]? slots = null) =>
        new(Armor, new RecordSummary(new FormKey(Armory, id), editorId, name, [Armory]), new Dictionary<int, string>()) { BipedSlots = slots?.ToHashSet() };

    // filters over four armors: a Nord's body, a Khajiit's body and neck, a ring on the neck for Khajiit, and a hood and body for no race
    private sealed class Bench : IDisposable
    {
        private readonly SkyrimMo2 _game = new();
        private readonly BehaviorSubject<FilterScope?> _scopes;
        private readonly IDisposable _tests;
        private Func<RecordRowViewModel, bool?>? _test;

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
            await Ui.Until(() => _test is not null && Rows.Where(r => _test(r) != false).SequenceEqual(wanted), what, () => string.Join(", ", Rows.Where(r => _test?.Invoke(r) ?? false).Select(r => r.Name)))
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

    [Fact]
    public Task ARecordAFrameworkRollsAKeywordForIsListedAsPossibleWhicheverWayTheKeywordIsFilteredBy() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("Lucky", "Sure");
        var armory = game.Mod("Armory");
        armory.Armors.AddNew("Iron");
        armory.Armors.AddNew("Steel");
        game.Files("Rules", "A_KID.ini", "Keyword = Lucky|Armor|Iron|NONE|50\nKeyword = Sure|Armor|Steel\n");
        game.Files("Rules", "SKSE/Plugins/po3_Tweaks.dll", "");
        using var project = ProjectSetup.Open(game.Write(), patchers: [BuiltPatchers.Get("kid")]);
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 2, "both armors").ConfigureAwait(true);
        var records = project.Records!;
        IEnumerable<string> Listed() => records.Rows.Select(r => $"{r.EditorId}{(r.IsPossible ? " possible" : "")}").Order(StringComparer.Ordinal);
        async Task Shows(string typed, params string[] wanted)
        {
            foreach (var chip in records.Filters.Chips.ToList())
            {
                records.Filters.Remove(chip);
            }
            records.Filters.Wanted = true;
            (await records.Filters.AddTypedAsync(typed, TestContext.Current.CancellationToken).ConfigureAwait(true)).ShouldNotBeNull().Problem.ShouldBeNull();
            await Ui.Until(() => Listed().SequenceEqual(wanted), typed, () => string.Join(", ", Listed())).ConfigureAwait(true);
        }

        await Shows("keyword:Lucky", "Iron possible").ConfigureAwait(true);
        await Shows("-keyword:Lucky", "Iron possible", "Steel").ConfigureAwait(true);
        await Shows("keyword:Sure", "Steel").ConfigureAwait(true);
        records.Filters.Chips.Single().Include(records.Filters.OffersOf(FilterKinds.Keyword).Single(o => o.Name == "Lucky"));
        await Ui.Until(() => Listed().SequenceEqual(["Iron possible", "Steel"]), "either keyword", () => string.Join(", ", Listed())).ConfigureAwait(true);
        records.Filters.Remove(records.Filters.Chips.Single());
        await Ui.Until(() => Listed().SequenceEqual(["Iron", "Steel"]), "both again, neither only possible", () => string.Join(", ", Listed())).ConfigureAwait(true);
    });
}
