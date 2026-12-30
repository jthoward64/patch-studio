// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using Shouldly;
using Fallout4 = Mutagen.Bethesda.Fallout4;

namespace PatchStudio.Patchers.Tests.Health;

public sealed class ScriptsAndLooseFilesTests
{
    private static readonly Version Old = new(1, 10, 163, 0);
    private const uint NextGenActor = 0xAE6222BE, OldForm = 0x57919410;

    [Fact]
    public void F4seScriptsForAnotherGameVersionAreAProblemByModAndOnesNotF4sesAWarning()
    {
        var modlist = Modlist();
        Script(modlist, "Scripts/Actor.pex", NextGenActor, "Old Framework");
        Script(modlist, "Scripts/Form.pex", OldForm, "F4SE");
        Script(modlist, "Scripts/Game.pex", 1, "Own Game");
        Script(modlist, "Scripts/Sub/Weapon.pex", 1, "Own Game");

        var findings = Run(modlist, "scripts", Old).Findings;

        findings.Select(f => (f.Level, f.Code, ((PatcherText)f.Problem).Text)).ShouldBe([
            (HealthLevel.Problem, "OtherVersion", "1 F4SE scripts from Old Framework are made for a game version other than 1.10.163: actor.pex."),
            (HealthLevel.Warning, "NotExtenders", "1 F4SE scripts are replaced by versions from Own Game that do not come with F4SE: game.pex. Make sure they are made for game version 1.10.163.")]);
        findings[0].Subjects.ShouldBe([new ModSubject("Old Framework"), new FileSubject("Scripts/actor.pex")]);
        Run(modlist, "scripts", new Version(1, 10, 984, 0)).Findings.Select(f => (f.Code, f.Subjects[0])).ShouldBe(
            [("OtherVersion", new ModSubject("F4SE")), ("NotExtenders", new ModSubject("Own Game"))], ignoreOrder: true);
    }

    [Fact]
    public void ScriptsAreNotJudgedOnAGameVersionWithoutKnownScriptsNorTheGamesOwnArchivedOnesNorAnF4seNotCovered()
    {
        var modlist = Modlist();
        Script(modlist, "Scripts/Actor.pex", NextGenActor, "Framework");
        Run(modlist, "scripts", new Version(1, 11, 191, 0)).Findings.ShouldBeEmpty();
        Run(modlist, "scripts", null).Findings.ShouldBeEmpty();

        var game = Modlist();
        Script(game, "Scripts/Actor.pex", 1, null);
        Script(game, "Scripts/Form.pex", OldForm, "F4SE");
        game.Archived.Add("Scripts/Actor.pex");
        Run(game, "scripts", Old).Findings.ShouldBeEmpty();
        game.Archived.Clear();
        Run(game, "scripts", Old).Findings.ShouldHaveSingleItem().Subjects.ShouldBe([new FileSubject("Scripts/actor.pex")]);

        var newer = Modlist();
        Script(newer, "Scripts/Actor.pex", 1, "F4SE");
        Script(newer, "Scripts/Form.pex", 2, "F4SE");
        Run(newer, "scripts", Old).Findings.ShouldBeEmpty();
    }

    [Fact]
    public void TheCapsWidgetScriptThatBreaksSavingIsAProblemWhereverItSitsAndAFixedOneIsNot()
    {
        var modlist = Modlist();
        Script(modlist, "Scripts/HUDCaps/CapsWidget.pex", 0x55FD25DB, "HUD Caps");
        var found = Run(modlist, "scripts", null).Findings.ShouldHaveSingleItem();
        (found.Level, found.Code, found.Subjects.Single()).ShouldBe((HealthLevel.Problem, "BreaksSaving", new FileSubject("Scripts/HUDCaps/CapsWidget.pex")));

        modlist.Checksums["Scripts/HUDCaps/CapsWidget.pex"] = 5;
        Run(modlist, "scripts", null).Findings.ShouldBeEmpty();
    }

