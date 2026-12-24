// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patchers;
using PatchStudio.Core.Settings;
using Shouldly;

namespace PatchStudio.Core.Tests.Settings;

public sealed class CoreSettingsTests
{
    [Fact]
    public void KeepsDisabledPatchersAndDefaultsToAllOn()
    {
        using var tree = new TempTree();
        var path = tree.Path("PatchStudio/settings.xml");

        var settings = CoreSettings.Load(path);
        settings.DisabledPatchers.ShouldBeEmpty();
        settings.DisabledPatchers.Add("okt");
        settings.DisabledPatchers.Add("kid");
        settings.Save();

        CoreSettings.Load(path).DisabledPatchers.ShouldBe(["kid", "okt"], ignoreOrder: true);
        File.ReadAllText(path).ShouldContain("""<disabled id="kid" />""");
    }

    [Fact]
    public void KeepsQuietPatchersMeshShapeAndMissingModsAndDefaultsToSuggestingWithoutEither()
    {
        using var tree = new TempTree();
        var path = tree.Path("settings.xml");

        var settings = CoreSettings.Load(path);
        settings.QuietPatchers.ShouldBeEmpty();
        settings.MeshShape.ShouldBeFalse();
        settings.OffersMissing.ShouldBeFalse();
        settings.QuietPatchers.Add("okt");
        settings.DisabledPatchers.Add("kid");
        (settings.MeshShape, settings.OffersMissing) = (true, true);
        settings.Save();

        var loaded = CoreSettings.Load(path);
        loaded.QuietPatchers.ShouldBe(["okt"]);
        loaded.DisabledPatchers.ShouldBe(["kid"]);
        loaded.MeshShape.ShouldBeTrue();
        loaded.OffersMissing.ShouldBeTrue();
        loaded.SessionOptions().OffersMissing.ShouldBeTrue();

        (loaded.MeshShape, loaded.OffersMissing) = (false, false);
        loaded.Save();
        CoreSettings.Load(path).MeshShape.ShouldBeFalse();
        CoreSettings.Load(path).OffersMissing.ShouldBeFalse();
    }

    [Fact]
    public void SessionOptionsStayAsTheSettingsWereWhenTaken()
    {
        using var tree = new TempTree();
        var settings = CoreSettings.Load(tree.Path("settings.xml"));
        settings.QuietPatchers.Add("okt");
        settings.MeshShape = true;

        var options = settings.SessionOptions();
        settings.QuietPatchers.Add("kid");
        settings.MeshShape = false;

        options.MeshShape.ShouldBeTrue();
        options.QuietPatchers.ShouldBe(["okt"]);
    }

    [Theory]
    [InlineData("<not xml")]
    [InlineData("""<settings xmlns="urn:patchstudio:settings" version="0"><patchers><quiet id="okt" /><quiet id="okt" /></patchers></settings>""")]
    [InlineData("""<settings xmlns="urn:patchstudio:settings" version="0"><meshShape /></settings>""")]
    [InlineData("""<patchers version="0"><disabled id="okt" /></patchers>""")]
    [InlineData("""<settings xmlns="urn:patchstudio:settings" version="0"><patchers><disabled id="okt" /><disabled id="okt" /></patchers></settings>""")]
    [InlineData("""<settings xmlns="urn:patchstudio:settings"><patchers><disabled id="okt" /></patchers></settings>""")]
    public void AnUnreadableFileHoldsTheDefaultsAndIsKeptBesideWhatIsSavedInItsPlace(string contents)
    {
        using var tree = new TempTree();
        var path = tree.File("settings.xml", contents);

        var settings = CoreSettings.Load(path);
        settings.DisabledPatchers.ShouldBeEmpty();
        settings.DisabledPatchers.Add("kid");
        settings.Unread.ShouldBe(new UnreadSettings(path, path + ".bad"));
        File.Exists(path + ".bad").ShouldBeFalse();
        settings.Save();
        settings.Save();

        CoreSettings.Load(path).DisabledPatchers.ShouldBe(["kid"]);
        CoreSettings.Load(path).Unread.ShouldBeNull();
        File.ReadAllText(path + ".bad").ShouldBe(contents);
        Directory.GetFiles(tree.Root).Length.ShouldBe(2);

        File.WriteAllText(path, "broken again");
        CoreSettings.Load(path).Save();
        File.ReadAllText(path + ".bad").ShouldBe(contents);
        File.ReadAllText(path + ".bad2").ShouldBe("broken again");
    }

    [Fact]
    public void AMissingFileIsNotOneThatCouldNotBeRead()
    {
        using var tree = new TempTree();

        CoreSettings.Load(tree.Path("settings.xml")).Unread.ShouldBeNull();
    }

    [Fact]
    public void AFileFromANewerVersionIsReadButNotSavedOver()
    {
        using var tree = new TempTree();
        const string Newer = """<settings xmlns="urn:patchstudio:settings" version="99"><patchers><disabled id="okt" /></patchers><future /></settings>""";
        var path = tree.File("settings.xml", Newer);

        var settings = CoreSettings.Load(path);
        settings.DisabledPatchers.ShouldBe(["okt"]);
        settings.DisabledPatchers.Add("kid");
        settings.Save();

        File.ReadAllText(path).ShouldBe(Newer);
    }

    [Fact]
    public void EnabledPatchersLeavesOutTheDisabledOnes()
    {
        using var tree = new TempTree();
        var settings = CoreSettings.Load(tree.Path("settings.xml"));
        settings.DisabledPatchers.Add("okt");
        var loaded = new PatcherLoadResult(
            [new LoadedPatcher(new FakePatcher("okt", []), "okt"), new LoadedPatcher(new FakePatcher("kid", []), "kid")], []);

        settings.EnabledPatchers(loaded).Select(p => p.Patcher.Manifest.Id).ShouldBe(["kid"]);
    }

    [Fact]
    public void TheChosenProgramsAreKept()
    {
        using var tree = new TempTree();
        var settings = CoreSettings.Load(tree.Path("settings.xml"));
        settings.DynDolod.ShouldBeNull();
        settings.Programs.ShouldBeEmpty();
        settings.Programs = [new("xEdit", "/tools/SSEEdit.exe", "-D:\"{data}\""), new("Script", "/tools/run.sh", "")];
        (settings.DynDolod, settings.XLodGen, settings.FasterNgio, settings.LipGenerator, settings.XVaSynth) = ("/tools/DynDOLODx64.exe", "/tools/xLODGenx64.exe", "/tools/FasterNGIO", "/tools/LipGenerator.exe", "/tools/xVASynth.exe");
        var (one, two) = (Guid.NewGuid(), Guid.NewGuid());
        (settings.SynthesisConfigs[one], settings.SynthesisConfigs[two]) = ("/one/PipelineSettings.json", "/two/PipelineSettings.json");
        settings.Save();

        var kept = CoreSettings.Load(tree.Path("settings.xml"));
        (kept.DynDolod, kept.XLodGen, kept.FasterNgio, kept.LipGenerator, kept.XVaSynth).ShouldBe(("/tools/DynDOLODx64.exe", "/tools/xLODGenx64.exe", "/tools/FasterNGIO", "/tools/LipGenerator.exe", "/tools/xVASynth.exe"));
        kept.Programs.ShouldBe(settings.Programs);
        kept.SynthesisConfigs.ShouldBe(settings.SynthesisConfigs, ignoreOrder: true);
    }
}
