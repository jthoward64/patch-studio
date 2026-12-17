// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;

namespace PatchStudio.ViewModels.BodySlide;

/// <summary>What can be done to the active BodySlide layer.</summary>
/// <param name="Change">Changes its choices.</param>
/// <param name="Add">Puts outfits into it, a custom one.</param>
/// <param name="Customize">Puts outfits of it, a batch one, into a custom one.</param>
internal sealed record OutfitActions(Action<Func<OutfitChoices, OutfitChoices>> Change, Action<IReadOnlyCollection<OutfitId>> Add, Action<IReadOnlyCollection<OutfitId>> Customize)
{
    /// <summary>Takes outfits out of it, a custom one, with what the user set on them.</summary>
    public void Remove(IReadOnlyCollection<OutfitId> outfits) => Change(c => c with { Custom = c.Custom?.Where(o => !outfits.Contains(o.Key)).ToDictionary() });
}
