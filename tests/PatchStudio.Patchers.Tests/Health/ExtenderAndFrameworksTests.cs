// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reflection.PortableExecutable;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using PatchStudio.Core.Modlists.Games;
using Shouldly;
using Fallout4 = Mutagen.Bethesda.Fallout4;
using Skyrim = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Patchers.Tests.Health;

public sealed class ExtenderAndFrameworksTests
{
    private static readonly Version Game = new(1, 6, 1170, 0);

    [Fact]
    public void DllPluginsNeedTheLoaderThenTheRuntimeForTheGamesVersionAndItsAddressLibrary()
    {
        string[] plugins = ["SKSE/Plugins/po3_Tweaks.dll", "SKSE/Plugins/po3_Tweaks.ini"];

        Extender(new Installed(plugins, [], Game)).Findings.Select(f => (f.Level, f.Code, f.Subjects.Count)).ShouldBe([
            (HealthLevel.Problem, "ExtenderMissing", 1), (HealthLevel.Warning, "AddressLibraryMissing", 1)]);

        var stale = Extender(new Installed([.. plugins, "SKSE/Plugins/versionlib-1-6-1170-0.bin"], ["SkyrimSE.exe", "skse64_loader.exe", "skse64_1_6_640.dll"], Game));
        ((PatcherText)stale.Findings.ShouldHaveSingleItem().Problem).Text.ShouldBe(
            "SKSE for game version 1.6.1170 is not installed: the game folder needs skse64_1_6_1170.dll, but has skse64_1_6_640.dll. Plugins built for SKSE do not load until you install the version that matches the game.");

        var noLibrary = Extender(new Installed(plugins, ["skse64_loader.exe", "skse64_1_6_1170.dll"], Game));
        ((PatcherText)noLibrary.Findings.ShouldHaveSingleItem().Problem).Text.ShouldBe(
            "No Address Library for game version 1.6.1170.0 is installed: versionlib-1-6-1170-0.bin is not in SKSE/Plugins. Most SKSE plugins need it to start.");

        var fine = Extender(new Installed([.. plugins, "SKSE/Plugins/versionlib-1-6-1170-0.bin"], ["skse64_loader.exe", "skse64_1_6_1170.dll"], Game));
        fine.Findings.ShouldBeEmpty();
        fine.Text.ShouldBe("1 DLL plugins in SKSE/Plugins; SKSE and its Address Library are installed for game version 1.6.1170.");

        var unread = Extender(new Installed(plugins, ["skse64_loader.exe"], null));
        unread.Findings.ShouldBeEmpty();
        unread.Text.ShouldBe("1 DLL plugins in SKSE/Plugins; SKSE is installed. The game's version could not be read, so the script extender's and Address Library's versions were not checked.");

        Extender(new Installed([], [], Game)).Text.ShouldBe("No DLL plugins are installed in SKSE/Plugins.");
    }

    [Fact]
    public void ADllTheExtenderWouldNotLoadOnTheGamesVersionIsAProblemNamingWhy()
    {
        Version se = new(1, 5, 97, 0), early = new(1, 6, 353, 0), future = new(1, 7, 99, 0);
        DateTimeOffset before = DateTimeOffset.FromUnixTimeSeconds(1_700_000_000), after = DateTimeOffset.FromUnixTimeSeconds(1_760_000_000);

        Loads(Skse(5, 0, [])).ShouldBe("loads");
        Loads(Skse(0, 0, [new(1, 6, 1170, 2)])).ShouldBe("loads");
        Loads(Skse(1, 1, [])).ShouldBe("loads");
        Loads(Skse(8, 0, [])).ShouldBe("loads");
        Loads(new ExtenderPlugin("Bare.dll", Machine.Amd64, before, false, null)).ShouldBe("loads");
        Loads(Skse(0, 0, [new(1, 6, 640, 0), new(1, 6, 640, 2)])).ShouldBe(
            "DllGameVersion: Old.dll is built for game versions 1.6.640, not 1.6.1170, so SKSE does not load it.");
        Loads(Skse(1, 0, [])).ShouldBe("DllOlderStructures: Old.dll is built for the game's data structures from before version 1.6.629, so SKSE does not load it on game version 1.6.1170.");
        Loads(Skse(5, 0, []), early).ShouldBe("DllNewerStructures: Old.dll is built for the game's data structures from version 1.6.629 and later, so SKSE does not load it on game version 1.6.353.");
        Loads(Skse(5, 0, [], machine: Machine.I386)).ShouldBe("DllThirtyTwoBit: Old.dll is a 32-bit DLL, which SKSE cannot load.");
        Loads(new ExtenderPlugin("Old.dll", Machine.Amd64, before, false, null), se).ShouldBe(
            "DllGameVersion: Old.dll is not built for game version 1.5.97, so SKSE does not load it.");
        Loads(new ExtenderPlugin("Old.dll", Machine.Amd64, before, true, null), se).ShouldBe("loads");
        Loads(Skse(5, 0, [], built: before), future).ShouldStartWith("DllGameVersion:", Case.Sensitive);
        Loads(Skse(5, 0, [], built: after), future).ShouldBe("loads");
        Loads(Skse(5, 2, [], new(2, 2, 7, 0)), extender: new(2, 2, 6, 0)).ShouldBe(
            "DllExtenderTooOld: Old.dll needs SKSE 2.2.7 or later, but SKSE 2.2.6 is installed, so SKSE does not load it.");
        Loads(Skse(5, 2, [], new(2, 2, 6, 0)), extender: new(2, 2, 6, 0)).ShouldBe("loads");

        Version fallout4 = new(1, 11, 191, 0);
        Loads(F4se(4, 4, []), fallout4, GameRelease.Fallout4).ShouldBe("loads");
        Loads(F4se(2, 2, [new(1, 10, 984, 0)]), fallout4, GameRelease.Fallout4).ShouldBe(
            "DllGameVersion: Old.dll is built for game versions 1.10.984, not 1.11.191, so F4SE does not load it.");
        Loads(F4se(1, 1, [], reservedBreaking: 1), fallout4, GameRelease.Fallout4).ShouldStartWith("DllGameVersion:", Case.Sensitive);

        Version oldGen = new(1, 10, 163, 0);
        Loads(F4se(2, 2, [new(1, 10, 984, 0)], query: true), oldGen, GameRelease.Fallout4).ShouldBe("loads");
        Loads(F4se(2, 2, [new(1, 10, 984, 0)]), oldGen, GameRelease.Fallout4).ShouldBe(
            "DllGameVersion: Old.dll is not built for game version 1.10.163, so F4SE does not load it.");
    }

