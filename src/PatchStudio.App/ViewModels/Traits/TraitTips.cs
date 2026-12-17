// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Traits;

/// <summary>What a Trait's tooltip says, wherever it is offered.</summary>
internal static class TraitTips
{
    /// <returns>
    /// The mod it needs that is not installed, its description, the runtime rules that give it to the records in game, the installed rules that
    /// decided the Recipe suggestions applying it, then why it cannot be unchecked; null for nothing.
    /// </returns>
    /// <param name="state">The Trait and where it is applied.</param>
    public static string? Of(TraitState state) =>
        string.Join('\n', new[] { Missing(state), state.Trait.Trait.Info.Description, GivenBy(state), AppliedBy(state), Locked(state) }.OfType<string>()) is { Length: > 0 } tip
            ? tip
            : null;

    /// <returns>Which mod it needs that is not installed; null when it needs none.</returns>
    /// <param name="state">The Trait and where it is applied.</param>
    public static string? Missing(TraitState state) => state.Trait.Trait.Info.Missing is { } mod ? Formats.Format(Formats.TraitsMissing, mod) : null;

    private static string? GivenBy(TraitState state) => state.GivenBy switch
    {
        null or [] => null,
        [{ Mod: { } mod } rule] => Formats.Format(Formats.TraitsGivenByMod, rule.Framework, rule.Rule, mod),
        [var rule] => Formats.Format(Formats.TraitsGivenBy, rule.Framework, rule.Rule),
        var rules => Formats.Format(Formats.TraitsGivenByMany, rules.Count),
    };

    private static string? AppliedBy(TraitState state) => state.AppliedBy switch
    {
        null or [] => null,
        [{ Mod: { } mod } rule] => Formats.Format(Formats.TraitsAppliedByMod, rule.Because.Reason, rule.Because.Rule, mod),
        [var rule] => Formats.Format(Formats.TraitsAppliedBy, rule.Because.Reason, rule.Because.Rule),
        var rules => Formats.Format(Formats.TraitsAppliedByMany, rules.Count),
    };

    private static string? Locked(TraitState state) => state.Trait.Trait is not Contract.IValueTrait && state.Toggle() is null ? Strings.TraitsLocked : null;
}
