// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Export;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Projects;

public sealed class DerivedLayerTests
{
    [Theory]
    [InlineData(DerivedLayer.MergedLists)]
    [InlineData(DerivedLayer.RestoredFields)]
    public void ADerivedLayerIsSavedAndReadBackAsTheSameKind(DerivedLayer kind)
    {
        using var tree = new TempTree();
        ProjectFolder.Create(tree.Path("P"), new("P", null, [new RulesLayer("d", "Derived", EspWriter.Id) { Settings = new DerivedSettings(kind) }], [new LayerItem("d")]));

        ProjectFolder.Load(tree.Path("P")).Unwrap().Project.Layers.Single().Settings.ShouldBe(new DerivedSettings(kind));
    }

    [Fact]
    public void ARestoredFieldsLayerKeepsOnlyThePicksThatDifferFromTheDefaultAndReadsThemBack()
    {
        using var tree = new TempTree();
        var (music, regions) = (new FieldPick(FormKey.Factory("000B44:DLCCoast.esm"), "Music"), new FieldPick(FormKey.Factory("000025:Fallout4.esm"), "Regions"));
        var picks = FieldPicks.Default.With(music, tagged: true, picked: false).With(regions, tagged: false, picked: true).With(music, tagged: true, picked: false);
        (picks.Picked(music, true), picks.Picked(regions, false), picks.Picked(new(music.Record, "Lighting"), true), picks.Picked(new(music.Record, "Water"), false)).ShouldBe((false, true, true, false));
        FieldPicks.Default.With(music, tagged: true, picked: true).ShouldBe(FieldPicks.Default);

        ProjectFolder.Create(tree.Path("P"), new("P", null, [new RulesLayer("d", "Restored Fields", EspWriter.Id) { Settings = new DerivedSettings(DerivedLayer.RestoredFields) { Picks = picks } }], [new LayerItem("d")]));

        var read = (DerivedSettings)ProjectFolder.Load(tree.Path("P")).Unwrap().Project.Layers.Single().Settings!;
        (read.Picks, read.Picks.On.Single(), read.Picks.Off.Single()).ShouldBe((picks, regions, music));
    }
}
