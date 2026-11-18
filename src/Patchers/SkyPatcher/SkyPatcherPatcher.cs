// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Microsoft.Extensions.Logging;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyPatcher;

/// <summary>SkyPatcher: changes records at runtime from INI files under <c>SKSE/Plugins/SkyPatcher</c>.</summary>
public sealed class SkyPatcherPatcher : IPatcher
{
    private static readonly WriterInfo Writer = new("skypatcher", "SkyPatcher", "INI files SkyPatcher applies at runtime, one folder per record type.");

    public PatcherManifest Manifest { get; } = new("skypatcher", "SkyPatcher", new Version(1, 0), HostContract.Version);

    public PatcherOpening Open(IModlistContext modlist, ILogger log) =>
        modlist.Release.ToCategory() == GameCategory.Skyrim
            ? PatcherOpening.Opened(new PatcherSession(
                [],
                writers: [new RuleLineWriter(Writer, SkyPatcherFormat.Format, modlist)],
                runtimeLayers: [Layer(SkyPatcherRules.Read(modlist), modlist)]))
            : Openings.OnlyFor(GameCategory.Skyrim);

    private static FolderRuleLayer Layer(SkyPatcherRules rules, IModlistContext modlist) => new(
        [.. rules.ByFolder.Select(f => (f.Folder.RecordTypes, f.Rules))], rules.Problems, rules.ProblemFiles, modlist, slots => new(
            "SkyPatcher",
            new HashSet<Type>(RuleLayerChanges.Of(slots)) { typeof(DistributeItem), typeof(AddToFormList), typeof(SetLink), typeof(SetRecordFlag), typeof(AddEntry), typeof(RemoveEntry) },
            new RuntimeStage(ExtenderMessage.SkseDataLoaded, "SkyPatcher.dll"),
            "Changes SkyPatcher makes from the INI files installed"));
}
