// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.MeshShape;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Health;
using PatchStudio.Contract.Projects;
using PatchStudio.Core.Health;
using PatchStudio.Core.MeshShape;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests.MeshShape;

/// <summary>Armor the naked body shows through, on vendored bodies: leggings made for one of them, worn on it and on another.</summary>
public sealed class PoorFitTests
{
    [Fact]
    public void LeggingsMadeForOneBodyFitAnotherPoorlyAndOutfitsDrawingTheirOwnSkinAreLeftOut()
    {
        using var other = new TempTree();
        var (session, armors) = Fallout4Wearers.Open(other, "fusiongirl", "zex");
        Among(session, MaleFemaleGender.Female).ShouldBe([armors[2]]);
        Among(session, MaleFemaleGender.Male).ShouldBeEmpty();
        Share(session, armors[0]).ShouldBeNull();
        Share(session, armors[2]).ShouldNotBeNull().ShouldBeInRange(.1, .2);

        using var own = new TempTree();
        var (made, same) = Fallout4Wearers.Open(own, "cbbe", "zex");
        Among(made, MaleFemaleGender.Female).ShouldBeEmpty();
        Share(made, same[2]).ShouldBe(0);
    }

    [Fact]
    public void HealthReadsEachArmorWithItsMeshesAndTheResultIsOutOfDateOnceTheProjectEditsAnArmor()
    {
        using var tree = new TempTree();
        var (session, armors) = Fallout4Wearers.Open(tree, "fusiongirl", "zex");
        IReadOnlyList<PoorFitArmor>? found = null;
        var check = new FakeCheck("fit", live: false, ask =>
        {
            found = ask.Project.PoorFit();
            return HealthResult.Ok("read");
        });
        var machine = new FakeMachine();
        var state = HealthState.Of(PatcherSessions.Open([new FakePatcher("p", [], checks: [check])], session.Modlist))
            .Run("p:fit", thorough: true, session.Modlist, new SessionProjectView(session), machine);

        var leggings = found.ShouldNotBeNull().ShouldHaveSingleItem();
        (leggings.Armor, leggings.Sex, leggings.Meshes.Single()).ShouldBe((armors[2], MaleFemaleGender.Female, $"Meshes/test/{Fallout4Wearers.Meshes[2]}"));
        (leggings.Mod, leggings.Shared.Count).ShouldBe(("Data", 0));
        state.Checks.Single().Outdated(session.Modlist, new SessionProjectView(session), machine).ShouldBeFalse();

        session.Do([new AddRule(new Edit(armors[0], new SetField(RecordField.Weight, 3)))]);
        state.Checks.Single().Outdated(session.Modlist, new SessionProjectView(session), machine).ShouldBeTrue();
    }

    [Fact]
    public void ArmorOnTheHeadAloneIsLeftOut()
    {
        using var tree = new TempTree();
        var (session, armors) = Fallout4Wearers.Open(tree, "fusiongirl", "zex",
            new Fallout4WearerOptions { Alter = (a, _) => a.BipedBodyTemplate!.FirstPersonFlags = (BipedObjectFlag)BipedSlotFlags.Of([30, 46]) });

        Among(session, MaleFemaleGender.Female).ShouldBeEmpty();
        Share(session, armors[2]).ShouldBeNull();
    }

    [Fact]
    public void ItsRaysAreNotShownAmongThosePatchersCast()
    {
        using var tree = new TempTree();
        var (session, armors) = Fallout4Wearers.Open(tree, "fusiongirl", "zex");
        var leggings = ListedRecord.Of(session, armors[2]);
        Share(session, armors[2]).ShouldNotBeNull();

        ((SessionMeshShape)session.Modlist.MeshShape!).Results(leggings, MaleFemaleGender.Female).ShouldContain(r => r.Check.Origin is SeenSkin);
        MeshShapeDebug.Results(session, leggings, MaleFemaleGender.Female).ShouldNotContain(r => r.Check.Origin is SeenSkin);
    }

    private static IReadOnlySet<Mutagen.Bethesda.Plugins.FormKey> Among(ProjectSession session, MaleFemaleGender sex)
    {
        var armor = session.Records.Kind("Armor");
        return PoorFit.Among(session, armor, session.Records.Catalog(armor).Records, sex, TestContext.Current.CancellationToken);
    }

    private static double? Share(ProjectSession session, Mutagen.Bethesda.Plugins.FormKey armor) =>
        PoorFit.Share(session, session.Modlist.MeshShape!, ListedRecord.Of(session, armor), MaleFemaleGender.Female);
}
