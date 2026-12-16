// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Microsoft.Extensions.Logging;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyPatcher;

/// <summary>SkyPatcher: changes records at runtime from INI files under <c>SKSE/Plugins/SkyPatcher</c>.</summary>
public sealed class SkyPatcherPatcher() : GamePatcher(SkyPatcherFramework.Identity, GameCategory.Skyrim)
{
    public override RuleFilePlaces? RuleFilePlaces => SkyPatcherRules.Places;

    private static readonly WriterInfo Writer = SkyPatcherFramework.Identity.Writer(Strings.WriterDescription);

    protected override PatcherOpening OpenFor(IModlistContext modlist, ILogger log) =>
        PatcherOpening.Opened(new PatcherSession([], writers: [new RuleLineWriter(Writer, SkyPatcherFormat.Format, modlist)], runtimeLayers: () => [Layer(SkyPatcherRules.Read(modlist), modlist)]));

    private static FolderRuleLayer Layer(SkyPatcherRules rules, IModlistContext modlist) => new(
        SkyPatcherFramework.Identity, new RuntimeStage(ExtenderMessage.SkseDataLoaded, "SkyPatcher.dll"), Strings.LayerDescription,
        [typeof(DistributeItem), typeof(RemoveItem), typeof(ClearItems), typeof(AddToFormList), typeof(RemoveFromFormList), typeof(SetLink), typeof(SetRecordFlag), typeof(AddEntry), typeof(RemoveEntry), .. EffectChanges.Types],
        [.. rules.ByFolder.Select(f => (f.Folder.RecordTypes, f.Rules))], rules.Problems, rules.ProblemFiles, modlist);
}
