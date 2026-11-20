// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class ProjectSessionRaceTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(20);

    [Fact]
    public async Task AChangeAskedWhileAnotherIsAboutToBePublishedWaitsForItSoTheProjectShowsBoth()
    {
        using var tree = new TempTree();
        var mods = $"{TestAmethyst.Skyrim}/profiles/P/mods";
        var master = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var cuirass = master.Armors.AddNew("Cuirass").FormKey;
        var boots = master.Armors.AddNew("Boots").FormKey;
        tree.Dir($"{mods}/Base");
        master.WriteToBinary(tree.Path($"{mods}/Base/Base.esm"));
        tree.File($"{TestAmethyst.Skyrim}/profiles/P/plugins.txt", "*Base.esm\n");
        var tag = new FakeTrait("tag", r => [new Edit(r.FormKey, new AddNameTag(NameTagPosition.Suffix, "[X]"))]);
        var session = new ProjectSession(GameData.Load(TestAmethyst.Profile(tree, "+Base\n")), new Project(Guid.Empty, []), [new FakePatcher("t", [tag])]);
        var version = session.EditVersion;
        using var held = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var publishing = 0;
        session.Publishing = () =>
        {
            if (Interlocked.Increment(ref publishing) == 1)
            {
                held.Set();
                release.Wait(Limit);
            }
        };
        Task Change(FormKey record) => Task.Factory.StartNew(
            () => session.Do([new ApplyTrait("t:tag", [record])]), TestContext.Current.CancellationToken, TaskCreationOptions.LongRunning, TaskScheduler.Default);

        var first = Change(cuirass);
        held.Wait(Limit, TestContext.Current.CancellationToken).ShouldBeTrue();
        var second = Change(boots);
        // a second change free to run while the first is held finishes in this time and publishes before it
        await Task.WhenAny(second, Task.Delay(TimeSpan.FromSeconds(1), TestContext.Current.CancellationToken)).ConfigureAwait(true);
        release.Set();
        await Task.WhenAll(first, second).ConfigureAwait(true);

        session.Replay.Edits.Select(e => e.Edit.Target).ShouldBe([cuirass, boots], ignoreOrder: true);
        session.Replay.Traits.Keys.ShouldBe([cuirass, boots], ignoreOrder: true);
        session.EditVersion.ShouldBe(version + 2);
    }
}
