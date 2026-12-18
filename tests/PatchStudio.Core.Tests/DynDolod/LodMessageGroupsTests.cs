// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.DynDolod;
using Shouldly;

namespace PatchStudio.Core.Tests.DynDolod;

public sealed class LodMessageGroupsTests
{
    private const string Deleted1 = "<Error: Deleted reference Update.esm [REFR:000138AF] (in POINorthernCoast09 [CELL:000092F6] (in Tamriel \"Skyrim\" [WRLD:0000003C] at -8,21))>";
    private const string Deleted2 = "<Error: Deleted reference Dawnguard.esm [REFR:00023C63] (in [CELL:0000713B] (in Tamriel \"Skyrim\" [WRLD:0000003C] at -41,3))>";
    private const string Unresolved = "<Error: Unresolved FormID [0207B5B9] Error in Dawnguard.esm DLC1VampireLordBlocker [ACTI:02014760]>";
    private const string Moved = "<Warning: Moved large reference from [47,-22] to [46,-22] Skyrim.esm [REFR:000C87AB]>";
    private const string Navmesh = "<Warning: <Warning: Navmesh triangle [382] not found in \"[NAVM:00079A5A]\"> Dawnguard.esm [REFR:02013821]>";
    private const string NotLoaded = "<Warning: File not loaded meshes\\dyndolod\\lod\\effects\\fxfirewithembers02_dyndolod_lod.nif: Range check error Skyrim.esm FXfireWithEmbersLight [MSTT:00033DA9]>";

    [Fact]
    public void KindsFromARealRunGroupWithTheirPages()
    {
        var groups = LodMessageGroups.Of([Moved, Deleted1, Navmesh, Unresolved, NotLoaded, Deleted2]);

        groups.Select(g => (g.Kind, g.Words, g.IsError, g.Page?.ToString(), g.Lines.Count)).ShouldBe(
        [
            (LodMessageKind.DeletedReference, "Deleted reference", true, "https://dyndolod.info/Messages/Deleted-Reference", 2),
            (LodMessageKind.UnresolvedFormId, "Unresolved FormID", true, "https://dyndolod.info/Messages/Unresolved-Form-ID", 1),
            (null, "File not loaded", false, "https://dyndolod.info/Messages", 1),
            (LodMessageKind.MovedLargeReference, "Moved large reference", false, "https://dyndolod.info/Messages/Moved-Large-Reference", 1),
            (null, "Navmesh triangle", false, "https://dyndolod.info/Messages", 1),
        ]);
        groups[0].Lines.ShouldBe([Deleted1, Deleted2]);
    }

    [Fact]
    public void ALineThatIsNoMessageStaysAsItIs()
    {
        var group = LodMessageGroups.Of(["odd grass"]).ShouldHaveSingleItem();

        (group.Kind, group.Words, group.IsError, group.Page, group.Lines.Single()).ShouldBe((null, "odd grass", false, null, "odd grass"));
    }
}
