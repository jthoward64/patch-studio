// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Layout;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using PatchStudio.ViewModels.Traits.Entries;

namespace PatchStudio.ViewModels.Traits;

/// <summary>The Traits the Traits panel shows for the selected records.</summary>
/// <param name="Traits">The Traits that apply to them.</param>
/// <param name="Layouts">How each patcher lays out its Traits.</param>
/// <param name="Records">The records, as the load order leaves them.</param>
/// <param name="Manual">What they hold in the fields the user sets by hand.</param>
/// <param name="StatRolls">What the game rolls their stats from, when some of them can be given stat ranges.</param>
/// <param name="LinkTargets">The records each link they have can hold.</param>
/// <param name="AttachPoints">The load order's attach point keywords, when some of them offer attach parent slots.</param>
/// <param name="PropertyForms">The labels of the forms their object mod properties name.</param>
/// <param name="FormKinds">The record types an object mod property's form can be, when some of them are object mods.</param>
/// <param name="Entries">What those of them that are NPCs hold.</param>
/// <param name="Distribute">Where they are given and can go.</param>
/// <param name="Facts">The installed patchers' Traits saying facts about outfits.</param>
/// <param name="Precombined">How many of them are references precombined meshes may hide changes to.</param>
internal sealed record TraitSelection(
    IReadOnlyList<TraitState> Traits,
    IReadOnlyList<(PatcherManifest Patcher, TraitNode Layout)> Layouts,
    IReadOnlyList<IRecordContext> Records,
    ManualState Manual,
    IReadOnlyDictionary<NpcStat, IReadOnlySet<StatRoll?>> StatRolls,
    IReadOnlyDictionary<RecordLink, IReadOnlyList<LinkChoice>> LinkTargets,
    IReadOnlyList<RecordSummary> AttachPoints,
    Func<Mutagen.Bethesda.Plugins.FormKey, string> PropertyForms,
    IReadOnlyList<RecordKind> FormKinds,
    EntriesSelection Entries,
    DistributeState Distribute,
    Core.Facts.OutfitFactMap Facts,
    int Precombined = 0)
{
    public static TraitSelection None { get; } =
        new([], [], [], ManualState.None, new Dictionary<NpcStat, IReadOnlySet<StatRoll?>>(), new Dictionary<RecordLink, IReadOnlyList<LinkChoice>>(), [], form => form.ToString(), [], EntriesSelection.None, DistributeState.None, new([]));
}
