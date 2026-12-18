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
/// The base games' and Creation Club's armors grouped into sets as the offline rules grouped them, read from the games'
/// own data folders. Runs only when <c>PATCHSTUDIO_SETS_PINS</c> names the pins file the offline rules wrote.
/// </summary>
public sealed class ArmorSetsPinTests
{
    [Fact]
    public void EachArmorsSetIsTheOneTheOfflineRulesFound()
    {
        var file = Environment.GetEnvironmentVariable("PATCHSTUDIO_SETS_PINS");
        Assert.SkipWhen(string.IsNullOrEmpty(file), "PATCHSTUDIO_SETS_PINS names no pins file");
        using var pins = JsonDocument.Parse(File.ReadAllText(file!));

        foreach (var game in pins.RootElement.GetProperty("games").EnumerateArray())
        {
            var release = Enum.Parse<GameRelease>(game.GetProperty("release").GetString()!);
            List<HashSet<FormKey>> sets = [.. game.GetProperty("sets").EnumerateArray().Select(s => s.EnumerateArray().Select(a => FormKey.Factory(a.GetString()!)).ToHashSet())];
            using var tree = new TempTree();
            var plugins = tree.File("plugins.txt", string.Concat(game.GetProperty("plugins").EnumerateArray().Select(p => $"*{p.GetString()}\n")));
            var records = new RecordResolver(GameData.Load(new GameDataFolder(release, game.GetProperty("gameDirectory").GetString()!, plugins).Open()), RecordKinds.For(release));
            var armor = records.Kind("Armor");
            var catalog = records.Catalog(armor);
            var pinned = sets.SelectMany(s => s).ToHashSet();
            var asked = pinned.Select(catalog.Find).OfType<RecordSummary>().ToList();
            asked.Count.ShouldBe(pinned.Count, $"{release}: pinned armors the data folder has");

            var found = ArmorSets.Of(records, _ => null, asked).ToDictionary(s => s.Armor, s => s.Pieces.Where(pinned.Contains).ToHashSet());

            List<string> wrong = [];
            foreach (var set in sets)
            {
                wrong.AddRange(set.Where(a => !found[a].SetEquals(set)).Select(a => $"{a}: {string.Join(' ', found[a].Order())} for {string.Join(' ', set.Order())}"));
            }
            TestContext.Current.SendDiagnosticMessage($"{release}: {pinned.Count} armors in {sets.Count} sets, {wrong.Count} in another set");
            wrong.ShouldBeEmpty($"{release}: {string.Join('\n', wrong.Take(20))}");
        }
    }
}
