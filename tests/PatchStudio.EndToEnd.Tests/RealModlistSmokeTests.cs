// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Discovery;
using PatchStudio.Core.Modlists.Storage;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests;

/// <summary>
/// Every modlist the app would offer, stored in a modlists file or found on this computer, opened as the app opens it, a
/// batch of its armors read through every panel's path. Runs only when
/// <c>PATCHSTUDIO_SMOKE_MODLISTS</c> names a stored modlists file; reads, never writes.
/// </summary>
public sealed class RealModlistSmokeTests
{
    private const int Batch = 200;

    [Fact]
    public void EveryModlistTheAppOffersOpensAndItsArmorsReadThroughEveryPanel()
    {
        var store = Environment.GetEnvironmentVariable("PATCHSTUDIO_SMOKE_MODLISTS");
        Assert.SkipWhen(string.IsNullOrEmpty(store), "PATCHSTUDIO_SMOKE_MODLISTS names no stored modlists file");
        var library = new ModlistLibrary(ModlistStore.Load(store!).Unwrap(), ModlistDiscovery.Find());
        library.Entries.ShouldNotBeEmpty();

        using var tree = new TempTree();
        foreach (var modlist in library.Entries.Select(e => e.Modlist))
        {
            var label = modlist.Name ?? modlist.Source.ToString();
            var clock = Stopwatch.StartNew();
            var session = new ProjectSession(GameData.Load(modlist.Open().Source), Project.Of([]), tree.Path("project"), BuiltPatchers.All, options: SessionOptions.Default with { MeshShape = true });
            var opened = clock.Elapsed;
            var armor = session.Records.Kind("Armor");
            var records = session.Contexts(armor, session.Records.Catalog(armor).Records.Take(Batch));
            var states = TraitStates.For(session.Patchers, session.Replay, records, session.Modlist, session.Baseline, TestContext.Current.CancellationToken);
            var suggestions = SuggestionStates.For(session.Patchers, session.Replay, TraitStates.Effective(session.Replay, records, session.Modlist, session.Baseline, TestContext.Current.CancellationToken), session.Modlist, TestContext.Current.CancellationToken);
            foreach (var record in records)
            {
                session.Previews(record.FormKey);
            }

            session.Patchers.Failures.ShouldBeEmpty(label);
            TestContext.Current.SendDiagnosticMessage(
                $"{label}: opened in {opened.TotalSeconds:F1}s, {records.Count} armors read in {(clock.Elapsed - opened).TotalSeconds:F1}s, {states.Count} trait states, {suggestions.Count} suggestions");
        }
    }
}
