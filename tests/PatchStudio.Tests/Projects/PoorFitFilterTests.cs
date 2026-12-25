// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Reactive.Subjects;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Projects.Filters;
using Shouldly;

namespace PatchStudio.Tests.Projects;

/// <summary>The Poor Fit filter, which measures armors only once picked, and only those every other filter passes.</summary>
public sealed class PoorFitFilterTests
{
    private static readonly RecordKind Armor = new(typeof(Mutagen.Bethesda.Skyrim.IArmorGetter), "Armor", "ARMO");

    [Fact]
    public Task WomenAndMenAreOfferedUncountedWithNothingMeasuredThoughEveryKindIsReadUntilOneIsPicked() => Headless.Run(async () =>
    {
        using var bench = new Bench(armory: 3, wardrobe: 3);
        (bench.Filters.Wanted, bench.Filters.Open) = (true, true);
        await Ui.Until(() => bench.Filters.Reads.Kinds.ContainsKey(FilterKinds.Keyword), "every kind read").ConfigureAwait(true);
        var section = bench.Filters.Sections.Single(s => s.Kind == FilterKinds.PoorFit);
        section.IsExpanded = true;

        (section.Title, section.Pending, section.HasValues).ShouldBe((Strings.ChipPoorFit, false, true));
        section.Values.Select(v => (v.Label, v.CountText, v.IsEmpty, v.Tip)).ShouldBe([(Strings.OutfitMen, null, false, Strings.ChipPoorFitTip), (Strings.OutfitWomen, null, false, Strings.ChipPoorFitTip)]);
        bench.Measured.ShouldBeEmpty();

        bench.Pick(MaleFemaleGender.Female);
        await bench.Passes("the women's that fit poorly", 2, 4, 6).ConfigureAwait(true);
        bench.Measured.Order().ShouldBe([1, 2, 3, 4, 5, 6]);
        bench.Sexes.Distinct().ShouldBe([MaleFemaleGender.Female]);
        bench.Filters.Chips.Single().Text.ShouldBe(ChipText.Of(Strings.ChipPoorFit, [Strings.OutfitWomen]));
    });

    [Fact]
    public Task OnlyArmorsTheOtherFiltersPassAreMeasuredEachOnceUntilTheProjectChanges() => Headless.Run(async () =>
    {
        using var bench = new Bench(armory: 3, wardrobe: 3);
        var armory = await bench.Plugin("Armory.esp").ConfigureAwait(true);
        bench.Filters.Add(armory);
        await bench.Passes("the armory's", 1, 2, 3).ConfigureAwait(true);

        bench.Pick(MaleFemaleGender.Female);
        await bench.Passes("the armory's that fits poorly", 2).ConfigureAwait(true);
        bench.Measured.Order().ShouldBe([1, 2, 3]);
        // the other plugin is still offered though none of its armors was measured
        bench.Filters.CountOf(await bench.Plugin("Wardrobe.esp").ConfigureAwait(true)).Left.ShouldBe(3);

        bench.Filters.Set(armory, FacetState.Off);
        await bench.Passes("every one that fits poorly", 2, 4, 6).ConfigureAwait(true);
        bench.Measured.Order().ShouldBe([1, 2, 3, 4, 5, 6]);

        bench.Change();
        await Ui.Until(() => bench.Measured.Count == 12, "all measured again after a change").ConfigureAwait(true);
    });

    [Fact]
    public Task AFilterAddedWhileMeasuringStopsItAndWhatWasMeasuredByThenIsKept() => Headless.Run(async () =>
    {
        using var bench = new Bench(armory: 150, wardrobe: 150) { HoldAfter = 128 };
        var wardrobe = await bench.Plugin("Wardrobe.esp").ConfigureAwait(true);
        bench.Pick(MaleFemaleGender.Female);
        await Ui.Until(() => bench.Filters.Measuring == Formats.Format(Formats.RecordsMeasured, 128, 300), "how many were measured", () => bench.Filters.Measuring ?? "nothing").ConfigureAwait(true);
        bench.Filters.Finding.ShouldNotBeNull();
        await Ui.Until(() => bench.Holding, "measuring held").ConfigureAwait(true);

        bench.HoldsFor = n => n <= 150;
        bench.Filters.Add(wardrobe);
        await bench.Passes("the wardrobe's that fit poorly", [.. Enumerable.Range(151, 150).Where(i => i % 2 == 0)]).ConfigureAwait(true);

        bench.Stopped.ShouldBeGreaterThan(0);
        bench.Measured.Order().ShouldBe([.. Enumerable.Range(1, 128), .. Enumerable.Range(151, 150)]);
        (bench.Filters.Measuring, bench.Filters.Finding).ShouldBe((null, null));
    });

