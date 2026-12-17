// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core;
using PatchStudio.Core.Export;

namespace PatchStudio.Tools;

/// <summary>Puts what a run gave for a layer into the exported mod, whole or not at all.</summary>
public static class WholeBuilds
{
    /// <exception cref="ProblemException">A file of the layer's last run was changed since, which another run would lose.</exception>
    public static void ThrowIfEdited(BuiltMod built, string layer)
    {
        ArgumentNullException.ThrowIfNull(built);
        var key = BuiltPart.KeyOf(layer);
        if (built.States().GetValueOrDefault(key) == BuiltState.Edited)
        {
            throw new ProblemException(new BuiltFileEdited(built.Parts[key].Files.First(f => Path.Combine(built.Folder, f.Key) is var real && File.Exists(real) && !f.Value.Is(real)).Key));
        }
    }

    /// <summary>Moves the files there; what else the mod has built gives up those of the same name in the same step.</summary>
    /// <param name="built">The mod.</param>
    /// <param name="project">The project's ID.</param>
    /// <param name="part">The files, with the layer they are for.</param>
    /// <param name="made">The folder they are in.</param>
    /// <exception cref="ProblemException">A file in the mod is in the way.</exception>
    public static void Place(BuiltMod built, Guid project, BuiltPart part, string made)
    {
        ArgumentNullException.ThrowIfNull(built);
        ArgumentNullException.ThrowIfNull(part);
        var key = BuiltPart.KeyOf(part.Layer);
        Dictionary<string, BuiltPart?> changes = new(StringComparer.OrdinalIgnoreCase) { [key] = part };
        foreach (var (other, its) in built.Parts.Where(p => !p.Key.Equals(key, StringComparison.OrdinalIgnoreCase) && p.Value.Files.Keys.Any(part.Files.ContainsKey)))
        {
            var rest = its.Files.Where(f => !part.Files.ContainsKey(f.Key)).ToDictionary(StringComparer.OrdinalIgnoreCase);
            // one that counts whole goes whole
            changes[other] = rest.Count == 0 || other == BuiltPart.KeyOf(its.Layer) ? null : its with { Files = rest };
        }
        if (built.Place(project, made, changes, together: true) is [var problem, ..])
        {
            throw new ProblemException(problem);
        }
    }
}
