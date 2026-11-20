// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.ComponentModel;
using Mutagen.Bethesda;
using Shouldly;

namespace PatchStudio.Tests.Projects;

public sealed class ProjectOpeningTests
{
    private const string Failure = "the record types cannot be offered";

    [Fact]
    public Task AFailureFillingTheViewsIsShownAndTheProjectStillOpens() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("PlateCuirass");
        using var project = ProjectSetup.Open(game.Write());
        static void Offered(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ViewModels.Projects.RecordListViewModel.Kinds))
            {
                throw new InvalidOperationException(Failure);
            }
        }
        project.Records!.PropertyChanged += Offered;

        var session = await project.Opened.ConfigureAwait(true);
        project.Records.PropertyChanged -= Offered;

        session.ShouldNotBeNull();
        project.Session.ShouldBeSameAs(session);
        project.Problems.ShouldHaveSingleItem().Text.ShouldContain(Failure);
        await Ui.Until(() => project.Records.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
    });
}
