// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text.RegularExpressions;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Projects.Filters;
using Shouldly;

namespace PatchStudio.Tests.Localization;

// the text's language changes here
[Collection("Culture")]
public sealed partial class SearchTipTests
{
    private static readonly string[] Cultures = ["en", "de", "es", "fr", "ru", "ja", "zh-Hans", "zh-Hant"];

    public static TheoryData<string, GameRelease> Cases() => [.. Cultures.SelectMany(c => new[] { GameRelease.SkyrimSE, GameRelease.Fallout4 }.Select(g => (c, g)))];

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task EveryExampleInTheSearchTipNamesOneValueInItsLanguageForEitherGame(string culture, GameRelease release)
    {
        var saved = Strings.Culture;
        Strings.Culture = CultureInfo.GetCultureInfo(culture);
        try
        {
            using var game = new SkyrimMo2();
            game.Mod("Armory").Armors.AddNew("Cuirass");
            var armor = RecordKinds.For(GameRelease.SkyrimSE).Single(k => k.Name == "Armor");
            var scope = new FilterScope(RecordCatalog.Read(GameData.Load(game.Write().Open().Source), armor), 0, 0, true, []);
            var facets = FilterFacets.For(StubLookups.With(), SlotNames.For(release), BipedSlotGroups.For(release));
            var read = await Task.WhenAll(new[] { FilterKinds.Uses, FilterKinds.UsesOnly, FilterKinds.Flag, FilterKinds.Changed, FilterKinds.Named, FilterKinds.Playable }.Select(k => facets[k].Read(scope)));
            FilterOffer[] offers =
            [
                .. read.SelectMany(f => f.Offers),
                new RecordOffer(FilterKinds.Plugin, "Skyrim.esm", ModKey.FromFileName("Skyrim.esm"), Anything.Test),
                new RecordOffer(FilterKinds.Framework, "KID", "KID", Anything.Test),
                new RecordOffer(FilterKinds.Outfit, "GuardOutfit", "GuardOutfit", Anything.Test),
                new RecordOffer(FilterKinds.Race, "Nord (NordRace)", "NordRace", Anything.Test, terms: ["Nord (NordRace)", "Nord", "NordRace"]),
                new RecordOffer(FilterKinds.Keyword, "ArmorHeavy", "ArmorHeavy", Anything.Test),
                new RecordOffer(FilterKinds.Traits, "SAKR", "SAKR", Anything.Test),
            ];

            List<string> examples = [.. ExampleRegex().Matches(Strings.RecordsSearchTip).Select(m => m.Value.TrimEnd('.'))];

            examples.Count.ShouldBeGreaterThan(12);
            examples.Select(e => (e, FilterQuery.Parse(e, offers) is { Problem: null, Values.Count: 1 } ? null : FilterQuery.Parse(e, offers)?.Problem ?? "no filter"))
                .Where(e => e.Item2 is not null).ShouldBeEmpty();
        }
        finally
        {
            Strings.Culture = saved;
        }
    }

    [GeneratedRegex(@"(?<![\p{L}\d])-?[a-z]+:[^\s,，、。（）()]*")]
    private static partial Regex ExampleRegex();

    private sealed class Anything : IRowTest
    {
        public static readonly Anything Test = new();

        public bool Ready(FilterScope scope) => true;

        public Task<Func<RecordRowViewModel, bool?>> Prepare(FilterScope scope, CancellationToken cancel) => Task.FromResult<Func<RecordRowViewModel, bool?>>(_ => true);
    }
}
