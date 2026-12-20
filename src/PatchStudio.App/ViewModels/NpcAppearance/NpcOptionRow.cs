// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.NpcAppearance;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.NpcAppearance;

/// <summary>One face of an NPC's, with every plugin giving it alike.</summary>
/// <param name="Alike">The options giving it, in load order.</param>
/// <param name="IsChosen">Whether the layer chose it.</param>
/// <param name="IsLoadOrders">Whether the load order gives it.</param>
/// <param name="formName">Names races.</param>
internal sealed record NpcOptionRow(IReadOnlyList<NpcOption> Alike, bool IsChosen, bool IsLoadOrders, Func<FormKey, string> formName)
{
    /// <summary>The option choosing it picks: the last plugin giving it.</summary>
    public NpcOption Option => Alike[^1];

    /// <summary>The name of the NPC whose face it is, when the layer chose another NPC's face.</summary>
    public string? Donor { get; init; }

    /// <summary>The NPC whose face it is, when the layer chose another NPC's face; null for the NPC's own.</summary>
    public FormKey? From { get; init; }

    /// <summary>What else to know about it, after what every row says.</summary>
    public IReadOnlyList<string> Extra { get; init; } = [];

    public string Plugins => Donor is { } donor ? Formats.Format(Formats.NpcChosenFrom, donor, Option.Plugin.FileName) : Punctuation.List(Alike.Select(o => o.Plugin.FileName.String));

    public string Mods => Punctuation.List(Alike.Select(o => o.Mod).Distinct(StringComparer.OrdinalIgnoreCase));

    public string FaceGen => Option.FaceGen switch
    {
        FaceGenSource.Own => Strings.NpcFaceGenOwn,
        FaceGenSource.Pack => Formats.Format(Formats.NpcFaceGenPack, Option.FaceGenMod),
        _ => Strings.NpcFaceGenNone,
    };

    /// <summary>The default fields it changes from the first plugin's.</summary>
    public string Changes => Punctuation.List(Option.Changes);

    /// <summary>What to know about it.</summary>
    public string Notes => Punctuation.List(
    [
        .. IsChosen ? [Strings.NpcOptionChosen] : Array.Empty<string>(),
        .. IsLoadOrders ? [Strings.NpcOptionLoadOrder] : Array.Empty<string>(),
        .. Alike.Any(o => o.Disabled) ? [Strings.NpcFlagDisabled] : Array.Empty<string>(),
        .. Option.WillBeRace is { } race ? [Formats.Format(Formats.NpcOptionWillBeRace, formName(Option.Race), formName(race))] : Array.Empty<string>(),
        .. Extra,
    ]);

    /// <returns>Its faces, alike ones together, in load order, after another NPC's face the layer chose for it; with <paramref name="facesOnly"/>, fixes to
    /// head parts and tints left out.</returns>
    public static IReadOnlyList<NpcOptionRow> Of(NpcOptions npc, Core.Projects.NpcFaceChoice? choice, bool facesOnly, ModlistNpcs npcs)
    {
        var loadOrders = npc.Options.LastOrDefault(o => o.Plugin == npc.Winner) ?? npc.Options[0];
        var own = choice is { Donor: null } ? choice : null;
        var borrowed = choice is { Donor: { } donor } && npcs.Donor(donor, choice.Plugin) is { } face
            ? new NpcOptionRow([face.Option], true, false, npcs.FormName) { Donor = npcs.NameOf(donor), From = donor, Extra = RaceNote(choice.TakesRace, face, NpcChoosing.RaceOf(npc, npcs), npcs.FormName) }
            : null;
        return
        [
            .. borrowed is null ? Array.Empty<NpcOptionRow>() : [borrowed],
            .. npc.Options.Where(o => !facesOnly || o.ChangesFace).GroupBy(o => o.SameAs ?? o.Plugin)
                .Select(g => new NpcOptionRow([.. g], g.Any(o => o.Plugin == own?.Plugin), choice is null && g.Key == (loadOrders.SameAs ?? loadOrders.Plugin), npcs.FormName)),
        ];
    }

    private static IReadOnlyList<string> RaceNote(bool? takes, NpcDonor face, FormKey race, Func<FormKey, string> formName) => takes switch
    {
        true => [Formats.Format(Formats.NpcOptionTakesRace, formName(face.Race))],
        false => [Formats.Format(Formats.NpcOptionKeepsRace, formName(race))],
        _ => [],
    };
}
