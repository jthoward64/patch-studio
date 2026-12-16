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

    private static ProjectSession Open(TempTree tree, SkyrimMod master)
    {
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        return new ProjectSession(GameData.Load(TestAmethyst.Profile(tree, "+Base\n")), Project.Of([]), []);
    }
}
