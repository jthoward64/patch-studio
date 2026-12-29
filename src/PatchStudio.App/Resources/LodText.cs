// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.DynDolod;
using PatchStudio.Tools;

namespace PatchStudio.Resources;

/// <summary>Words for DynDOLOD's and xLODGen's runs.</summary>
internal static class LodText
{
    public static string Of(LodProgress progress) => progress.Stage switch
    {
        LodStage.Preparing => Strings.LodPreparing,
        LodStage.Textures => Strings.LodTextures,
        LodStage.TexturesKept => Strings.LodTexturesKept,
        LodStage.Detail => Strings.LodGenerating,
        LodStage.Open => Strings.LodOpen,
        LodStage.Terrain when progress.World is { } world => Formats.Format(Formats.TerrainWorld, world),
        LodStage.Terrain => Strings.TerrainGenerating,
        LodStage.Distance or LodStage.DistantSkyrim when progress.World is { } world => Formats.Format(Formats.EasyLodF4World, world),
        LodStage.Distance => Strings.EasyLodF4Generating,
        LodStage.DistantSkyrim => Strings.LodliteGenerating,
        LodStage.TerrainOpen => Strings.TerrainOpen,
        _ => Strings.LodTaking,
    };

    public static string Of(LodFailedException failed) => failed.Failure switch
    {
        LodFailure.NoWine => Formats.Format(Formats.LodNoWine, WineFlatpak.App),
        LodFailure.NoTexGen => Strings.LodNoTexGen,
        LodFailure.Running => Strings.LodRunning,
        LodFailure.NoRoom => Strings.LodNoRoom,
        LodFailure.NoGraphics => Strings.LodliteNoGraphics,
        LodFailure.Crashed => Strings.TerrainCrashed,
        LodFailure.NoSave => Formats.Format(Formats.EasyLodF4NoSave, failed.Said),
        _ => ToolFailureText.Behind(Strings.LodStopped, failed),
    };

    /// <summary>A group of messages, with how many there are.</summary>
    public static string Of(LodMessageGroup group) => Punctuation.Labeled(
        Punctuation.Qualified(Name(group), group.IsError ? Strings.LodMessageError : Strings.LodMessageWarning), group.Lines.Count);

