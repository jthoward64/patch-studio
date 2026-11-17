// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.GameSetup;
using Shouldly;

namespace PatchStudio.Core.Tests.GameSetup;

public sealed class ModMetadataTests
{
    [Fact]
    public void ReadsMetaIni()
    {
        using var tree = new TempTree();
        tree.File("Mod/meta.ini", """
            [General]
            modid=46311
            version=5.6.1.0
            newestVersion=5.7.0.0
            installationFile=HIMBO-46311-5-6-1.7z
            repository=Nexus
            comments=keep
            notes="<p>body</p>"
            url=
            hasCustomURL=false

            [installedFiles]
            1\modid=46311
            1\fileid=632021
            size=1
            """);

        ModMetadata.Read("HIMBO", tree.Path("Mod")).ShouldBe(new ModMetadata("HIMBO")
        {
            NexusId = 46311,
            NexusFileId = 632021,
            Version = "5.6.1.0",
            NewestVersion = "5.7.0.0",
            InstallationFile = "HIMBO-46311-5-6-1.7z",
            Repository = "Nexus",
            Comments = "keep",
            Notes = "<p>body</p>",
        });
    }

    [Fact]
    public void MissingMetaIniIsNameOnly()
    {
        using var tree = new TempTree();
        ModMetadata.Read("Plain", tree.Dir("Mod")).ShouldBe(new ModMetadata("Plain"));
    }

    [Fact]
    public void CustomUrlOnlyWhenFlagged()
    {
        using var tree = new TempTree();
        tree.File("A/meta.ini", "[General]\nurl=https://example.org/a\nhasCustomURL=true\n");
        tree.File("B/meta.ini", "[General]\nurl=https://example.org/b\nhasCustomURL=false\n");

        ModMetadata.Read("A", tree.Path("A")).CustomUrl.ShouldBe(new Uri("https://example.org/a"));
        ModMetadata.Read("B", tree.Path("B")).CustomUrl.ShouldBeNull();
    }

    [Fact]
    public void UrlPrefersCustomThenNexus()
    {
        new ModMetadata("A") { CustomUrl = new Uri("https://example.org/a"), NexusId = 1 }
            .Url("skyrimspecialedition").ShouldBe(new Uri("https://example.org/a"));
        new ModMetadata("B") { NexusId = 46311 }
            .Url("skyrimspecialedition").ShouldBe(new Uri("https://www.nexusmods.com/skyrimspecialedition/mods/46311"));
        new ModMetadata("C").Url("fallout4").ShouldBeNull();
    }
}