    [Fact]
    public void RulesForAFrameworkNotInstalledAndAFrameworkWithNoRulesAreWarnings()
    {
        RuntimeFramework kid = new("Keyword Item Distributor", "SKSE/Plugins/po3_KeywordItemDistributor.dll", 3, ["Armory_KID.ini", "Weapons_KID.ini"]);
        RuntimeFramework spid = new("Spell Perk Item Distributor", "SKSE/Plugins/po3_SpellPerkItemDistributor.dll", 0, []);
        RuntimeFramework bos = new("Base Object Swapper", "SKSE/Plugins/po3_BaseObjectSwapper.dll", 1, ["Trees_SWAP.ini"]);

        var found = Frameworks(new Installed(["SKSE/Plugins/po3_SpellPerkItemDistributor.dll", "SKSE/Plugins/po3_BaseObjectSwapper.dll"], [], Game, [kid, spid, bos]));

        found.Findings.Select(f => (f.Code, f.Subjects.Count, ((PatcherText)f.Problem).Text)).ShouldBe([
            ("RulesWithoutFramework", 2, "Keyword Item Distributor rules are installed (3) but have no effect, because SKSE/Plugins/po3_KeywordItemDistributor.dll is not installed."),
            ("FrameworkUnused", 1, "Spell Perk Item Distributor is installed (SKSE/Plugins/po3_SpellPerkItemDistributor.dll), but no rules are installed for it, so it does nothing.")]);
        Frameworks(new Installed(["SKSE/Plugins/po3_BaseObjectSwapper.dll"], [], Game, [bos])).Findings.ShouldBeEmpty();
    }

    private static ExtenderPlugin Skse(uint flags, uint extended, Version[] versions, Version? minimum = null, Machine machine = Machine.Amd64, DateTimeOffset? built = null) =>
        new("Old.dll", machine, built ?? DateTimeOffset.FromUnixTimeSeconds(1_700_000_000), false, new(flags, extended, versions, minimum, 0));

    private static ExtenderPlugin F4se(uint address, uint structure, Version[] versions, uint reservedBreaking = 0, bool query = false) =>
        new("Old.dll", Machine.Amd64, DateTimeOffset.UnixEpoch, query, new(address, structure, versions, null, reservedBreaking));

    // the code and text of the one finding about the DLL with the extender and Address Library in place, or "loads"
    private static string Loads(ExtenderPlugin dll, Version? game = null, GameRelease release = GameRelease.SkyrimSE, Version? extender = null)
    {
        game ??= Game;
        var x = SupportedGames.Extender(release)!;
        var result = Extender(new Installed([$"{x.Plugins}/{dll.Name}", .. x.AddressLibrary(game).Select(f => $"{x.Plugins}/{f}")], [x.Loader, x.Runtime(game)], game,
            release: release, dlls: [dll], extender: extender));
        return result.Findings.SingleOrDefault() is { } f ? $"{f.Code}: {((PatcherText)f.Problem).Text}" : "loads";
    }

    private static HealthResult Extender(IModlistContext modlist) => Check(modlist, "extender");

    private static HealthResult Frameworks(IModlistContext modlist) => Check(modlist, "installed");

    private static HealthResult Check(IModlistContext modlist, string name) =>
        BuiltPatchers.Open("health", modlist).HealthChecks.Single(c => c.Info.Name == name).RunNamed(new HealthAsk(modlist, new FakeMachine(), new FakeProject()));

    private sealed class Installed(IReadOnlyList<string> data, IReadOnlyList<string> gameFolder, Version? game, IReadOnlyList<RuntimeFramework>? frameworks = null,
        GameRelease release = GameRelease.SkyrimSE, IReadOnlyList<ExtenderPlugin>? dlls = null, Version? extender = null)
        : ForwardedModlist(new TestModlist(release, release == GameRelease.Fallout4
            ? new Fallout4.Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4.Fallout4Release.Fallout4)
            : new Skyrim.SkyrimMod(ModKey.FromFileName("Skyrim.esm"), Skyrim.SkyrimRelease.SkyrimSE)))
    {
        public override IReadOnlyList<ExtenderPlugin> ExtenderPlugins => dlls ?? [];

        public override Version? ExtenderVersion => extender;

        public override IEnumerable<string> FilesUnder(string folder, bool nested = true) =>
            data.Where(p => p.StartsWith(folder + "/", StringComparison.OrdinalIgnoreCase) && (nested || !p[(folder.Length + 1)..].Contains('/', StringComparison.Ordinal)));

        public override bool FileExists(string path) => data.Contains(path, StringComparer.OrdinalIgnoreCase);

        public override IReadOnlyList<string> GameFolderFiles => gameFolder;

        public override Version? GameVersion => game;

        public override IReadOnlyList<RuntimeFramework> RuntimeFrameworks => frameworks ?? [];
    }
}
