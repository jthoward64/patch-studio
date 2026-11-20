// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Shouldly;

namespace PatchStudio.Tests.Projects;

public sealed class ProjectOpeningTests
{
    [Fact]
    public Task AFailureFillingTheViewsIsShownAndTheProjectStillOpens() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("PlateCuirass");
        using var project = ProjectSetup.Open(game.Write(), patchers: [new UnreadableProblemsPatcher()]);

        var session = await project.Opened.ConfigureAwait(true);

        session.ShouldNotBeNull();
        project.Session.ShouldBeSameAs(session);
        project.Problems.ShouldHaveSingleItem().Text.ShouldContain(UnreadableProblemsPatcher.Failure);
        project.Records!.Kinds.ShouldContain(k => k.Name == "Armor");
        await Ui.Until(() => project.Records.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
    });
}
