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
    public void PatchersOpenTogetherAndTheirSessionsKeepTheirOrderWithThoseThatDoNotApplySayingWhy()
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
            new Declining("p6", "Needs SkyUI"),
        ];

        var sessions = PatcherSessions.Open(patchers, null!);

        firstSawOthers.ShouldBeTrue("the first patcher to be opening while the later ones open");
        sessions.Sessions.Select(s => s.Patcher.Id).ShouldBe(["p0", "p1", "p2", "p4", "p5"]);
        sessions.Failures.ShouldHaveSingleItem().Patcher.Id.ShouldBe("p3");
        sessions.Closed.Select(c => (c.Patcher.Id, c.Reason)).ShouldBe([("p6", "Needs SkyUI")]);
    }

    [Fact]
    public void APatcherWhoseSessionCannotSayWhatItOffersFailsAsOneThatCannotOpen()
    {
        var tag = new FakeTrait("tag", _ => []);

        var sessions = PatcherSessions.Open([new FakePatcher("good", [tag]), new Unanswering("traits", traits: true), new Unanswering("importers", traits: false)], null!);

        sessions.Sessions.Select(s => s.Patcher.Id).ShouldBe(["good"]);
        sessions.Failures.Select(f => f.Patcher.Id).ShouldBe(["traits", "importers"]);
        sessions.Traits.Select(t => t.QualifiedName).ShouldBe(["good:tag"]);
        sessions.Importers.ShouldBeEmpty();
    }

    // a session that throws when asked for its Traits, or else for its importers
    private sealed class Unanswering(string id, bool traits) : IPatcher, IPatcherSession
    {
        public PatcherManifest Manifest { get; } = new(id, id, new Version(1, 0), HostContract.Version);

        public IReadOnlyList<ITrait> Traits => traits ? throw new InvalidOperationException(id) : [];

        public IReadOnlyList<IImporter> Importers => traits ? [] : throw new InvalidOperationException(id);

        public PatcherOpening Open(IModlistContext modlist, ILogger log) => PatcherOpening.Opened(this);
    }

    // runs its action as it opens, then opens the patcher it wraps
    private sealed class Opening(FakePatcher patcher, Action opening) : IPatcher
    {
        public PatcherManifest Manifest => patcher.Manifest;

        public PatcherOpening Open(IModlistContext modlist, ILogger log)
        {
            opening();
            return patcher.Open(modlist, log);
        }
    }

    private sealed class Declining(string id, string reason) : IPatcher
    {
        public PatcherManifest Manifest { get; } = new(id, id, new Version(1, 0), HostContract.Version);

        public PatcherOpening Open(IModlistContext modlist, ILogger log) => PatcherOpening.NotOpened(reason);
    }
}
