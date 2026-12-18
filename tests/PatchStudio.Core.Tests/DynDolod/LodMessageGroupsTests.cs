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
            (LodMessageKind.DeletedReference, "Deleted Reference", true, "https://dyndolod.info/Messages/Deleted-Reference", 2),
            (LodMessageKind.UnresolvedFormId, "Unresolved Form ID", true, "https://dyndolod.info/Messages/Unresolved-Form-ID", 1),
            (null, "File not loaded", false, "https://dyndolod.info/Messages", 1),
            (LodMessageKind.MovedLargeReference, "Moved Large Reference", false, "https://dyndolod.info/Messages/Moved-Large-Reference", 1),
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

    // one line a kind, from the programs' own format strings
    public static TheoryData<LodMessageKind, string> Samples => new()
    {
        { LodMessageKind.BaseRecordNotStatic, "<Warning: Base record type not STAT or MSTT for large reference Skyrim.esm [REFR:000C87AB]>" },
        { LodMessageKind.BillboardMissingTexture, "<Warning: Billboard for model meshes\\landscape\\trees\\treepineforest01.nif does not contain texture textures\\landscape\\trees\\pinebark.dds>" },
        { LodMessageKind.BillboardDifferentCrc, "<Warning: Billboard for model meshes\\landscape\\trees\\treepineforest01.nif has different CRC32 for textures\\terrain\\lodgen\\skyrim.esm\\treepineforest01_0001a2b3.dds>" },
        { LodMessageKind.CanNotCopyResource, "<Error: Can not copy resource meshes\\rock.nif to C:\\out\\meshes\\rock.nif: Access is denied>" },
        { LodMessageKind.CanNotResolveCell, "<Error: Can not resolve cell for Mod.esp [REFR:01000800]>" },
        { LodMessageKind.DeletedReference, "<Error: Deleted reference Update.esm [REFR:000138AF] (in POINorthernCoast09 [CELL:000092F6])>" },
        { LodMessageKind.DuplicateCell, "<Warning: Duplicate Cell at 12,-4 in Mod.esp [CELL:01000801] and Other.esp [CELL:02000801]>" },
        { LodMessageKind.DuplicateEditorId, "<Error: Duplicate editor ID TreeLOD01 in DynDOLOD.esp [STAT:05000800] and [STAT:05000801]>" },
        { LodMessageKind.DuplicateFormId, "<Error: Duplicate FormID [01000800] in Mod.esp>" },
        { LodMessageKind.DuplicateReference, "<Warning: Duplicate reference ignored for LOD. Mod.esp [REFR:01000800] adds same model at same position, rotation and scale as Skyrim.esm [REFR:000C87AB]>" },
        { LodMessageKind.BadFileName, "<Warning: Filename textures\\rock_normal.dds does not adhere to file naming conventions. Used by meshes\\rock.nif>" },
        { LodMessageKind.MeshNotFound, "<Warning: File not found meshes\\clutter\\rock01.nif. Used by Mod.esp RockStatic [STAT:01000800]>" },
        { LodMessageKind.ScriptNotFound, "<Warning: File not found scripts\\modquestscript.pex. Used by Mod.esp ModQuest [QUST:01000800]>" },
        { LodMessageKind.TextureNotFound, "<Warning: File not found textures\\clutter\\rock01.dds. Used by meshes\\clutter\\rock01.nif>" },
        { LodMessageKind.FoundWithout, "<Warning: Found Mod - Optional.esp without Mod.esp. Activate or remove both>" },
        { LodMessageKind.DisabledLargeReference, "<Warning: Initially disabled large reference in Mod.esp [REFR:01000800]>" },
        { LodMessageKind.HitmeFormId, "<Error: Warning: internal file FormID is a HITME: 05 (Mod.esp) [REFR:05000800]>" },
        { LodMessageKind.InvalidScript, "<Error: Invalid script scripts\\modquestscript.pex>" },
        { LodMessageKind.LargeReferenceNotInMaster, "<Warning: Large reference added by Mod.esp not defined in master plugin Patch.esp>" },
        { LodMessageKind.LargeReferencesInNonMaster, "<Warning: Large references found in non master plugin Mod.esp>" },
        { LodMessageKind.LargeReferenceBugs, "<Warning: [Tamriel] Large reference bugs in cell [12,-4] Mod.esp [REFR:01000800]>" },
        { LodMessageKind.BillboardNotFound, "<Warning: LOD billboard not found textures\\terrain\\lodgen\\mod.esp\\tree_01000800.dds from Mod.esp for Tree [TREE:01000800]>" },
        { LodMessageKind.BillboardNotFound, "<Error: LOD billboard(s) not found.>" },
        { LodMessageKind.ControllerBlock, "<Warning: LOD model contains Controller block: meshes\\lod\\windmill_lod.nif>" },
        { LodMessageKind.SameCrcAsFull, "<Warning: LOD model meshes\\lod\\rock_lod.nif has same CRC32 1A2B3C4D as full model meshes\\rock.nif>" },
        { LodMessageKind.NotInLodFolder, "<Warning: LOD model not in 'LOD' folder: meshes\\mod\\rock_lod.nif>" },
        { LodMessageKind.LodGenFailed, "<Error: LODGenx64.exe failed to generate object LOD for Tamriel. Check the file LODGen_SSE_Tamriel_log.txt>" },
        { LodMessageKind.BillboardAtlasFull, "<Error: Not enough space to fit all tree LOD billboards onto a 4096 x 4096 atlas.>" },
        { LodMessageKind.MovedLargeReference, "<Warning: Moved large reference from [47,-22] to [46,-22] Skyrim.esm [REFR:000C87AB]>" },
        { LodMessageKind.NoEditorId, "<Error: No editor ID DynDOLOD.esp [STAT:05000800]>" },
        { LodMessageKind.OverwrittenLargeReference, "<Warning: Overwritten large reference in Mod.esp [REFR:000C87AB]>" },
        { LodMessageKind.ParallaxFlag, "<Warning: Parallax shader flag set on non-parallax shader type in meshes\\rock.nif Rock:0>" },
        { LodMessageKind.PathNotAllowed, "<Error: Path not allowed C:\\Program Files\\DynDOLOD>" },
        { LodMessageKind.InvalidPluginName, "<Error: Plugin filename \"Skyrim\" is invalid. File: Mod_SWAP.ini Line 3: 0x123456~Skyrim|0x654321~Skyrim.esm>" },
        { LodMessageKind.WildEditCell, "<Warning: Potentially wild edit cell Mod.esp [CELL:01000800] at 120,-80>" },
        { LodMessageKind.WildEditReference, "<Warning: Potentially wild edit reference with z = 0.0 Mod.esp [REFR:01000800]>" },
        { LodMessageKind.PropertyNotFound, "<Warning: Property not found TargetRef in ModQuestScript Mod.esp ModQuest [QUST:01000800]>" },
        { LodMessageKind.ZeroRadius, "<Warning: Radius 0.0 in meshes\\rock.nif Rock:0>" },
        { LodMessageKind.RecordOverridden, "<Error: Warning: Record [STAT:01000800] in file Mod.esp is being overridden by record [ACTI:01000800] in file Patch.esp.>" },
        { LodMessageKind.WrongCell, "<Warning: Reference attached to wrong cell. Should be [12,-4] Mod.esp [REFR:01000800]>" },
        { LodMessageKind.RootBlock, "<Warning: Root block is NiNode in meshes\\rock.nif>" },
        { LodMessageKind.SettingEditorId, "<Error: Setting EditorID to DynDOLOD_Ref failed for Mod.esp [REFR:01000800]>" },
        { LodMessageKind.TerrainLodIncorrect, "<Error: Terrain LOD incorrect for Tamriel found>" },
        { LodMessageKind.TexGenOutput, "<Warning: No TexGen output detected.>" },
        { LodMessageKind.TextureResolution, "<Warning: Texture resolution 300x300 not a power of 2 textures\\rock.dds>" },
        { LodMessageKind.TexturesDoNotMatch, "<Warning: Textures do not match for \"meshes\\lod\\rock_lod.nif\": rock.dds in meshes\\rock.nif -> rocklod.dds in meshes\\lod\\rock_lod.nif for Rock>" },
        { LodMessageKind.UnresolvedFormId, "<Error: Unresolved FormID [0207B5B9] Error in Dawnguard.esm DLC1VampireLordBlocker [ACTI:02014760]>" },
        { LodMessageKind.UnusedData, "<Warning: Unused data in: Mod.esp [STAT:01000800]>" },
        { LodMessageKind.WorldspaceBounds, "<Warning: Worldspace bounds SW [-200,-200] to NE [200,200] larger than 256 cells (400).>" },
        { LodMessageKind.WorldspaceRenamed, "<Error: Worldspace Editor ID changed from Tamriel to Skyrim>" },
        { LodMessageKind.WorldspaceInjected, "<Warning: Patch.esp [WRLD:01000800] was injected into Mod.esp>" },
        { LodMessageKind.WrongBillboardPath, "<Warning: Wrong billboard path textures\\terrain\\lodgen\\tree.dds, should be textures\\terrain\\lodgen\\skyrim.esm\\tree.dds>" },
    };

    [Theory]
    [MemberData(nameof(Samples))]
    public void EveryKindIsKnownByItsOwnWords(LodMessageKind kind, string line)
    {
        var group = LodMessageGroups.Of([line]).ShouldHaveSingleItem();

        var info = LodMessageKinds.All.Single(k => k.Kind == kind);
        (group.Kind, group.Words, group.Page).ShouldBe((kind, info.Title, info.Page));
    }

    [Fact]
    public void EveryKindHasOneRowAndItsOwnPage()
    {
        LodMessageKinds.All.Select(k => k.Kind).Order().ShouldBe(Enum.GetValues<LodMessageKind>().Order());
        LodMessageKinds.All.Select(k => k.Page).Distinct().Count().ShouldBe(LodMessageKinds.All.Count);
        LodMessageKinds.All.ShouldAllBe(k => k.Page.AbsoluteUri.StartsWith("https://dyndolod.info/Messages/", StringComparison.Ordinal));
    }

    [Fact]
    public void AFileNotFoundOfNoKnownTypeStaysUnknown()
    {
        var group = LodMessageGroups.Of(["<Warning: File not found interface\\mod.swf>"]).ShouldHaveSingleItem();

        (group.Kind, group.Words, group.Page).ShouldBe((null, "File not found", LodMessageKinds.Index));
    }
}