    [Fact]
    public void LoosePrevisAndAnimTextDataAreAWarningForEachModAndArchivedOnesAreFine()
    {
        var modlist = Modlist();
        foreach (var (path, mod) in new[]
        {
            ("Vis/Fallout4.esm/00000025.uvd", "Previs A"), ("Meshes/Precombined/0000E000_1_OC.nif", "Previs A"), ("Meshes/Precombined/0000E001_1_OC.nif", "Previs B"),
            ("Meshes/AnimTextData/a.txt", "Animations"), ("Vis/Fallout4.esm/00000026.uvd", "Packed"), ("Meshes/a.nif", "Packed"),
        })
        {
            modlist.Files[path] = "";
            modlist.Mods[path] = mod;
        }
        modlist.Archived.Add("Vis/Fallout4.esm/00000026.uvd");

        var findings = Run(modlist, "loose", null).Findings;

        findings.ShouldAllBe(f => f.Level == HealthLevel.Warning);
        findings.Select(f => (f.Code, f.Subjects.Single())).ShouldBe([
            ("LoosePrevis", new ModSubject("Previs A")), ("LoosePrevis", new ModSubject("Previs B")), ("LooseAnimTextData", new ModSubject("Animations"))]);
        ((PatcherText)findings[0].Problem).Text.ShouldStartWith("2 previs files from Previs A are loose", Case.Sensitive);
    }

    [Fact]
    public void MaterialAndTextureFaultsAreGroupedByKindAndModNamingTheFilesOrTheMissingTextures()
    {
        var modlist = new Faulty(Modlist(),
        [
            new(AssetProblem.MissingTexture, "Materials/a.bgsm", "Mod", ["textures/x.dds", "textures/y.dds"]),
            new(AssetProblem.MissingTexture, "Materials/b.bgsm", "Mod", ["textures/X.dds"]),
            new(AssetProblem.TextureSize, "Textures/odd.dds", "Mod", ["1023x512"]),
            new(AssetProblem.JsonMaterial, "Materials/j.bgsm", "Other", []),
        ]);

        var result = Run(modlist, "assets", null);

        result.Findings.Select(f => (f.Level, f.Code, f.Subjects.Count)).ShouldBe(
            [(HealthLevel.Warning, "JsonMaterial", 2), (HealthLevel.Info, "MissingTexture", 3), (HealthLevel.Problem, "TextureSize", 2)]);
        ((PatcherText)result.Findings[1].Problem).Text.ShouldBe("2 materials from Mod use textures missing from every mod and loaded archive: textures/x.dds, textures/y.dds.");
        ((PatcherText)result.Findings[2].Problem).Text.ShouldContain("Textures/odd.dds (1023x512)");
    }

    private static TestModlist Modlist() => new(GameRelease.Fallout4, new Fallout4.Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4.Fallout4Release.Fallout4));

    private static void Script(TestModlist modlist, string path, uint checksum, string? mod)
    {
        modlist.Files[path] = "";
        modlist.Checksums[path] = checksum;
        if (mod is not null)
        {
            modlist.Mods[path] = mod;
        }
    }

    private static HealthResult Run(IModlistContext modlist, string check, Version? game)
    {
        var versioned = new Versioned(modlist, game);
        return BuiltPatchers.Open("health", versioned).HealthChecks.Single(c => c.Info.Name == check).RunNamed(new HealthAsk(versioned, new FakeMachine(), new FakeProject()));
    }

    private sealed class Versioned(IModlistContext modlist, Version? game) : ForwardedModlist(modlist)
    {
        public override Version? GameVersion => game;
    }

    private sealed class Faulty(IModlistContext modlist, IReadOnlyList<AssetFault> faults) : ForwardedModlist(modlist)
    {
        public override IReadOnlyList<AssetFault> AssetFaults() => faults;
    }
}
