// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Settings;
using Shouldly;

namespace PatchStudio.Tests.Settings;

public sealed class GuiSettingsTests
{
    [Fact]
    public void KeepsWhetherAndWhichProjectToReopenWhoseMeshesToPreviewAndWhetherSyncTurnsItselfOn()
    {
        using var tree = new TempTree();
        var path = tree.Path("PatchStudio/gui.xml");

        var settings = GuiSettings.Load(path);
        settings.ReopenLastProject.ShouldBeTrue();
        settings.LastProject.ShouldBeNull();
        settings.PreviewSex.ShouldBe(MaleFemaleGender.Male);
        settings.AutoSync.ShouldBeTrue();
        settings.AutoSync = false;
        settings.ReopenLastProject = false;
        settings.PreviewSex = MaleFemaleGender.Female;
        settings.MainWindow.ShouldBeNull();
        settings.MainWindow = new WindowSize(1024.5, 700, Maximized: true);
        settings.LastProject = "/projects/Armory.patchstudio";
        settings.Save();

        var loaded = GuiSettings.Load(path);
        loaded.ReopenLastProject.ShouldBeFalse();
        loaded.LastProject.ShouldBe("/projects/Armory.patchstudio");
        loaded.PreviewSex.ShouldBe(MaleFemaleGender.Female);
        loaded.AutoSync.ShouldBeFalse();
        loaded.MainWindow.ShouldBe(new WindowSize(1024.5, 700, Maximized: true));
    }

    [Fact]
    public void KeepsWhetherTheFolderHelpWasSeen()
    {
        using var tree = new TempTree();
        var path = tree.Path("PatchStudio/gui.xml");
        var settings = GuiSettings.Load(path);
        settings.RuleFolderHelpSeen.ShouldBeFalse();

        settings.RuleFolderHelpSeen = true;
        settings.Save();

        GuiSettings.Load(path).RuleFolderHelpSeen.ShouldBeTrue();
    }

    [Fact]
    public void KeepsTheLanguageAndFollowsTheSystemWhenNoneIsChosen()
    {
        using var tree = new TempTree();
        var path = tree.Path("PatchStudio/gui.xml");

        GuiSettings.Load(path).Language.ShouldBeNull();
        var settings = GuiSettings.Load(path);
        settings.Language = "zh-Hant";
        settings.Save();
        GuiSettings.Load(path).Language.ShouldBe("zh-Hant");

        settings.Language = null;
        settings.Save();
        GuiSettings.Load(path).Language.ShouldBeNull();
    }

    [Theory]
    [InlineData("<not xml")]
    [InlineData("""<gui xmlns="urn:patchstudio:gui" version="0"><projects reopenLast="maybe" /></gui>""")]
    [InlineData("""<gui xmlns="urn:patchstudio:gui" version="0"><projects reopenLast="false" /><preview sex="either" /></gui>""")]
    [InlineData("""<gui xmlns="urn:patchstudio:gui" version="0"><projects reopenLast="false" /><window width="0" height="600" maximized="false" /></gui>""")]
    public void AnUnreadableFileHoldsTheDefaults(string contents)
    {
        using var tree = new TempTree();

        var settings = GuiSettings.Load(tree.File("gui.xml", contents));

        settings.ReopenLastProject.ShouldBeTrue();
        settings.LastProject.ShouldBeNull();
        settings.PreviewSex.ShouldBe(MaleFemaleGender.Male);
        settings.MainWindow.ShouldBeNull();
    }
}
