// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;

namespace PatchStudio.Resources;

internal static class OriginText
{
    /// <param name="origin">What made an Edit.</param>
    /// <param name="traitName">A Trait's name from its qualified name.</param>
    /// <returns>The Trait, the project or the runtime framework; the mod installing the rule's file, empty for none; the rule's line as <c>path:line</c>, empty for the project's own.</returns>
    public static (string From, string Mod, string File) Of(EditOrigin origin, Func<string, string> traitName) => origin switch
    {
        ProjectOrigin { Trait: { } trait } => (traitName(trait), "", ""),
        ProjectOrigin => (Strings.RulesProject, "", ""),
        RuntimeOrigin runtime => (runtime.Framework, runtime.Mod ?? "", runtime.Rule.ToString()),
        LayerOrigin layer => Of(layer.Project, traitName),
        _ => throw new System.Diagnostics.UnreachableException(),
    };
}
