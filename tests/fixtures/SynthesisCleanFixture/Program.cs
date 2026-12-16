// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Synthesis;

namespace SynthesisCleanFixture;

public static class Program
{
    public static Task<int> Main(string[] args) =>
        SynthesisPipeline.Instance
            .AddPatch<ISkyrimMod, ISkyrimModGetter>(RunPatch)
            .SetTypicalOpen(GameRelease.SkyrimSE, "Clean.esp")
            .Run(args);

    // renames every armor, touching nothing on disk
    public static void RunPatch(IPatcherState<ISkyrimMod, ISkyrimModGetter> state)
    {
        foreach (var armor in state.LoadOrder.PriorityOrder.Armor().WinningOverrides())
        {
            state.PatchMod.Armors.GetOrAddAsOverride(armor).Name = "Clean";
        }
    }
}
