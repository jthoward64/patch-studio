// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;

namespace PatchStudio.DynDolod;

/// <summary>Every kind of message DynDOLOD's site explains on a page of its own.</summary>
public static class LodMessageKinds
{
    /// <summary>DynDOLOD's list of every message it explains.</summary>
    public static Uri Index { get; } = new("https://dyndolod.info/Messages");

    // bodies from the programs' own format strings; the first that matches wins
    private static readonly (LodMessageKind Kind, string Body, string Title, string Page)[] Table =
    [
        (LodMessageKind.BaseRecordNotStatic, "^Base record type not STAT or MSTT for large reference", "Base Record Type Not STAT or MSTT For Large Reference", "Base-Record-Type-Not-STAT-or-MSTT-For-Large-Reference"),
        (LodMessageKind.BillboardMissingTexture, "^Billboard for model .* does not contain texture", "Billboard For Model Does Not Contain Texture", "Billboard-For-Model-Does-Not-Contain-Texture"),
        (LodMessageKind.BillboardDifferentCrc, "^Billboard for model .* has different CRC32", "Billboard For Model Has Different CRC32", "Billboard-For-Model-Has-Different-CRC32"),
        (LodMessageKind.CanNotCopyResource, "^Can not copy resource", "Can Not Copy Resource", "Can-Not-Copy-Resource"),
        (LodMessageKind.CanNotResolveCell, "^Can not resolve cell", "Can Not Resolve Cell", "Can-Not-Resolve-Cell"),
        (LodMessageKind.DeletedReference, "^Deleted reference", "Deleted Reference", "Deleted-Reference"),
        (LodMessageKind.DuplicateCell, "^Duplicate cell at", "Duplicate Cell", "Duplicate-Cell"),
        (LodMessageKind.DuplicateEditorId, "^Duplicate editor ID", "Duplicate Editor ID", "Duplicate-Editor-ID"),
        (LodMessageKind.DuplicateFormId, "Duplicate FormID", "Duplicate Form ID", "Duplicate-Form-ID"),
        (LodMessageKind.DuplicateReference, "^Duplicate reference ignored", "Duplicate Reference", "Duplicate-Reference"),
        (LodMessageKind.BadFileName, "^Filename .* does not adhere to file naming conventions", "Filename Does Not Adhere To File Naming Conventions", "Filename-Does-Not-Adhere-To-File-Naming-Conventions"),
        (LodMessageKind.MeshNotFound, @"^File not found (?:(?! Used by ).)*?\.nif\b", "File Not Found Meshes", "File-Not-Found-Meshes"),
        (LodMessageKind.ScriptNotFound, @"^File not found (?:(?! Used by ).)*?\.pex\b", "File Not Found Scripts", "File-Not-Found-Scripts"),
        (LodMessageKind.TextureNotFound, @"^File not found (?:(?! Used by ).)*?\.dds\b", "File Not Found Textures", "File-Not-Found-Textures"),
        (LodMessageKind.FoundWithout, "^Found .* without ", "Found esm, esp or esl", "Found-esm-esp-esl"),
        (LodMessageKind.DisabledLargeReference, "^Initially disabled large reference", "Initially Disabled Large Reference", "Initially-Disabled-Large-Reference"),
        (LodMessageKind.HitmeFormId, "internal file FormID is a HITME", "Internal File FormID Is A HITME", "Internal-File-FormID-Is-A-HITME"),
        (LodMessageKind.InvalidScript, "^Invalid (script|string table index in script)", "Invalid Script", "Invalid-Script"),
        (LodMessageKind.LargeReferenceNotInMaster, "^Large reference added by .* not defined in master plugin", "Large Reference Added By Not Defined In Master Plugin", "Large-Reference-Added-By-Not-Defined-In-Master-Plugin"),
        (LodMessageKind.LargeReferencesInNonMaster, "^Large references found in non master plugin", "Large References Found In Non Master Plugin", "Large-References-Found-In-Non-Master-Plugin"),
        (LodMessageKind.LargeReferenceBugs, "Large reference bugs (with|in cell)", "Large Reference Bugs", "Large-Reference-Bugs"),
        (LodMessageKind.BillboardNotFound, @"^LOD billboard(\(s\))? not found", "LOD Billboard Not Found", "LOD-Billboard-Not-Found"),
        (LodMessageKind.ControllerBlock, "^LOD model contains Controller block", "LOD Model Contains Controller Block", "LOD-Model-Contains-Controller-Block"),
        (LodMessageKind.SameCrcAsFull, "^LOD model .* has same CRC32 .* as full model", "LOD Model Has Same CRC32 As Full Model", "LOD-Model-Has-Same-CRC32-As-Full-Model"),
        (LodMessageKind.NotInLodFolder, "^LOD model not in 'LOD' folder", "LOD Model Not In 'LOD' Folder", "LOD-Model-Not-In-LOD-Folder"),
        (LodMessageKind.LodGenFailed, "failed to generate object LOD", "LODGen Failed To Generate Object LOD", "LODGen-Failed-To-Generate-Object-LOD"),
        (LodMessageKind.BillboardAtlasFull, "^Not enough space to fit all tree LOD billboards", "Max Tree LOD Billboard Count Of 256 On Atlas Exceeded", "Max-Tree-LOD-Billboard-Count-Of-256-On-Atlas-Exceeded"),
        (LodMessageKind.MovedLargeReference, "^Moved large reference", "Moved Large Reference", "Moved-Large-Reference"),
        (LodMessageKind.NoEditorId, "^No editor ID", "No Editor ID", "No-Editor-ID"),
        (LodMessageKind.OverwrittenLargeReference, "^Overwritten large reference", "Overwritten Large Reference", "Overwritten-Large-Reference"),
        (LodMessageKind.ParallaxFlag, "^Parallax shader flag set on non-parallax", "Parallax Shader Flag", "Parallax-Shader-Flag"),
        (LodMessageKind.PathNotAllowed, "^(Installation )?path not allowed", "Path Not Allowed", "Path-Not-Allowed"),
        (LodMessageKind.InvalidPluginName, "^Plugin filename .* is invalid", "Plugin Filename Is Invalid", "Plugin-Filename-Is-Invalid"),
        (LodMessageKind.WildEditCell, "^Potentially wild edit cell", "Potentially Wild Edit Cell", "Potentially-Wild-Edit-Cell"),
        (LodMessageKind.WildEditReference, "^Potentially wild edit reference", "Potentially Wild Edit Reference", "Potentially-Wild-Edit-Reference"),
        (LodMessageKind.PropertyNotFound, "^Property not found .* in ", "Property Not Found In Scripts", "Property-Not-Found-In-Scripts"),
        (LodMessageKind.ZeroRadius, @"^Radius 0\.0 in", "Radius 0.0", "Radius-00"),
        (LodMessageKind.RecordOverridden, "is being overridden by record", "Record Is Being Overridden", "Record-Is-Being-Overridden"),
        (LodMessageKind.WrongCell, "^Reference attached to wrong cell", "Reference Attached to Wrong Cell", "Reference-Attached-to-Wrong-Cell"),
        (LodMessageKind.RootBlock, "^Root block is", "Root Block", "Root-Block"),
        (LodMessageKind.SettingEditorId, "^Setting EditorID to .* failed", "Setting EditorID", "Setting-EditorID"),
        (LodMessageKind.TerrainLodIncorrect, "^(Terrain LOD incorrect|Broken .* terrain LOD meshes)", "Terrain LOD Incorrect", "Terrain-LOD-Incorrect"),
        (LodMessageKind.TexGenOutput, "^No TexGen output detected", "TexGen Output", "TexGen-Output"),
        (LodMessageKind.TextureResolution, "^(Unknown )?texture resolution", "Texture Resolution", "Texture-Resolution"),
        (LodMessageKind.TexturesDoNotMatch, "^Textures do not match", "Textures Do Not Match", "Textures-Do-Not-Match"),
        (LodMessageKind.UnresolvedFormId, "Unresolved FormID", "Unresolved Form ID", "Unresolved-Form-ID"),
        (LodMessageKind.UnusedData, "^Unused data in", "Unused Data", "Unused-Data"),
        (LodMessageKind.WorldspaceBounds, "^Worldspace bounds", "Worldspace Bounds", "Worldspace-Bounds"),
        (LodMessageKind.WorldspaceRenamed, "^Worldspace Editor ID changed", "Worldspace Editor ID Changed", "Worldspace-Editor-ID-Changed"),
        (LodMessageKind.WorldspaceInjected, "(was injected into|has been injected with)", "Worldspace Injected", "Worldspace-Injected"),
        (LodMessageKind.WrongBillboardPath, "^Wrong billboard path", "Wrong Billboard Path", "Wrong-Billboard-Path"),
    ];

    /// <summary>Every kind, in the order they are tried.</summary>
    public static IReadOnlyList<LodMessageKindInfo> All { get; } =
    [
        .. Table.Select(k => new LodMessageKindInfo(
            k.Kind, new Regex(k.Body, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant), k.Title, new Uri(Index, $"Messages/{k.Page}"))),
    ];

    /// <summary>The kind a message's body is, if any.</summary>
    public static LodMessageKindInfo? Of(string body) => All.FirstOrDefault(k => k.Body.IsMatch(body));
}
