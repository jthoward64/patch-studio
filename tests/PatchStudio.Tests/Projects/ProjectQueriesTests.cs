// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Assets;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.ViewModels.Projects;
using Shouldly;

namespace PatchStudio.Tests.Projects;

public sealed class ProjectQueriesTests
{
    [Fact]
    public async Task AMeshDrawnAgainGivesTheSamePartsAsBeforeWithoutReadingItAgain()
    {
        using var game = new SkyrimMo2();
        var modlist = game.Write();
        var session = await Task.Run(() => new ProjectSession(GameData.Load(modlist.Open().Source), new Project(modlist.Id, []), []), TestContext.Current.CancellationToken);
        var queries = new ProjectQueries(Task.FromResult(session));
        var file = new ModelFile(ModelPart.Model, "armor/missing.nif");

        var first = await queries.DrawAsync(file);
        var again = await queries.DrawAsync(file with { });

        first.ShouldBeEmpty();
        again.ShouldBeSameAs(first);
    }
}
