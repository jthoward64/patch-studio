// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Patching;

namespace PatchStudio.DynDolod;

/// <summary>The worlds a grass cache can be made for, by editor ID.</summary>
/// <param name="All">Every world the game grows grass in, by name.</param>
/// <param name="Told">Those <c>GrassControl.ini</c> tells.</param>
/// <param name="Borrowing">Those that use the land of the world they are in.</param>
public sealed record GrassWorlds(IReadOnlyList<string> All, IReadOnlyList<string> Told, IReadOnlyList<string> Borrowing)
{
    /// <remarks>Reads records; not for the UI thread.</remarks>
    public static GrassWorlds Of(ProjectSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        var kind = session.Records.Kind("Worldspace");
        var worlds = session.Records.Records(kind, session.Records.Catalog(kind).Records).Values.OfType<IWorldspaceGetter>()
            .Where(w => w.EditorID is { Length: > 0 } && !w.Flags.HasFlag(Worldspace.Flag.NoGrass)).OrderBy(w => w.EditorID, StringComparer.OrdinalIgnoreCase).ToList();
        List<string> all = [.. worlds.Select(w => w.EditorID!)];
        var control = new GrassControl(session.Records.Data.LoosePath(GrassControl.FileName) is { } path ? File.ReadAllLines(path) : []);
        return new(all, control.Of(all), [.. worlds.Where(w => w.Parent is { } parent && !parent.Worldspace.IsNull && parent.Flags.HasFlag(WorldspaceParent.Flag.UseLandData)).Select(w => w.EditorID!)]);
    }
}
