// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using Shouldly;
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
            "SKSE for game version 1.6.1170 is not installed: the game folder needs skse64_1_6_1170.dll, and has skse64_1_6_640.dll. Plugins built for SKSE do not load until it matches.");

        var noLibrary = Extender(new Installed(plugins, ["skse64_loader.exe", "skse64_1_6_1170.dll"], Game));
        ((PatcherText)noLibrary.Findings.ShouldHaveSingleItem().Problem).Text.ShouldBe(
            "No Address Library for game version 1.6.1170.0 is installed: versionlib-1-6-1170-0.bin is not in SKSE/Plugins. Most SKSE plugins need it to start.");

        var fine = Extender(new Installed([.. plugins, "SKSE/Plugins/versionlib-1-6-1170-0.bin"], ["skse64_loader.exe", "skse64_1_6_1170.dll"], Game));
        fine.Findings.ShouldBeEmpty();
        fine.Text.ShouldBe("1 DLL plugins in SKSE/Plugins; SKSE 1.6.1170 and its Address Library are installed for the game's version.");

        var unread = Extender(new Installed(plugins, ["skse64_loader.exe"], null));
        unread.Findings.ShouldBeEmpty();
        unread.Text.ShouldBe("1 DLL plugins in SKSE/Plugins; SKSE is installed. The game's version could not be read, so the script extender's and Address Library's versions were not checked.");

        Extender(new Installed([], [], Game)).Text.ShouldBe("No DLL plugins are installed in SKSE/Plugins.");
    }

    [Fact]
    public void RulesForAFrameworkNotInstalledAndAFrameworkWithNoRulesAreWarnings()
    {
        RuntimeFramework kid = new("Keyword Item Distributor", "SKSE/Plugins/po3_KeywordItemDistributor.dll", 3, ["Armory_KID.ini", "Weapons_KID.ini"]);
        RuntimeFramework spid = new("Spell Perk Item Distributor", "SKSE/Plugins/po3_SpellPerkItemDistributor.dll", 0, []);
        RuntimeFramework bos = new("Base Object Swapper", "SKSE/Plugins/po3_BaseObjectSwapper.dll", 1, ["Trees_SWAP.ini"]);

        var found = Frameworks(new Installed(["SKSE/Plugins/po3_SpellPerkItemDistributor.dll", "SKSE/Plugins/po3_BaseObjectSwapper.dll"], [], Game, [kid, spid, bos]));

        found.Findings.Select(f => (f.Code, f.Subjects.Count, ((PatcherText)f.Problem).Text)).ShouldBe([
            ("RulesWithoutFramework", 2, "Keyword Item Distributor rules are installed (3), but SKSE/Plugins/po3_KeywordItemDistributor.dll is not, so the game never applies them."),
            ("FrameworkUnused", 1, "Spell Perk Item Distributor is installed (SKSE/Plugins/po3_SpellPerkItemDistributor.dll), but no rules are installed for it, so it does nothing.")]);
        Frameworks(new Installed(["SKSE/Plugins/po3_BaseObjectSwapper.dll"], [], Game, [bos])).Findings.ShouldBeEmpty();
    }

    private static HealthResult Extender(IModlistContext modlist) => Check(modlist, "extender");

    private static HealthResult Frameworks(IModlistContext modlist) => Check(modlist, "installed");

    private static HealthResult Check(IModlistContext modlist, string name) =>
        BuiltPatchers.Open("health", modlist).HealthChecks.Single(c => c.Info.Name == name).Run(new HealthAsk(modlist, new FakeMachine()));

    private sealed class Installed(IReadOnlyList<string> data, IReadOnlyList<string> gameFolder, Version? game, IReadOnlyList<RuntimeFramework>? frameworks = null)
        : ForwardedModlist(new TestModlist(GameRelease.SkyrimSE, new Skyrim.SkyrimMod(ModKey.FromFileName("Skyrim.esm"), Skyrim.SkyrimRelease.SkyrimSE)))
    {
        public override IEnumerable<string> FilesUnder(string folder, bool nested = true) =>
            data.Where(p => p.StartsWith(folder + "/", StringComparison.OrdinalIgnoreCase) && (nested || !p[(folder.Length + 1)..].Contains('/', StringComparison.Ordinal)));

        public override bool FileExists(string path) => data.Contains(path, StringComparer.OrdinalIgnoreCase);

        public override IReadOnlyList<string> GameFolderFiles => gameFolder;

        public override Version? GameVersion => game;

        public override IReadOnlyList<RuntimeFramework> RuntimeFrameworks => frameworks ?? [];
    }
}