    /// <summary>What a kind of message means and what to do.</summary>
    public static string Help(LodMessageKind? kind) => kind switch
    {
        LodMessageKind.BadFileName => Strings.LodMessageBadFileNameHelp,
        LodMessageKind.BaseRecordNotStatic => Strings.LodMessageBaseRecordNotStaticHelp,
        LodMessageKind.BillboardAtlasFull => Strings.LodMessageBillboardAtlasFullHelp,
        LodMessageKind.BillboardDifferentCrc => Strings.LodMessageBillboardDifferentCrcHelp,
        LodMessageKind.BillboardMissingTexture => Strings.LodMessageBillboardMissingTextureHelp,
        LodMessageKind.BillboardNotFound => Strings.LodMessageBillboardNotFoundHelp,
        LodMessageKind.CanNotCopyResource => Strings.LodMessageCanNotCopyResourceHelp,
        LodMessageKind.CanNotResolveCell => Strings.LodMessageCanNotResolveCellHelp,
        LodMessageKind.ControllerBlock => Strings.LodMessageControllerBlockHelp,
        LodMessageKind.DeletedReference => Strings.LodMessageDeletedReferenceHelp,
        LodMessageKind.DisabledLargeReference => Strings.LodMessageDisabledLargeReferenceHelp,
        LodMessageKind.DuplicateCell => Strings.LodMessageDuplicateCellHelp,
        LodMessageKind.DuplicateEditorId => Strings.LodMessageDuplicateEditorIdHelp,
        LodMessageKind.DuplicateFormId => Strings.LodMessageDuplicateFormIdHelp,
        LodMessageKind.DuplicateReference => Strings.LodMessageDuplicateReferenceHelp,
        LodMessageKind.FoundWithout => Strings.LodMessageFoundWithoutHelp,
        LodMessageKind.HitmeFormId => Strings.LodMessageHitmeFormIdHelp,
        LodMessageKind.InvalidPluginName => Strings.LodMessageInvalidPluginNameHelp,
        LodMessageKind.InvalidScript => Strings.LodMessageInvalidScriptHelp,
        LodMessageKind.LargeReferenceBugs => Strings.LodMessageLargeReferenceBugsHelp,
        LodMessageKind.LargeReferenceNotInMaster => Strings.LodMessageLargeReferenceNotInMasterHelp,
        LodMessageKind.LargeReferencesInNonMaster => Strings.LodMessageLargeReferencesInNonMasterHelp,
        LodMessageKind.LodGenFailed => Strings.LodMessageLodGenFailedHelp,
        LodMessageKind.MeshNotFound => Strings.LodMessageMeshNotFoundHelp,
        LodMessageKind.MovedLargeReference => Strings.LodMessageMovedLargeReferenceHelp,
        LodMessageKind.NoEditorId => Strings.LodMessageNoEditorIdHelp,
        LodMessageKind.NotInLodFolder => Strings.LodMessageNotInLodFolderHelp,
        LodMessageKind.OverwrittenLargeReference => Strings.LodMessageOverwrittenLargeReferenceHelp,
        LodMessageKind.ParallaxFlag => Strings.LodMessageParallaxFlagHelp,
        LodMessageKind.PathNotAllowed => Strings.LodMessagePathNotAllowedHelp,
        LodMessageKind.PropertyNotFound => Strings.LodMessagePropertyNotFoundHelp,
        LodMessageKind.RecordOverridden => Strings.LodMessageRecordOverriddenHelp,
        LodMessageKind.RootBlock => Strings.LodMessageRootBlockHelp,
        LodMessageKind.SameCrcAsFull => Strings.LodMessageSameCrcAsFullHelp,
        LodMessageKind.ScriptNotFound => Strings.LodMessageScriptNotFoundHelp,
        LodMessageKind.SettingEditorId => Strings.LodMessageSettingEditorIdHelp,
        LodMessageKind.TerrainLodIncorrect => Strings.LodMessageTerrainLodIncorrectHelp,
        LodMessageKind.TexGenOutput => Strings.LodMessageTexGenOutputHelp,
        LodMessageKind.TextureNotFound => Strings.LodMessageTextureNotFoundHelp,
        LodMessageKind.TextureResolution => Strings.LodMessageTextureResolutionHelp,
        LodMessageKind.TexturesDoNotMatch => Strings.LodMessageTexturesDoNotMatchHelp,
        LodMessageKind.UnresolvedFormId => Strings.LodMessageUnresolvedFormIdHelp,
        LodMessageKind.UnusedData => Strings.LodMessageUnusedDataHelp,
        LodMessageKind.WildEditCell => Strings.LodMessageWildEditCellHelp,
        LodMessageKind.WildEditReference => Strings.LodMessageWildEditReferenceHelp,
        LodMessageKind.WorldspaceBounds => Strings.LodMessageWorldspaceBoundsHelp,
        LodMessageKind.WorldspaceInjected => Strings.LodMessageWorldspaceInjectedHelp,
        LodMessageKind.WorldspaceRenamed => Strings.LodMessageWorldspaceRenamedHelp,
        LodMessageKind.WrongBillboardPath => Strings.LodMessageWrongBillboardPathHelp,
        LodMessageKind.WrongCell => Strings.LodMessageWrongCellHelp,
        LodMessageKind.ZeroRadius => Strings.LodMessageZeroRadiusHelp,
        null => Strings.LodMessageOtherHelp,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };

    private static string Name(LodMessageGroup group) => group.Kind switch
    {
        LodMessageKind.DeletedReference => Strings.LodMessageDeletedReference,
        LodMessageKind.UnresolvedFormId => Strings.LodMessageUnresolvedFormId,
        LodMessageKind.MovedLargeReference => Strings.LodMessageMovedLargeReference,
        _ => group.Words,
    };
}
