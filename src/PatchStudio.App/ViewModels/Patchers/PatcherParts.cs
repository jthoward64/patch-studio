// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Patchers;

/// <summary>What an open patcher reads in game and writes on export, as its runtime layers and writers describe themselves.</summary>
internal static class PatcherParts
{
    /// <remarks>Reads the patcher's rule files; call it off the UI thread.</remarks>
    /// <returns>A line for each layer and then each writer with a description, naming it; why, when reading them fails; none when the patcher is not open.</returns>
    public static IReadOnlyList<string> Of(PatcherSessions open, string patcher) =>
        open.Parts(patcher).TryGet(out var parts, out var error)
            ?
            [
                .. parts.Layers.Select(l => (l.Name, l.Description))
                    .Concat(parts.Writers.Select(w => (Name: WriterText.Name(w), w.Description)))
                    .Where(p => p.Description is not null)
                    .Select(p => Formats.Format(Formats.PatcherPart, p.Name, p.Description)),
            ]
            : [ProblemText.Of(error)];
}
