// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Settings;
using Shouldly;

namespace PatchStudio.Tests.Settings;

public sealed class GuiSettingsTests
{
    [Fact]
    public void ReopensTheLastProjectUntilTurnedOffAndKeepsWhichItWas()
    {
        using var tree = new TempTree();
        var path = tree.Path("PatchStudio/gui.xml");

        var settings = GuiSettings.Load(path);
        settings.ReopenLastProject.ShouldBeTrue();
        settings.LastProject.ShouldBeNull();
        settings.ReopenLastProject = false;
        settings.LastProject = "/projects/Armory.patchstudio";
        settings.Save();

        var loaded = GuiSettings.Load(path);
        loaded.ReopenLastProject.ShouldBeFalse();
        loaded.LastProject.ShouldBe("/projects/Armory.patchstudio");
    }

    [Theory]
    [InlineData("<not xml")]
    [InlineData("""<gui xmlns="urn:patchstudio:gui" version="1"><projects reopenLast="maybe" /></gui>""")]
    public void AnUnreadableFileHoldsTheDefaults(string contents)
    {
        using var tree = new TempTree();

        var settings = GuiSettings.Load(tree.File("gui.xml", contents));

        settings.ReopenLastProject.ShouldBeTrue();
        settings.LastProject.ShouldBeNull();
    }
}
