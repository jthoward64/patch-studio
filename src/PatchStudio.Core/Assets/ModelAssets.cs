// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;

namespace PatchStudio.Core.Assets;

public static class ModelAssets
{
    /// <summary>The meshes an item is drawn from, with each shape's textures.</summary>
    /// <param name="session">The project, for the winning armor addons and the data folder.</param>
    /// <param name="record">The item, read earlier through <see cref="ProjectSession.Contexts"/>.</param>
    public static IReadOnlyList<ModelInfo> Of(ProjectSession session, Contract.IRecordContext record) =>
        [.. Files(session, record).Select(file => Read(session, file))];

    /// <summary>The meshes an item is drawn from, its armor addons resolved to their winning versions.</summary>
    /// <param name="session">The project.</param>
    /// <param name="record">The item, read earlier through <see cref="ProjectSession.Contexts"/>.</param>
    public static IReadOnlyList<ModelFile> Files(ProjectSession session, Contract.IRecordContext record)
    {
        var addons = session.Records.Kinds.Where(k => k.Name == "ArmorAddon").ToList();
        return ModelFiles.Of(record.Record, key => session.Records.Resolve([key], addons).GetValueOrDefault(key)?.Record);
    }

    /// <summary>A texture, decoded; null when the data folder lacks it.</summary>
    /// <param name="session">The project, for the data folder.</param>
    /// <param name="path">Relative to <c>Textures</c>, as a texture set names it.</param>
    /// <param name="maxSize">The largest width or height wanted.</param>
    public static DdsImage? Texture(ProjectSession session, string path, int maxSize = int.MaxValue)
    {
        var relative = path.Replace('\\', '/').TrimStart('/');
        using var stream = session.Modlist.OpenFile(relative.StartsWith("textures/", StringComparison.OrdinalIgnoreCase) ? relative : "Textures/" + relative);
        return stream is null ? null : DdsImage.Decode(stream, maxSize);
    }

    /// <summary>A mesh's triangles; empty when the data folder lacks it.</summary>
    /// <exception cref="InvalidDataException">The mesh does not parse.</exception>
    public static IReadOnlyList<MeshPart> Geometry(ProjectSession session, ModelFile file)
    {
        using var stream = session.Modlist.OpenFile(file.Path);
        return stream is null ? [] : NifGeometry.Read(stream);
    }

    private static ModelInfo Read(ProjectSession session, ModelFile file)
    {
        using var stream = session.Modlist.OpenFile(file.Path);
        if (stream is null)
        {
            return new ModelInfo(file, [], "Not in the data folder.");
        }
        return Untrusted.Try(() => NifShapes.Read(stream), out var error) is { } shapes
            ? new ModelInfo(file, shapes, null)
            : new ModelInfo(file, [], error?.Message);
    }
}
