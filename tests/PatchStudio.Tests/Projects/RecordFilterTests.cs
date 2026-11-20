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
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Cuirass");
        var catalog = RecordCatalog.Read(GameData.Load(game.Write().Open().Source), Armor);
        var nordBody = Row("NordBody", "Nord Body", 1, [Nord], [32]);
        var catBody = Row("CatBody", "Cat Body", 2, [Khajiit], [32, 50]);
        var ring = Row("Ring", "Ring", 3, [], [50]);
        RecordRowViewModel[] rows = [nordBody, catBody, ring];
        using var filters = new RecordFilters(StubLookups.With(),
            new Dictionary<int, string> { [32] = "Body", [50] = "Neck" }, [], _ => { });
        filters.Show(catalog);
        filters.Offer(FilterKinds.Race, FilterOffers.Races(new RaceSupport(rows.ToDictionary(r => r.Record.FormKey, r => r.Races!), new Dictionary<FormKey, RecordSummary>())));
        using var scopes = new BehaviorSubject<FilterScope?>(new FilterScope(catalog, 0, true));
        Func<RecordRowViewModel, bool>? test = null;
        using var tests = filters.Tests(scopes).Subscribe(t => test = t);
        async Task Passes(string what, params RecordRowViewModel[] wanted)
        {
            test = null;
            scopes.OnNext(scopes.Value);
            await Ui.Until(() => test is not null && rows.Where(test).SequenceEqual(wanted), what, () => string.Join(", ", rows.Where(test ?? (_ => false)).Select(r => r.Name))).ConfigureAwait(true);
        }
        FilterOffer Offer(FilterKind kind, string name) => filters.OffersOf(kind).Single(o => o.Name == name);

        await Passes("every row with no chips", nordBody, catBody, ring).ConfigureAwait(true);
        var race = filters.Add(Offer(FilterKinds.Race, Nord.ToString()));
        await Passes("the Nord's", nordBody).ConfigureAwait(true);
        race.Adding = Offer(FilterKinds.Race, Khajiit.ToString());
        await Passes("the Nord's or the Khajiit's", nordBody, catBody).ConfigureAwait(true);
        var neck = filters.Add(Offer(FilterKinds.Uses, "50 Neck"), negated: true);
        neck.Text.ShouldBe("Doesn't Use Slot: 50 Neck");
        await Passes("a race's and not on the neck", nordBody).ConfigureAwait(true);
        await race.Flip.Execute().ToTask().ConfigureAwait(true);
        await Passes("neither race's and not on the neck").ConfigureAwait(true);
        filters.Remove(neck);
        await Passes("neither race's", ring).ConfigureAwait(true);
        filters.Add(Offer(FilterKinds.UsesOnly, "50 Neck"), negated: true).Text.ShouldBe("Also Uses Other Slots: 50 Neck");
        await Passes("neither race's and more than the neck").ConfigureAwait(true);
    });

    [Fact]
    public Task AUsesOnlyChipTakesItsSlotsTogetherSoARecordPassesWhenEverySlotItUsesIsAmongThem() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Cuirass");
        var catalog = RecordCatalog.Read(GameData.Load(game.Write().Open().Source), Armor);
        var cuirass = Row("Cuirass", "Cuirass", 1, slots: [32]);
        var gloves = Row("Gloves", "Gloves", 2, slots: [33]);
        var gauntleted = Row("Gauntleted", "Gauntleted Cuirass", 3, slots: [32, 33]);
        var hooded = Row("Hooded", "Hooded Cuirass", 4, slots: [30, 32]);
        var ring = Row("Ring", "Ring", 5, slots: []);
        RecordRowViewModel[] rows = [cuirass, gloves, gauntleted, hooded, ring];
        using var filters = new RecordFilters(StubLookups.With(), new Dictionary<int, string> { [30] = "Head", [32] = "Body", [33] = "Hands" }, [], _ => { });
        filters.Show(catalog);
        using var scopes = new BehaviorSubject<FilterScope?>(new FilterScope(catalog, 0, true));
        Func<RecordRowViewModel, bool>? test = null;
        using var tests = filters.Tests(scopes).Subscribe(t => test = t);
        async Task Passes(string what, params RecordRowViewModel[] wanted)
        {
            test = null;
            scopes.OnNext(scopes.Value);
            await Ui.Until(() => test is not null && rows.Where(test).SequenceEqual(wanted), what, () => string.Join(", ", rows.Where(test ?? (_ => false)).Select(r => r.Name))).ConfigureAwait(true);
        }

        var only = filters.Add(filters.OffersOf(FilterKinds.UsesOnly).Single(o => o.Name == "32 Body"));
        await Passes("only the body", cuirass).ConfigureAwait(true);
        only.Adding = filters.OffersOf(FilterKinds.UsesOnly).Single(o => o.Name == "33 Hands");
        only.Text.ShouldBe("Uses Only Slots: 32 Body, 33 Hands");
        await Passes("body and hands together", cuirass, gloves, gauntleted).ConfigureAwait(true);
        await only.Flip.Execute().ToTask().ConfigureAwait(true);
        only.Text.ShouldBe("Also Uses Other Slots: 32 Body, 33 Hands");
        await Passes("a slot outside them, or none", hooded, ring).ConfigureAwait(true);
    });

    private static RecordRowViewModel Row(string editorId, string name, uint id, FormKey[]? races = null, int[]? slots = null) =>
        new(Armor, new RecordSummary(new FormKey(Armory, id), editorId, name, [Armory]), new Dictionary<int, string>())
        {
            Races = races?.ToHashSet(),
            BipedSlots = slots?.ToHashSet(),
        };
}
