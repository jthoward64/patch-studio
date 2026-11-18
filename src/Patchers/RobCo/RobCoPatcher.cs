// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Microsoft.Extensions.Logging;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.RobCo;

/// <summary>RobCo Patcher: changes records at runtime from INI files under <c>F4SE/Plugins/RobCo_Patcher</c>.</summary>
public sealed class RobCoPatcher : IPatcher
{
    private static readonly WriterInfo Writer = new("robco", "RobCo Patcher", "INI files RobCo Patcher applies at runtime, one folder per record type.");

    public PatcherManifest Manifest { get; } = new("robco", "RobCo Patcher", new Version(1, 0), HostContract.Version);

    public PatcherOpening Open(IModlistContext modlist, ILogger log) =>
        modlist.Release.ToCategory() == GameCategory.Fallout4
            ? PatcherOpening.Opened(new PatcherSession(
                [],
                writers: [new RuleLineWriter(Writer, RobCoFormat.Format, modlist)],
                runtimeLayers: [Layer(RobCoRules.Read(modlist), modlist)]))
            : Openings.OnlyFor(GameCategory.Fallout4);

    private static FolderRuleLayer Layer(RobCoRules rules, IModlistContext modlist) => new(
        [.. rules.ByFolder.Select(f => (f.Folder.RecordTypes, f.Rules))], rules.Problems, rules.ProblemFiles, modlist, slots => new(
            "RobCo Patcher",
            new HashSet<Type>(RuleLayerChanges.Of(slots)) { typeof(DistributeItem), typeof(AddToFormList), typeof(SetLink), typeof(AddAttachParentSlot), typeof(RemoveAttachParentSlot), typeof(AddObjectModProperty) },
            new RuntimeStage(ExtenderMessage.F4seGameDataReady, "RobCo_Patcher.dll"),
            "Changes RobCo Patcher makes from the INI files installed"));
}
