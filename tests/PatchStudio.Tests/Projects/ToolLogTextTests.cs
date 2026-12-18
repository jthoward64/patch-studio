// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Resources;
using PatchStudio.Tools;
using Shouldly;

namespace PatchStudio.Tests.Projects;

public sealed class ToolLogTextTests
{
    private static readonly (string, ToolFolder)[] Folders = [(@"Z:\run\app", ToolFolder.Program), (@"Z:\run\app\TexGen_Output", ToolFolder.Output), ("/run/data", ToolFolder.Data)];

    [Theory]
    [InlineData(@"Creating Z:\run\app\TexGen_Output\textures\rock.dds", "Creating {output}\\textures\\rock.dds")]
    [InlineData(@"Using z:/RUN/APP/ini and Z:\run\app", "Using {program}/ini and {program}")]
    [InlineData("Reading /run/data/meshes and /run/dataextra/meshes", "Reading {data}/meshes and /run/dataextra/meshes")]
    [InlineData(@"<Error: Path not allowed Z:\run\app\>", "<Error: Path not allowed {program}\\>")]
    public void EachFolderGoesByItsShortNameTheInnermostFirstAndOnlyWhereItsNameEnds(string line, string shown) =>
        ToolLogText.Short(line, Folders).ShouldBe(shown
            .Replace("{output}", Strings.ToolFolderOutput, StringComparison.Ordinal)
            .Replace("{program}", Strings.ToolFolderProgram, StringComparison.Ordinal)
            .Replace("{data}", Strings.ToolFolderData, StringComparison.Ordinal));

    [Fact]
    public void TheLegendTellsEachShortNameWithItsFolderInTheOrderOfTheirKinds() =>
        ToolLogText.Legend(Folders).ShouldBe(
            $"{Strings.ToolFolderData}  /run/data\n{Strings.ToolFolderProgram}  Z:\\run\\app\n{Strings.ToolFolderOutput}  Z:\\run\\app\\TexGen_Output");
}
