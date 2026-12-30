// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using Shouldly;
using Skyrim = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Patchers.Tests.Health;

public sealed class LinksTests
{
    private static readonly ModKey Base = ModKey.FromFileName("Skyrim.esm");
    private static readonly ModKey Mod = ModKey.FromFileName("Mod.esp");
    private static readonly ModKey Gone = ModKey.FromFileName("Gone.esp");

    [Fact]
    public void EachTargetPluginIsOneWarningCountingItsRecordsOnceAndGivingEachRecordTheFormsItLacks()
    {
        var first = new FormKey(Mod, 0x801);
        var second = new FormKey(Mod, 0x802);
        UnresolvedLink[] links =
        [
            new(first, "Armor", new FormKey(Base, 0x900)),
            new(first, "Armor", new FormKey(Base, 0x901)),
            .. Enumerable.Range(0, 5).Select(i => new UnresolvedLink(second, "Weapon", new FormKey(Base, 0xA00 + (uint)i))),
            new(second, "Weapon", new FormKey(Gone, 0x800)),
        ];

        var result = Run(links);

        result.Text.ShouldBe("Some records reference records missing from the load order.");
        result.Findings.Select(f => (f.Level, f.Code, ((PatcherText)f.Problem).Text, f.Action)).ShouldBe(
        [
            (HealthLevel.Warning, "Unresolved",
                "Some records (2) reference records from Skyrim.esm that are not in the load order.",
                null),
            (HealthLevel.Warning, "Unresolved", "Some records (1) reference records from Gone.esp that are not in the load order.", null),
        ]);
        result.Findings[0].Subjects.ShouldBe([new PluginSubject(Base), new RecordSubject(first, "Armor"), new RecordSubject(second, "Weapon")]);
        result.Findings[0].Details.ShouldBe(links.Take(7).Select(l => new TargetMissing(new RecordSubject(l.Record, l.RecordType), l.Target)));
        result.Findings[1].Details.ShouldBe([new TargetMissing(new RecordSubject(second, "Weapon"), new FormKey(Gone, 0x800))]);
        Run([]).Findings.ShouldBeEmpty();
    }

    private static HealthResult Run(IReadOnlyList<UnresolvedLink> links)
    {
        var modlist = new Linking(links);
        var check = BuiltPatchers.Open("health", modlist).HealthChecks.Single(c => c.Info.Name == "links");
        return check.RunNamed(new HealthAsk(modlist, new FakeMachine(), new FakeProject()));
    }

    private sealed class Linking(IReadOnlyList<UnresolvedLink> links)
        : ForwardedModlist(new TestModlist(GameRelease.SkyrimSE, new Skyrim.SkyrimMod(Base, Skyrim.SkyrimRelease.SkyrimSE)))
    {
        public override IReadOnlyList<UnresolvedLink> UnresolvedLinks() => links;
    }
}
