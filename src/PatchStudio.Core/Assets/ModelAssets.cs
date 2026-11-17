// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Patching;
using Fallout4 = Mutagen.Bethesda.Fallout4;
using Skyrim = Mutagen.Bethesda.Skyrim;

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
        var kinds = session.Records.Kinds.Where(k => k.Name is "ArmorAddon" or "Race").ToList();
        return ModelFiles.Of(record.Record, key => session.Records.Resolve([key], kinds).GetValueOrDefault(key)?.Record);
    }

    /// <summary>The naked body an armor is worn over: its race's skin, as the game gives that race its addons, less the parts in the armor's slots.</summary>
    /// <param name="session">The project.</param>
    /// <param name="record">The armor, read earlier through <see cref="ProjectSession.Contexts"/>.</param>
    /// <returns>Empty for a record that is not an armor, or whose race has no skin.</returns>
    public static IReadOnlyList<ModelFile> Body(ProjectSession session, Contract.IRecordContext record)
    {
        var kinds = session.Records.Kinds.Where(k => k.Name is "ArmorAddon" or "Race" or "Armor").ToList();
        IMajorRecordGetter? Resolve(FormKey key) => session.Records.Resolve([key], kinds).GetValueOrDefault(key)?.Record;
        var (race, slots) = record.Record switch
        {
            Skyrim.IArmorGetter armor => (armor.Race.FormKey, (uint)(armor.BodyTemplate?.FirstPersonFlags ?? 0)),
            Fallout4.IArmorGetter armor => (armor.Race.FormKey, (uint)(armor.BipedBodyTemplate?.FirstPersonFlags ?? 0)),
            _ => (FormKey.Null, 0u),
        };
        var skin = Resolve(race) switch
        {
            Skyrim.IRaceGetter r => r.Skin.FormKey,
            Fallout4.IRaceGetter r => r.Skin.FormKey,
            _ => FormKey.Null,
        };
        return race.IsNull || skin.IsNull || Resolve(skin) is not { } armorSkin ? [] : ModelFiles.Of(armorSkin, Resolve, race, slots);
    }

    /// <summary>A texture's dimensions, from its header alone; null when the data folder lacks it.</summary>
    /// <param name="session">The project, for the data folder.</param>
    /// <param name="path">Relative to <c>Textures</c>, as a texture set names it.</param>
    /// <exception cref="InvalidDataException">The file is not a DDS texture.</exception>
    public static (int Width, int Height)? TextureSize(ProjectSession session, string path)
    {
        using var stream = OpenTexture(session, path);
        return stream is null ? null : DdsImage.Size(stream);
    }

    /// <summary>A texture, decoded; null when the data folder lacks it.</summary>
    /// <param name="session">The project, for the data folder.</param>
    /// <param name="path">Relative to <c>Textures</c>, as a texture set names it.</param>
    /// <param name="maxSize">The largest width or height wanted.</param>
    public static DdsImage? Texture(ProjectSession session, string path, int maxSize = int.MaxValue)
    {
        using var stream = OpenTexture(session, path);
        return stream is null ? null : DdsImage.Decode(stream, maxSize);
    }

    /// <summary>A mesh's triangles, placed on the skeleton the game wears it on; empty when the data folder lacks it.</summary>
    /// <exception cref="InvalidDataException">The mesh does not parse.</exception>
    public static IReadOnlyList<MeshPart> Geometry(ProjectSession session, ModelFile file)
    {
        using var stream = session.Modlist.OpenFile(file.Path);
        return stream is null ? [] : NifGeometry.Read(stream, file.Skeleton is { } skeleton ? session.Skeletons.Get(skeleton) : null);
    }

    private static Stream? OpenTexture(ProjectSession session, string path)
    {
        var relative = path.Replace('\\', '/').TrimStart('/');
        return session.Modlist.OpenFile(relative.StartsWith("textures/", StringComparison.OrdinalIgnoreCase) ? relative : "Textures/" + relative);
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
