// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Microsoft.Extensions.Logging;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Flm;

/// <summary>FormList Manipulator: adds forms to form lists at runtime from <c>_FLM.ini</c> files.</summary>
public sealed class FlmPatcher : IPatcher
{
    public PatcherManifest Manifest { get; } = new("flm", "FormList Manipulator", new Version(1, 0), HostContract.Version);

    public PatcherOpening Open(IModlistContext modlist, ILogger log) =>
        modlist.Release.ToCategory() == GameCategory.Skyrim ? PatcherOpening.Opened(new PatcherSession([], writers: [new FlmWriter()], runtimeLayers: () => [new FlmRuntimeLayer(FlmConfig.Read(modlist), modlist)])) : Openings.OnlyFor(GameCategory.Skyrim);
}
