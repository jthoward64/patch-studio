// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Microsoft.Extensions.Logging;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.RobCo;

/// <summary>RobCo Patcher: changes records at runtime from INI files under <c>F4SE/Plugins/RobCo_Patcher</c>.</summary>
public sealed class RobCoPatcher() : GamePatcher(RobCoFramework.Identity, GameCategory.Fallout4)
{
    private static readonly WriterInfo Writer = RobCoFramework.Identity.Writer(Strings.WriterDescription);

    protected override PatcherOpening OpenFor(IModlistContext modlist, ILogger log) =>
        PatcherOpening.Opened(new PatcherSession([], writers: [new RuleLineWriter(Writer, RobCoFormat.Format, modlist)], runtimeLayers: () => [Layer(RobCoRules.Read(modlist), modlist)], ruleFilePlaces: RobCoRules.Places));

    private static FolderRuleLayer Layer(RobCoRules rules, IModlistContext modlist) => new(
        RobCoFramework.Identity, new RuntimeStage(ExtenderMessage.F4seGameDataReady, "RobCo_Patcher.dll"), Strings.LayerDescription,
        [typeof(DistributeItem), typeof(RemoveItem), typeof(ClearItems), typeof(AddToFormList), typeof(RemoveFromFormList), typeof(SetLink), typeof(SetRecordFlag), typeof(AddAttachParentSlot), typeof(RemoveAttachParentSlot), typeof(AddObjectModProperty), typeof(RemoveObjectModProperty), typeof(DropObjectModProperties), typeof(AddEntry), typeof(RemoveEntry), .. EffectChanges.Types],
        [.. rules.ByFolder.Select(f => (f.Folder.RecordTypes, f.Rules))], rules.Problems, rules.ProblemFiles, modlist);
}
