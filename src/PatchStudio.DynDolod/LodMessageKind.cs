// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.DynDolod;

/// <summary>A kind of message TexGen or DynDOLOD writes, which DynDOLOD's site explains on a page of its own.</summary>
public enum LodMessageKind
{
    /// <summary>Filename Does Not Adhere To File Naming Conventions.</summary>
    BadFileName,

    /// <summary>Base Record Type Not STAT or MSTT For Large Reference.</summary>
    BaseRecordNotStatic,

    /// <summary>Max Tree LOD Billboard Count Of 256 On Atlas Exceeded.</summary>
    BillboardAtlasFull,

    /// <summary>Billboard For Model Has Different CRC32.</summary>
    BillboardDifferentCrc,

    /// <summary>Billboard For Model Does Not Contain Texture.</summary>
    BillboardMissingTexture,

    /// <summary>LOD Billboard Not Found.</summary>
    BillboardNotFound,

    /// <summary>Can Not Copy Resource.</summary>
    CanNotCopyResource,

    /// <summary>Can Not Resolve Cell.</summary>
    CanNotResolveCell,

    /// <summary>LOD Model Contains Controller Block.</summary>
    ControllerBlock,

    /// <summary>Deleted Reference.</summary>
    DeletedReference,

    /// <summary>Initially Disabled Large Reference.</summary>
    DisabledLargeReference,

    /// <summary>Duplicate Cell.</summary>
    DuplicateCell,

    /// <summary>Duplicate Editor ID.</summary>
    DuplicateEditorId,

    /// <summary>Duplicate Form ID.</summary>
    DuplicateFormId,

    /// <summary>Duplicate Reference.</summary>
    DuplicateReference,

    /// <summary>Found esm, esp or esl.</summary>
    FoundWithout,

    /// <summary>Internal File FormID Is A HITME.</summary>
    HitmeFormId,

    /// <summary>Plugin Filename Is Invalid.</summary>
    InvalidPluginName,

    /// <summary>Invalid Script.</summary>
    InvalidScript,

    /// <summary>Large Reference Bugs.</summary>
    LargeReferenceBugs,

    /// <summary>Large Reference Added By Not Defined In Master Plugin.</summary>
    LargeReferenceNotInMaster,

    /// <summary>Large References Found In Non Master Plugin.</summary>
    LargeReferencesInNonMaster,

    /// <summary>LODGen Failed To Generate Object LOD.</summary>
    LodGenFailed,

    /// <summary>File Not Found Meshes.</summary>
    MeshNotFound,

    /// <summary>Moved Large Reference.</summary>
    MovedLargeReference,

    /// <summary>No Editor ID.</summary>
    NoEditorId,

    /// <summary>LOD Model Not In 'LOD' Folder.</summary>
    NotInLodFolder,

    /// <summary>Overwritten Large Reference.</summary>
    OverwrittenLargeReference,

    /// <summary>Parallax Shader Flag.</summary>
    ParallaxFlag,

    /// <summary>Path Not Allowed.</summary>
    PathNotAllowed,

    /// <summary>Property Not Found In Scripts.</summary>
    PropertyNotFound,

    /// <summary>Record Is Being Overridden.</summary>
    RecordOverridden,

    /// <summary>Root Block.</summary>
    RootBlock,

    /// <summary>LOD Model Has Same CRC32 As Full Model.</summary>
    SameCrcAsFull,

    /// <summary>File Not Found Scripts.</summary>
    ScriptNotFound,

    /// <summary>Setting EditorID.</summary>
    SettingEditorId,

    /// <summary>Terrain LOD Incorrect.</summary>
    TerrainLodIncorrect,

    /// <summary>TexGen Output.</summary>
    TexGenOutput,

    /// <summary>File Not Found Textures.</summary>
    TextureNotFound,

    /// <summary>Texture Resolution.</summary>
    TextureResolution,

    /// <summary>Textures Do Not Match.</summary>
    TexturesDoNotMatch,

    /// <summary>Unresolved Form ID.</summary>
    UnresolvedFormId,

    /// <summary>Unused Data.</summary>
    UnusedData,

    /// <summary>Potentially Wild Edit Cell.</summary>
    WildEditCell,

    /// <summary>Potentially Wild Edit Reference.</summary>
    WildEditReference,

    /// <summary>Worldspace Bounds.</summary>
    WorldspaceBounds,

    /// <summary>Worldspace Injected.</summary>
    WorldspaceInjected,

    /// <summary>Worldspace Editor ID Changed.</summary>
    WorldspaceRenamed,

    /// <summary>Wrong Billboard Path.</summary>
    WrongBillboardPath,

    /// <summary>Reference Attached to Wrong Cell.</summary>
    WrongCell,

    /// <summary>Radius 0.0.</summary>
    ZeroRadius,
}
