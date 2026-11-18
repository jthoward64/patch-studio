// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;
using PatchStudio.Contract;
using PatchStudio.Core.Patching;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class PatcherSessionsTests
{
    [Fact]
    public void PatchersOpenTogetherAndTheirSessionsKeepTheirOrder()
    {
        using var others = new CountdownEvent(4);
        var firstSawOthers = false;
        List<IPatcher> patchers =
        [
            new Opening(new FakePatcher("p0", []), () => firstSawOthers = others.Wait(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken)),
            new Opening(new FakePatcher("p1", []), () => others.Signal()),
            new Opening(new FakePatcher("p2", []), () => others.Signal()),
            new Opening(new FakePatcher("p3", []), () => throw new InvalidOperationException("broken")),
            new Opening(new FakePatcher("p4", []), () => others.Signal()),
            new Opening(new FakePatcher("p5", []), () => others.Signal()),
        ];

        var sessions = PatcherSessions.Open(patchers, null!);

        firstSawOthers.ShouldBeTrue("the first patcher to be opening while the later ones open");
        sessions.Sessions.Select(s => s.Patcher.Id).ShouldBe(["p0", "p1", "p2", "p4", "p5"]);
        sessions.Failures.ShouldHaveSingleItem().Patcher.Id.ShouldBe("p3");
    }

    // runs its action as it opens, then opens the patcher it wraps
    private sealed class Opening(FakePatcher patcher, Action opening) : IPatcher
    {
        public PatcherManifest Manifest => patcher.Manifest;

        public IPatcherSession? Open(IModlistContext modlist, ILogger log)
        {
            opening();
            return patcher.Open(modlist, log);
        }
    }
}