    [Fact]
    public Task WithMeshShapeOffItIsNotOfferedAndATypedOrSavedOneSaysSo() => Headless.Run(async () =>
    {
        using var bench = new Bench(armory: 2, wardrobe: 0, meshShape: false);
        await bench.Plugin("Armory.esp").ConfigureAwait(true);
        bench.Filters.Sections.ShouldNotContain(s => s.Kind == FilterKinds.PoorFit);

        var typed = await bench.Filters.AddTypedAsync("poorfit:women", TestContext.Current.CancellationToken).WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken).ConfigureAwait(true);
        typed.ShouldNotBeNull().Problem.ShouldNotBeNull();

        bench.Filters.Apply(new SavedFilter("Mine", [new SavedChip("poorFit", false, [new SavedValue("Female", "Women")])]));
        bench.Filters.Chips.ShouldHaveSingleItem().Missing.ShouldNotBeNull();
    });

    [Fact]
    public Task ItCanBeTypedAndSavedByWhoWearsIt() => Headless.Run(async () =>
    {
        using var bench = new Bench(armory: 3, wardrobe: 0);
        await bench.Plugin("Armory.esp").ConfigureAwait(true);
        (await bench.Filters.AddTypedAsync("poorfit:men", TestContext.Current.CancellationToken).ConfigureAwait(true)).ShouldNotBeNull().Problem.ShouldBeNull();
        await bench.Passes("the men's that fit poorly", 1, 3).ConfigureAwait(true);

        var saved = bench.Filters.Snapshot("Mine", group: false, textures: false);
        bench.Filters.Remove(bench.Filters.Chips.Single());
        bench.Filters.Apply(saved);
        await bench.Passes("the men's again", 1, 3).ConfigureAwait(true);
        bench.Filters.Chips.Single().Missing.ShouldBeNull();
        bench.Measured.Count.ShouldBe(3);
    });

    // filters over numbered armors of two plugins, of which the even fit women poorly and the odd men
    private sealed class Bench : IDisposable
    {
        private readonly SkyrimMo2 _game = new();
        private readonly BehaviorSubject<FilterScope?> _scopes;
        private readonly IDisposable _tests;
        private readonly IReadOnlyList<RecordRowViewModel> _rows;
        private readonly Dictionary<FormKey, int> _numbers;
        private Func<RecordRowViewModel, bool?> _test = _ => true;
        private int _stopped;
        private int _holding;

        public Bench(int armory, int wardrobe, bool meshShape = true)
        {
            var (first, second) = (_game.Mod("Armory"), _game.Mod("Wardrobe"));
            foreach (var i in Enumerable.Range(1, armory + wardrobe))
            {
                (i <= armory ? first : second).Armors.AddNew($"Armor{i:000}");
            }
            var catalog = RecordCatalog.Read(GameData.Load(_game.Write().Open().Source), Armor);
            _rows = [.. catalog.Records.OrderBy(r => r.EditorId, StringComparer.Ordinal).Select(r => new RecordRowViewModel(Armor, r, new Dictionary<int, string>()))];
            _numbers = _rows.Select((r, i) => (r.Record.FormKey, i + 1)).ToDictionary();
            Filters = new RecordFilters(StubLookups.With(poorFit: meshShape ? PoorFit : null), new Dictionary<int, string>(), [], e => throw new InvalidOperationException(e));
            Filters.Show(catalog);
            _scopes = new(new FilterScope(catalog, 0, 0, true, _rows));
            _tests = Filters.Tests(_scopes).Subscribe(t => _test = t);
        }

        public RecordFilters Filters { get; }

        public ConcurrentQueue<int> Measured { get; } = [];

        public ConcurrentQueue<MaleFemaleGender> Sexes { get; } = [];

        /// <summary>How many armors are measured before measuring waits to be stopped.</summary>
        public int HoldAfter { get; set; } = int.MaxValue;

        /// <summary>Which armors, by number, a held measuring call is for; one for none of them is measured.</summary>
        public Func<int, bool> HoldsFor { get; set; } = _ => true;

        public int Stopped => _stopped;

        /// <summary>Whether a measuring call is waiting to be stopped.</summary>
        public bool Holding => Volatile.Read(ref _holding) > 0;

        public void Pick(MaleFemaleGender sex) => Filters.Set(Filters.OffersOf(FilterKinds.PoorFit).Single(o => Equals(o.Key, sex)), FacetState.Include);

        public void Change() => _scopes.OnNext(_scopes.Value! with { Changes = _scopes.Value.Changes + 1 });

        public async Task<FilterOffer> Plugin(string name)
        {
            await Ui.Until(() => Filters.OffersOf(FilterKinds.Plugin).Any(o => o.Name == name), $"{name} offered").ConfigureAwait(true);
            return Filters.OffersOf(FilterKinds.Plugin).Single(o => o.Name == name);
        }

        public Task Passes(string what, params int[] wanted) =>
            Ui.Until(() => !Filters.Preparing && Shown().SequenceEqual(wanted), what, () => string.Join(", ", Shown()));

        public void Dispose()
        {
            _tests.Dispose();
            Filters.Dispose();
            _scopes.Dispose();
            _game.Dispose();
        }

        private IEnumerable<int> Shown() => _rows.Where(r => _test(r) != false).Select(r => _numbers[r.Record.FormKey]);

        private async Task<IReadOnlySet<FormKey>> PoorFit(RecordKind kind, IReadOnlyList<RecordSummary> records, MaleFemaleGender sex, CancellationToken cancel)
        {
            if (Measured.Count >= HoldAfter && records.Any(r => HoldsFor(_numbers[r.FormKey])))
            {
                Interlocked.Increment(ref _holding);
                try
                {
                    await Task.Delay(Timeout.Infinite, cancel).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    Interlocked.Increment(ref _stopped);
                    throw;
                }
            }
            Sexes.Enqueue(sex);
            foreach (var record in records)
            {
                Measured.Enqueue(_numbers[record.FormKey]);
            }
            return records.Where(r => _numbers[r.FormKey] % 2 == (sex == MaleFemaleGender.Female ? 0 : 1)).Select(r => r.FormKey).ToHashSet();
        }
    }
}
