// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Settings;
using Shouldly;

namespace PatchStudio.Tests.Settings;

public sealed class GuiSettingsTests
{
    [Fact]
    public void KeepsWhetherAndWhichProjectToReopenAndWhoseMeshesToPreview()
    {
        using var tree = new TempTree();
        var path = tree.Path("PatchStudio/gui.xml");

        var settings = GuiSettings.Load(path);
        settings.ReopenLastProject.ShouldBeTrue();
        settings.LastProject.ShouldBeNull();
        settings.PreviewSex.ShouldBe(MaleFemaleGender.Male);
        settings.ReopenLastProject = false;
        settings.PreviewSex = MaleFemaleGender.Female;
        settings.LastProject = "/projects/Armory.patchstudio";
        settings.Save();

        var loaded = GuiSettings.Load(path);
        loaded.ReopenLastProject.ShouldBeFalse();
        loaded.LastProject.ShouldBe("/projects/Armory.patchstudio");
        loaded.PreviewSex.ShouldBe(MaleFemaleGender.Female);
    }

    [Theory]
    [InlineData("<not xml")]
    [InlineData("""<gui xmlns="urn:patchstudio:gui" version="1"><projects reopenLast="maybe" /></gui>""")]
    [InlineData("""<gui xmlns="urn:patchstudio:gui" version="1"><projects reopenLast="false" /><preview sex="either" /></gui>""")]
    public void AnUnreadableFileHoldsTheDefaults(string contents)
    {
        using var tree = new TempTree();

        var settings = GuiSettings.Load(tree.File("gui.xml", contents));

        settings.ReopenLastProject.ShouldBeTrue();
        settings.LastProject.ShouldBeNull();
        settings.PreviewSex.ShouldBe(MaleFemaleGender.Male);
    }
}
