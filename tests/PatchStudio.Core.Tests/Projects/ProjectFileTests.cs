// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Projects;

public sealed class ProjectFileTests
{
    [Fact]
    public void RoundTrips()
    {
        using var tree = new TempTree();
        var path = tree.Path("Armor" + ProjectFile.Extension);
        var project = new Project(Guid.NewGuid());

        ProjectFile.Save(path, project);

        ProjectFile.Load(path).ShouldBe(new LoadedProject(project, ReadOnly: false));
    }

    [Fact]
    public void NewerFilesAreReadOnly()
    {
        using var tree = new TempTree();
        var id = Guid.NewGuid();
        var path = tree.File("new.patchstudio", $"""<project xmlns="urn:patchstudio:project" version="9"><modlist id="{id}"/><future/></project>""");

        var loaded = ProjectFile.Load(path);

        loaded.ShouldBe(new LoadedProject(new Project(id), ReadOnly: true));
        Should.Throw<InvalidOperationException>(() => ProjectFile.Save(path, loaded.Project));
    }

    [Theory]
    [InlineData("""<project xmlns="urn:patchstudio:project" version="1"><modlist id="not-a-guid"/></project>""")]
    [InlineData("""<project xmlns="urn:patchstudio:project" version="1"/>""")]
    [InlineData("""<modlists xmlns="urn:patchstudio:modlists" version="1"/>""")]
    public void RejectsWhatIsNotAProject(string xml)
    {
        using var tree = new TempTree();

        Should.Throw<InvalidDataException>(() => ProjectFile.Load(tree.File("bad.patchstudio", xml)));
    }
}
