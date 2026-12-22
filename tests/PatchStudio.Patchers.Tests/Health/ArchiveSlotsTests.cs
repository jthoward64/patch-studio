// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using Shouldly;
using Fallout4 = Mutagen.Bethesda.Fallout4;

namespace PatchStudio.Patchers.Tests.Health;

public sealed class ArchiveSlotsTests
{
    private static readonly Version Old = new(1, 10, 163, 0);

    [Fact]
    public void BeforeTheRaisedRuntimeTheGeneralAndTextureArchivesPastTheirSlotsAreProblems()
    {
        Run(Archives(255, 254), Old).Findings.ShouldBeEmpty();

        var over = Run(Archives(256, 256), Old);
        over.Findings.Select(f => (f.Level, f.Code, f.Subjects.Count, f.Subjects[0])).ShouldBe([
            (HealthLevel.Problem, "TooManyGeneral", 1, new FileSubject("General255.ba2")),
            (HealthLevel.Problem, "TooManyTextures", 2, new FileSubject("Textures254.ba2"))]);
        ((PatcherText)over.Findings[0].Problem).Text.ShouldStartWith("256 general archives load, more than the 255 this version of the game takes", Case.Sensitive);
        over.Text.ShouldBe("512 archives load, and every archive in the data folder is one of them. 256 of 255 general and 256 of 254 texture archive slots used.");
    }

    [Fact]
    public void TheRaisedRuntimeTakes1024OfEachKindAndAnUnreadVersionIsTakenAsTheOlderOne()
    {
        Run(Archives(1024, 1024), new Version(1, 11, 240, 0)).Text
            .ShouldBe("2048 archives load, and every archive in the data folder is one of them. 1024 of 1024 general and 1024 of 1024 texture archive slots used.");
        Run(Archives(1025, 0), new Version(1, 11, 240, 0)).Findings.ShouldHaveSingleItem().Code.ShouldBe("TooManyGeneral");

        var unread = Run(Archives(256, 0), null);
        unread.Findings.ShouldHaveSingleItem().Code.ShouldBe("TooManyGeneral");
        unread.Text.ShouldEndWith("256 of 255 general and 0 of 254 texture archive slots used. The game's version could not be read, so the older, lower limit is assumed.", Case.Sensitive);
    }

    [Fact]
    public void ADllThatRaisesTheLimitLiftsItAndIsNamed()
    {
        var lifted = Run(Archives(300, 300), Old, ["F4SE/Plugins/addictol.dll", "F4SE/Plugins/Other.dll"]);

        lifted.Findings.ShouldBeEmpty();
        lifted.Text.ShouldBe("600 archives load, and every archive in the data folder is one of them. 300 general and 300 texture archives load; Addictol.dll raises the limit.");
    }

    [Fact]
    public void AGameBefore110980LoadingNewerArchivesNeedsTheBackportAndANewerGameMustNotHaveIt()
    {
        const string Backport = "F4SE/Plugins/backportedba2support.dll";
        List<LoadedArchive> newer = [new("Old.ba2", false, 1), new("New - Main.ba2", false, 8), new("New - Textures.ba2", true, 7)];

        var missing = Run(newer, Old).Findings.ShouldHaveSingleItem();
        (missing.Level, missing.Code).ShouldBe((HealthLevel.Problem, "BackportMissing"));
        missing.Subjects.ShouldBe([new FileSubject("New - Main.ba2"), new FileSubject("New - Textures.ba2")]);
        ((PatcherText)missing.Problem).Text.ShouldBe(
            "2 archives are in the format of game version 1.10.980 and later, which version 1.10.163 cannot read without BackportedBA2Support.dll (Backported Archive2 Support System): New - Main.ba2, New - Textures.ba2.");

        Run(newer, Old, [Backport]).Findings.ShouldBeEmpty();
        Run([.. newer.Take(1)], Old).Findings.ShouldBeEmpty();
        Run(newer, null).Findings.ShouldBeEmpty();
        Run(newer, new Version(1, 10, 980, 0)).Findings.ShouldBeEmpty();

        var unneeded = Run(newer, new Version(1, 10, 980, 0), [Backport]).Findings.ShouldHaveSingleItem();
        (unneeded.Level, unneeded.Code, unneeded.Subjects.Single()).ShouldBe((HealthLevel.Problem, "BackportUnneeded", new FileSubject("F4SE/Plugins/BackportedBA2Support.dll")));
    }

    private static List<LoadedArchive> Archives(int general, int textures) =>
        [.. Enumerable.Range(0, general).Select(i => new LoadedArchive($"General{i}.ba2", false)), .. Enumerable.Range(0, textures).Select(i => new LoadedArchive($"Textures{i}.ba2", true))];

    private static HealthResult Run(List<LoadedArchive> loaded, Version? game, IReadOnlyList<string>? plugins = null)
    {
        var modlist = new Installed(new TestModlist(GameRelease.Fallout4, new Fallout4.Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4.Fallout4Release.Fallout4)), loaded, game, plugins ?? []);
        return BuiltPatchers.Open("health", modlist).HealthChecks.Single(c => c.Info.Name == "archives").RunNamed(new HealthAsk(modlist, new FakeMachine(), new FakeProject()));
    }

    private sealed class Installed(IModlistContext modlist, List<LoadedArchive> loaded, Version? game, IReadOnlyList<string> plugins) : ForwardedModlist(modlist)
    {
        public override ArchiveListing Archives => new(loaded, []);

        public override Version? GameVersion => game;

        public override IEnumerable<string> FilesUnder(string folder, bool nested = true) => folder == "F4SE/Plugins" ? plugins : base.FilesUnder(folder, nested);
    }
}
