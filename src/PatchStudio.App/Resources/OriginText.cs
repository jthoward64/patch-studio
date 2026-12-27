// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;

namespace PatchStudio.Resources;

internal static class OriginText
{
    /// <param name="origin">What made an Edit.</param>
    /// <param name="traitName">A Trait's name from its qualified name.</param>
    /// <returns>
    /// The Trait, the project or the runtime framework; the mod installing the framework's rule, empty for none; the rule's line as <c>path:line</c>, for a
    /// Trait the installed rule that decided the Recipe suggestion applying it, empty for the project's own.
    /// </returns>
    public static (string From, string Mod, string File) Of(EditOrigin origin, Func<string, string> traitName) => origin switch
    {
        ProjectOrigin { Trait: { } trait } project when AppliedRule.Of(project.Rule, trait) is { } because =>
            (traitName(trait), "", because.Rule.ToString()),
        ProjectOrigin { Trait: { } trait } => (traitName(trait), "", ""),
        ProjectOrigin => (Strings.RulesProject, "", ""),
        RuntimeOrigin runtime => (runtime.Framework, runtime.Mod ?? "", runtime.Rule.ToString()),
        LayerOrigin layer => Of(layer.Project, traitName),
        _ => throw new System.Diagnostics.UnreachableException(),
    };

    /// <summary>Why a Recipe suggestion applying the Trait that made an Edit was made, by the installed rule that decided it; null for none.</summary>
    /// <param name="origin">What made the Edit.</param>
    /// <param name="modOf">The mod installing a file.</param>
    public static string? Reason(EditOrigin origin, Func<string, string?> modOf) =>
        origin.Own() is { Trait: { } trait } project && AppliedRule.Of(project.Rule, trait) is { } because ? Applied(because, modOf(because.Rule.Path)) : null;

    /// <summary>The installed rule that decided a Recipe suggestion, its line and the mod installing it.</summary>
    public static string Applied(Contract.Edits.RuleReason because, string? mod) =>
        mod is null ? Formats.Format(Formats.TraitsAppliedBy, because.Reason, because.Rule) : Formats.Format(Formats.TraitsAppliedByMod, because.Reason, because.Rule, mod);
}
