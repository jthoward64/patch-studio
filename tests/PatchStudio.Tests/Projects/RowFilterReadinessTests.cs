// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Projects.Filters;
using Shouldly;

namespace PatchStudio.Tests.Projects;

/// <summary>A filter read from the rows stays ready through changes that leave its values be, so they do not filter again.</summary>
public sealed class RowFilterReadinessTests
{
    [Fact]
    public Task HasNameStaysReadyThroughAKeywordEditAndIsReadAgainOnceANameChanges() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var armory = game.Mod("Armory");
        var plate = armory.Armors.AddNew("Plate");
        plate.Name = "Plate";
        var bare = armory.Armors.AddNew("Bare");
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 2, "the armors listed").ConfigureAwait(true);
        var records = project.Records!;
        var named = FilterFacets.For(StubLookups.With(), SlotNames.For(GameRelease.SkyrimSE), BipedSlotGroups.For(GameRelease.SkyrimSE))[FilterKinds.Named];
        FilterScope Scope() => new(null!, 0, 0, false, [.. records.Rows]);
        await named.Read(Scope()).ConfigureAwait(true);
        named.Ready(Scope()).ShouldBeTrue();

        await project.Act.Execute([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey])]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => records.Rows.Single(r => r.EditorId == "Plate").Edited, "the plate edited").ConfigureAwait(true);
        named.Ready(Scope()).ShouldBeTrue();

        await project.Act.Execute([new AddRule(new Edit(bare.FormKey, new SetName("Bare Robe")))]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => records.Rows.Single(r => r.EditorId == "Bare").Name == "Bare Robe", "the robe named").ConfigureAwait(true);
        named.Ready(Scope()).ShouldBeFalse();
    });
}
