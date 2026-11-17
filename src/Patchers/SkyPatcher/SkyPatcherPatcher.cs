// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyPatcher;

/// <summary>SkyPatcher: changes records at runtime from INI files under <c>SKSE/Plugins/SkyPatcher</c>.</summary>
public sealed class SkyPatcherPatcher : IPatcher
{
    private static readonly WriterInfo Writer = new("skypatcher", "SkyPatcher", "INI files SkyPatcher applies at runtime, one folder per record type.");

    public PatcherManifest Manifest { get; } = new("skypatcher", "SkyPatcher", new Version(1, 0), HostContract.Version);

    public IPatcherSession? Open(IModlistContext modlist) =>
        modlist.Release.ToCategory() == GameCategory.Skyrim
            ? new PatcherSession(
                [],
                writers: [new RuleLineWriter(Writer, SkyPatcherFormat.Format, modlist)],
                runtimeLayers: [new SkyPatcherRuntimeLayer(SkyPatcherConfig.Read(modlist, SkyPatcherFormat.Format), SkyPatcherFormat.Format)])
            : null;
}
