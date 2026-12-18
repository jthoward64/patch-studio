// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Core.Records;
using PatchStudio.Core.Records.Sets;
using Shouldly;

namespace PatchStudio.Core.Tests.Records;

/// <summary>
/// The best outfit proposed from each base game and Creation Club armor is one the offline ranking found best, read from the games' own data
/// folders. Runs only when <c>PATCHSTUDIO_OUTFIT_PINS</c> names the pins file the offline ranking wrote.
/// </summary>
public sealed class OutfitProposalsPinTests
{
    [Fact]
    public void EachArmorsBestOutfitIsOneTheOfflineRankingFoundBest()
    {
        var file = Environment.GetEnvironmentVariable("PATCHSTUDIO_OUTFIT_PINS");
        Assert.SkipWhen(string.IsNullOrEmpty(file), "PATCHSTUDIO_OUTFIT_PINS names no pins file");
        using var pins = JsonDocument.Parse(File.ReadAllText(file!));

        foreach (var game in pins.RootElement.GetProperty("games").EnumerateArray())
        {
            var release = Enum.Parse<GameRelease>(game.GetProperty("release").GetString()!);
            using var tree = new TempTree();
            var plugins = tree.File("plugins.txt", string.Concat(game.GetProperty("plugins").EnumerateArray().Select(p => $"*{p.GetString()}\n")));
            var records = new RecordResolver(GameData.Load(new GameDataFolder(release, game.GetProperty("gameDirectory").GetString()!, plugins).Open()), RecordKinds.For(release));
            var catalog = records.Catalog(records.Kind("Armor"));
            var seeds = game.GetProperty("seeds").EnumerateArray().ToList();
            var asked = seeds.Select(s => catalog.Find(Key(s.GetProperty("seed")))).OfType<RecordSummary>().ToList();
            asked.Count.ShouldBe(seeds.Count, $"{release}: pinned armors the data folder has");

            var found = OutfitProposals.Of(records, _ => null, asked);

            List<string> wrong = [];
            foreach (var seed in seeds)
            {
                var key = Key(seed.GetProperty("seed"));
                var best = seed.GetProperty("best").EnumerateArray().Select(Shown).ToList();
                var mine = found[key] is [var first, ..] ? Shown(first) : "none";
                if (!best.Contains(mine))
                {
                    wrong.Add($"{key}: {mine} for {string.Join(" or ", best)}");
                }
            }
            TestContext.Current.SendDiagnosticMessage($"{release}: {seeds.Count} armors, {wrong.Count} with another best outfit");
            wrong.ShouldBeEmpty($"{release}: {string.Join('\n', wrong.Take(10))}");
        }
    }

    private static FormKey Key(JsonElement form) => FormKey.Factory(form.GetString());

    private static string Pieces(IEnumerable<FormKey> pieces) => string.Join(' ', pieces.Select(p => p.ToString().ToUpperInvariant()).Order(StringComparer.Ordinal));

    private static string Shown(JsonElement best) =>
        $"{Pieces(best.GetProperty("pieces").EnumerateArray().Select(Key))} mixed {best.GetProperty("mixed").GetBoolean()} "
        + string.Join(" ", best.GetProperty("lighter").EnumerateObject().Select(l => $"{(l.Name == "without head" ? LighterOutfit.WithoutHead : LighterOutfit.WithoutHeadAndArms)}: {Pieces(l.Value.EnumerateArray().Select(Key))}"));

    private static string Shown(OutfitProposal proposal) =>
        $"{Pieces(proposal.Pieces)} mixed {proposal.Mixed} " + string.Join(" ", proposal.Lighter.Select(l => $"{l.Kind}: {Pieces(l.Pieces)}"));
}
