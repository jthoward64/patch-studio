// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests;

/// <summary>A session read the way the app's panels read it in the background, while the project changes.</summary>
/// <remarks>A guard against unsafe sharing anywhere on those paths, patchers' caches included; passing does not prove there is none.</remarks>
public sealed class ProjectSessionConcurrencyTests
{
    // two of each reader, as two panels can ask at once
    private static readonly int[] ReaderStrides = [5, 7];

    private static readonly int[] ListingStrides = [29, 31, 37, 41];

    private static readonly string[] Traits = ["vanilla:ArmorHeavy", "vanilla:ArmorLight", "vanilla:ArmorCuirass", "vanilla:ArmorMaterialIron", "vanilla:VendorItemArmor"];

    [Fact]
    public async Task PanelsReadingWhileTheProjectChangesNeitherThrowNorLeaveItInconsistent()
    {
        using var game = new SkyrimMo2("ArmorHeavy", "ArmorLight", "ArmorCuirass", "ArmorMaterialIron", "VendorItemArmor");
        game.Mod("SkyUI_SE");
        var armory = game.Mod("Armory");
        string[] names = ["Iron Cuirass", "Steel Plate Armor", "Leather Boots", "Fur Helmet", "Hide Shield"];
        var armors = Enumerable.Range(0, 30).Select(i =>
        {
            var armor = armory.Armors.AddNew($"Armor{i}");
            armor.Name = names[i % names.Length];
            armor.BodyTemplate = new BodyTemplate
            {
                ArmorType = i % 2 == 0 ? ArmorType.HeavyArmor : ArmorType.LightArmor,
                FirstPersonFlags = i % 3 == 0 ? BipedObjectFlag.Body : BipedObjectFlag.Feet,
            };
            return armor.FormKey;
        }).ToList();
        game.Files("KID", "Rules_KID.ini", "Keyword = PS_Kid|Armor|NONE|HEAVY|100\n");
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher.ini", "[Patcher]\niEnableArmorPatching=1\n");
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, new Project(modlist.Id, []));
        var kind = session.Records.Kind("Armor");
        var catalog = session.Records.Catalog(kind).Records;
        var clock = Stopwatch.StartNew();

        // each worker steps through the records by its own stride on a thread of its own, so it runs however busy the pool is; one that throws faults and fails the test;
        // four steps at least, so the writer's do, undo, do, do leaves actions however slow the machine
        Task Worker(int stride, Action<int> step) => Task.Factory.StartNew(
            () =>
            {
                for (var n = stride; n <= stride * 4 || clock.Elapsed < TimeSpan.FromSeconds(2); n += stride)
                {
                    step(n);
                }
            },
            TestContext.Current.CancellationToken, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        IEnumerable<RecordSummary> Some(int n) => Enumerable.Range(0, 1 + (n % 5)).Select(i => catalog[(n + (i * 7)) % catalog.Count]);

        await Task.WhenAll(
        [
            Worker(3, n =>
            {
                if (n % 10 < 6 || !session.CanUndo)
                {
                    session.Do([new ApplyTrait(Traits[n % Traits.Length], [armors[n % armors.Count]])]);
                }
                else if (n % 10 < 9)
                {
                    session.Undo();
                }
                else if (session.CanRedo)
                {
                    session.Redo();
                }
            }),
            .. ReaderStrides.SelectMany(stride => new[]
            {
                Worker(stride, n =>
                {
                    var records = session.Contexts(kind, Some(n));
                    TraitStates.For(session.Patchers, session.Replay, records, session.Modlist, session.Baseline, TestContext.Current.CancellationToken);
                }),
                Worker(stride + 6, n =>
                {
                    var replay = session.Replay;
                    var records = session.Contexts(kind, Some(n));
                    SuggestionStates.For(session.Patchers, replay, TraitStates.Effective(replay, records, session.Modlist, session.Baseline, TestContext.Current.CancellationToken), session.Modlist, TestContext.Current.CancellationToken);
                }),
                Worker(stride + 12, n =>
                {
                    var record = Some(n).First();
                    session.Contexts(kind, [record]);
                    session.Previews(record.FormKey);
                }),
                Worker(stride + 18, _ => session.RuntimeConflicts(ExportFormat.PatcherConfig, "Out")),
            }),
            // listing records alone, as each selection does before anything else
            .. ListingStrides.Select(stride => Worker(stride, n => session.Contexts(kind, Some(n)))),
        ]).ConfigureAwait(true);

        session.Project.Actions.Count.ShouldBeGreaterThan(0);
        var fresh = SkyrimMo2.Open(modlist, session.Project);
        fresh.Replay.Edits.ShouldBe(session.Replay.Edits);
    }
}
