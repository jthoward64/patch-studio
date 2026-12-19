// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Core.NpcAppearance;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.NpcAppearance;

/// <summary>What building the layer would name on its log, worded as the log words it, by the NPC and by the face mod each is about.</summary>
/// <param name="ByNpc">Each NPC's.</param>
/// <param name="ByMod">Each face mod's, by its name.</param>
internal sealed record NpcWarnings(IReadOnlyDictionary<FormKey, IReadOnlyList<string>> ByNpc, IReadOnlyDictionary<string, IReadOnlyList<string>> ByMod)
{
    public static NpcWarnings None { get; } = new(new Dictionary<FormKey, IReadOnlyList<string>>(), new Dictionary<string, IReadOnlyList<string>>());

    /// <param name="problems">The build's problems.</param>
    /// <param name="formName">Names the forms they name.</param>
    public static NpcWarnings Of(IReadOnlyList<Problem> problems, Func<FormKey, string> formName) => new(
        problems.Select(p => (Npc: NpcOf(p), Text: ProblemText.Of(p, formName))).Where(p => p.Npc is not null)
            .GroupBy(p => p.Npc!.Value).ToDictionary(g => g.Key, IReadOnlyList<string> (g) => [.. g.Select(p => p.Text).Distinct(StringComparer.Ordinal)]),
        problems.Select(p => (Mod: ModOf(p), Text: ProblemText.Of(p, formName))).Where(p => p.Mod is not null)
            .GroupBy(p => p.Mod!, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, IReadOnlyList<string> (g) => [.. g.Select(p => p.Text).Distinct(StringComparer.Ordinal)], StringComparer.OrdinalIgnoreCase));

    public IReadOnlyList<string> Of(FormKey npc) => ByNpc.GetValueOrDefault(npc) ?? [];

    public IReadOnlyList<string> Of(string mod) => ByMod.GetValueOrDefault(mod) ?? [];

    private static FormKey? NpcOf(Problem problem) => problem switch
    {
        FaceChoiceGone p => p.Npc,
        FaceAlreadyLoads p => p.Npc,
        FaceLinkMissing p => p.Npc,
        FaceRaceKept p => p.Npc,
        FaceLinkCleared p => p.Record,
        FaceGenMissing p => p.Npc,
        _ => null,
    };

    private static string? ModOf(Problem problem) => problem switch
    {
        FaceLinkCleared p => p.Mod,
        FaceRaceKept p => p.Mod,
        _ => null,
    };
}
