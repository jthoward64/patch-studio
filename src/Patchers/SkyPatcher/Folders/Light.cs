// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.SkyPatcher.Folders;

/// <summary>light.cpp: named lights and editor IDs; on unless switched off.</summary>
internal sealed class Light : ScanFolder
{
    public override string Name => "light";

    public override string Switch => "iEnableLightPatching";

    public override bool OnByDefault => true;

    public override IReadOnlyList<string> RecordTypes { get; } = ["Light"];

    protected override string NamedKey => "filterByLights";

    protected override bool Keywords => false;

    protected override IEnumerable<Change> Actions(SkyPatcherLineReader line) =>
    [
        .. line.ValueActions("time", "radius", "fade", "falloffExponent", "fov", "nearDistance", "flickerPeriod", "flickerIntensityAmplitude", "flickerMovementAmplitude"),
        .. line.ListActions("color", "setFlags", "removeFlags"),
    ];
}
