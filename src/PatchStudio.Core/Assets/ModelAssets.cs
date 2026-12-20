// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Runtime.CompilerServices;
using Mutagen.Bethesda;
using Fallout4 = Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Core.Caching;
using PatchStudio.Core.Games;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.VirtualFiles;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using Skyrim = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Core.Assets;

public static class ModelAssets
{
    /// <summary>The meshes an item is drawn from, with each shape's textures.</summary>
    /// <param name="session">The project, for the winning armor addons and the data folder.</param>
    /// <param name="record">The item, read earlier through <see cref="ProjectSession.Contexts"/>.</param>
    public static IReadOnlyList<ModelInfo> Of(ProjectSession session, Contract.IRecordContext record) =>
        [.. Files(session, record).Select(file => Read(session, file))];

    /// <summary>The meshes an item is drawn from, its armor addons resolved to their winning versions, those <see cref="Worn"/> lists first;
    /// for an NPC, its FaceGen head.</summary>
    /// <param name="session">The project.</param>
    /// <param name="record">The item, read earlier through <see cref="ProjectSession.Contexts"/>.</param>
    public static IReadOnlyList<ModelFile> Files(ProjectSession session, Contract.IRecordContext record) =>
        IsNpc(record.Record) ? [Head(session, record.Record, record.Record.FormKey, null)] : ModelFiles.WornFirst(record.Record, Linked(session, record), Wearer(session, record));

    /// <summary>The FaceGen head an NPC is drawn with, placed on the skeleton of its body for its sex.</summary>
    /// <param name="session">The project.</param>
    /// <param name="npc">The NPC as the plugin giving its face has it.</param>
    /// <param name="face">The NPC whose FaceGen it wears: itself, or another whose face it takes.</param>
    /// <param name="mod">The mod whose FaceGen is read; null for the files the game loads.</param>
    public static ModelFile Head(ProjectSession session, IMajorRecordGetter npc, FormKey face, string? mod)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(npc);
        var appearance = KnownGames.For(session.Records.Data.Source.Release).NpcAppearance;
        var sex = appearance.Sex(npc);
        var skeleton = Body(session, npc).FirstOrDefault(b => b.Sex == sex)?.Skeleton;
        return new ModelFile(ModelPart.Head, appearance.FaceGenFiles(face)[0], skeleton, sex) { Mod = mod, Weight = appearance.Weight(npc) };
    }

    private static bool IsNpc(IMajorRecordGetter record) => record is Skyrim.INpcGetter or Fallout4.INpcGetter;

    /// <summary>An NPC's whole naked body: the armor it wears as its body, else its race's skin.</summary>
    /// <param name="session">The project.</param>
    /// <param name="npc">The NPC as a plugin has it.</param>
    public static IReadOnlyList<ModelFile> Body(ProjectSession session, IMajorRecordGetter npc)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(npc);
        var appearance = KnownGames.For(session.Records.Data.Source.Release).NpcAppearance;
        var race = appearance.Race(npc);
        var own = appearance.Skin(npc);
        return !own.IsNull && Find(session, own) is { } skin ? ModelFiles.Of(skin, key => Find(session, key), race, 0) : RaceSkin(session, race, 0);
    }

    /// <summary>The meshes an armor puts on whoever wears it, as <see cref="Wearer"/> picks them.</summary>
    /// <param name="session">The project.</param>
    /// <param name="record">The armor, read earlier through <see cref="ProjectSession.Contexts"/>.</param>
    public static IReadOnlyList<ModelFile> Worn(ProjectSession session, Contract.IRecordContext record) =>
        Wearer(session, record) is { } wearer ? ModelFiles.Of(record.Record, Linked(session, record), wearer) : [];

    // the games' default player races: Skyrim's Nord, Fallout 4's human
    private static readonly FormKey SkyrimWearer = FormKey.Factory("013746:Skyrim.esm");
    private static readonly FormKey Fallout4Wearer = FormKey.Factory("013746:Fallout4.esm");

    /// <summary>
    /// The race an armor is measured on: the game's default player race; where it has no addon for that one, as a follower's
    /// outfit has only for her own, the race the armor names; failing that, its first addon's, as a child's coat has.
    /// </summary>
    /// <param name="session">The project.</param>
    /// <param name="record">The armor, read earlier through <see cref="ProjectSession.Contexts"/>.</param>
    /// <returns>Null for a record that is not an armor.</returns>
    public static FormKey? Wearer(ProjectSession session, Contract.IRecordContext record)
    {
        var (player, own, first) = record.Record switch
        {
            Skyrim.IArmorGetter armor => (SkyrimWearer, armor.Race.FormKey, armor.Armature.Select(a => Linked(session, record)(a.FormKey)).OfType<Skyrim.IArmorAddonGetter>().FirstOrDefault()?.Race.FormKey),
            Fallout4.IArmorGetter armor => (Fallout4Wearer, armor.Race.FormKey, armor.Armatures.Select(a => Linked(session, record)(a.ArmorAddon.FormKey)).OfType<Fallout4.IArmorAddonGetter>().FirstOrDefault()?.Race.FormKey),
            _ => (FormKey.Null, FormKey.Null, null),
        };
        if (player.IsNull)
        {
            return null;
        }
        return new[] { player, own }.FirstOrDefault(race => ModelFiles.Of(record.Record, Linked(session, record), race).Count > 0) is { IsNull: false } found ? found : first;
    }

    // slots only jewellery fills, so an armor in nothing else covers nothing worth measuring; rings are left in, as some
    // authors put anything there
    private const Skyrim.BipedObjectFlag SkyrimJewellery = Skyrim.BipedObjectFlag.Amulet | Skyrim.BipedObjectFlag.Ears | Skyrim.BipedObjectFlag.Circlet;
    private const Fallout4.BipedObjectFlag Fallout4Jewellery = Fallout4.BipedObjectFlag.Eyes;

    /// <summary>
    /// Whether an armor is worn by people, so what it covers of a body means something: one of its addons is for a playable
    /// race, it is not power armor, and it fills more than jewellery's slots.
    /// </summary>
    /// <param name="session">The project.</param>
    /// <param name="record">The armor, read earlier through <see cref="ProjectSession.Contexts"/>.</param>
    public static bool WornByPeople(ProjectSession session, Contract.IRecordContext record)
    {
        bool Playable(FormKey race) => Linked(session, record)(race) switch
        {
            Skyrim.IRaceGetter r => r.Flags.HasFlag(Skyrim.Race.Flag.Playable),
            Fallout4.IRaceGetter r => r.Flags.HasFlag(Fallout4.Race.Flag.Playable),
            _ => false,
        };
        return record.Record switch
        {
            Skyrim.IArmorGetter armor => (armor.BodyTemplate?.FirstPersonFlags ?? 0) is var slots && (slots & ~SkyrimJewellery) != 0
                && armor.Armature.Select(a => Linked(session, record)(a.FormKey)).OfType<Skyrim.IArmorAddonGetter>().Any(a => a.AdditionalRaces.Select(r => r.FormKey).Prepend(a.Race.FormKey).Any(Playable)),
            Fallout4.IArmorGetter armor => (armor.BipedBodyTemplate?.FirstPersonFlags ?? 0) is var slots && (slots & ~Fallout4Jewellery) != 0 && !record.HasKeyword("ArmorTypePower")
                && armor.Armatures.Select(a => Linked(session, record)(a.ArmorAddon.FormKey)).OfType<Fallout4.IArmorAddonGetter>().Any(a => a.AdditionalRaces.Select(r => r.FormKey).Prepend(a.Race.FormKey).Any(Playable)),
            _ => false,
        };
    }

    /// <summary>The naked body an armor is worn over: its wearer's skin (see <see cref="Wearer"/>), less the parts in the armor's slots.</summary>
    /// <param name="session">The project.</param>
    /// <param name="record">The armor, read earlier through <see cref="ProjectSession.Contexts"/>.</param>
    /// <returns>Empty for a record that is not an armor, or whose race has no skin; for an NPC, its whole body.</returns>
    public static IReadOnlyList<ModelFile> Body(ProjectSession session, Contract.IRecordContext record) =>
        IsNpc(record.Record) ? Body(session, record.Record) : RaceSkin(session, record, whole: false);

    /// <summary>The whole naked body an armor is worn over, the parts in its slots included.</summary>
    /// <param name="session">The project.</param>
    /// <param name="record">The armor, read earlier through <see cref="ProjectSession.Contexts"/>.</param>
    /// <returns>Empty for a record that is not an armor, or whose race has no skin.</returns>
    public static IReadOnlyList<ModelFile> Naked(ProjectSession session, Contract.IRecordContext record) => RaceSkin(session, record, whole: true);

    /// <summary>The whole naked body of the game's default player race, which most armors are worn over.</summary>
    /// <param name="session">The project.</param>
    /// <returns>Empty when the race or its skin is missing.</returns>
    public static IReadOnlyList<ModelFile> PlayerNaked(ProjectSession session) =>
        RaceSkin(session, session.Records.Data.Source.Release.ToCategory() == GameCategory.Fallout4 ? Fallout4Wearer : SkyrimWearer, 0);

    private static IReadOnlyList<ModelFile> RaceSkin(ProjectSession session, Contract.IRecordContext record, bool whole)
    {
        var slots = record.Record switch
        {
            Skyrim.IArmorGetter armor => (uint)(armor.BodyTemplate?.FirstPersonFlags ?? 0),
            Fallout4.IArmorGetter armor => (uint)(armor.BipedBodyTemplate?.FirstPersonFlags ?? 0),
            _ => 0u,
        };
        return RaceSkin(session, Wearer(session, record) ?? FormKey.Null, whole ? 0 : slots);
    }

    private static IReadOnlyList<ModelFile> RaceSkin(ProjectSession session, FormKey race, uint slots)
    {
        IMajorRecordGetter? Resolve(FormKey key) => Find(session, key);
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
    /// <param name="mod">A mod whose own copy is read where it has one; null for the copy the game loads.</param>
    /// <exception cref="InvalidDataException">The file is not a DDS texture.</exception>
    public static (int Width, int Height)? TextureSize(ProjectSession session, string path, string? mod = null)
    {
        ArgumentNullException.ThrowIfNull(session);
        using var stream = ModFiles.Read(session.Modlist.Data, TexturePath(path), mod) is { } file ? session.Modlist.Data.OpenRead(file) : null;
        return stream is null ? null : DdsImage.Size(stream);
    }

    /// <summary>A texture, decoded; null when the data folder lacks it.</summary>
    /// <param name="session">The project, for the data folder.</param>
    /// <param name="path">Relative to <c>Textures</c>, as a texture set names it.</param>
    /// <param name="maxSize">The largest width or height wanted.</param>
    /// <param name="mod">A mod whose own copy is read where it has one; null for the copy the game loads.</param>
    public static DdsImage? Texture(ProjectSession session, string path, int maxSize = int.MaxValue, string? mod = null)
    {
        ArgumentNullException.ThrowIfNull(session);
        using var stream = session.Modlist.ReadTexture(TexturePath(path), maxSize, mod);
        return stream is null ? null : DdsImage.Decode(stream, maxSize);
    }

    /// <summary>A texture's alpha; null when the data folder lacks it.</summary>
    /// <param name="session">The project, for the data folder.</param>
    /// <param name="path">Relative to <c>Textures</c>, as a texture set names it.</param>
    /// <param name="maxSize">The largest width or height wanted.</param>
    public static AlphaMap? TextureAlpha(ProjectSession session, string path, int maxSize = int.MaxValue)
    {
        using var stream = session.Modlist.ReadTexture(TexturePath(path), maxSize);
        return stream is null ? null : AlphaMap.Read(stream, maxSize);
    }

    /// <summary>A mesh's triangles and its attachments', placed on the skeleton the game wears it on; empty for files the data folder lacks.</summary>
    /// <param name="session">The project.</param>
    /// <param name="file">The mesh.</param>
    /// <param name="read">Given each data file the parts are made from, mesh, material and skeleton, read now or kept from before; null when not wanted.</param>
    /// <param name="skipped">Given each attachment that does not parse, which is then left out; null to throw for those as for the mesh.</param>
    /// <exception cref="ProblemException">The mesh does not parse, or an attachment does and <paramref name="skipped"/> is null.</exception>
    public static IReadOnlyList<MeshPart> Geometry(ProjectSession session, ModelFile file, ICollection<string>? read = null, ICollection<Problem>? skipped = null)
    {
        Skeleton? Skeleton(IReadOnlyList<string> bones) => session.Skeletons.For([.. bones], file.Skeleton);
        IReadOnlyList<MeshPart>? Parse(string mesh)
        {
            try
            {
                return NifCache.Use(session.Modlist, mesh, nif => NifGeometry.Read(nif, Skeleton), file.Mod);
            }
            catch (ProblemException e) when (skipped is not null && mesh != file.Path && e.Problem is UnreadableFile)
            {
                skipped.Add(e.Problem);
                return null;
            }
        }
        return
        [
            .. new[] { file.Path }.Concat(file.Attachments).SelectMany(mesh =>
            {
                read?.Add(mesh);
                var parts = Parse(mesh) ?? [];
                if (read is not null)
                {
                    // the parts may be kept from an earlier read, so the skeleton each skinned one was placed on is looked up again
                    foreach (var part in parts.Where(p => p.Bones.Count > 0))
                    {
                        session.Skeletons.For([.. part.Bones], file.Skeleton, read);
                    }
                }
                return parts.Select(part => part with { Shape = WithMaterial(session, file.Swaps.Aggregate(part.Shape, (shape, swap) => swap.Apply(shape)), read).Textured() });
            }),
        ];
    }

    /// <summary>The triangles of a mesh the data folder does not have, such as one built to look at, with textures and skeletons from it.</summary>
    /// <param name="session">The project.</param>
    /// <param name="mesh">The mesh.</param>
    /// <exception cref="ProblemException">The mesh does not parse.</exception>
    public static IReadOnlyList<MeshPart> GeometryOf(ProjectSession session, Stream mesh)
    {
        ArgumentNullException.ThrowIfNull(session);
        return [.. NifGeometry.Read(mesh, bones => session.Skeletons.For([.. bones], null)).Select(part => part with { Shape = WithMaterial(session, part.Shape, null).Textured() })];
    }

    // the record types a model's files are found through, for each game's list of types
    private static readonly ConditionalWeakTable<IReadOnlyList<RecordKind>, List<RecordKind>> ModelKinds = [];

    // a link the project's Edits point elsewhere resolved where they point it, as the exported plugin has it
    private static Func<FormKey, IMajorRecordGetter?> Linked(ProjectSession session, Contract.IRecordContext record) =>
        record is Contract.Edits.EffectiveContext { Replaced.Count: > 0 } edited ? key => Find(session, edited.Replaced.GetValueOrDefault(key, key)) : key => Find(session, key);

    private static IMajorRecordGetter? Find(ProjectSession session, FormKey key)
    {
        var kinds = ModelKinds.GetValue(session.Records.Kinds, all => [.. all.Where(k => k.Name is "ArmorAddon" or "Race" or "Armor" or "TextureSet" or "MaterialSwap" || k.Getter.IsAssignableTo(typeof(Fallout4.IAObjectModificationGetter)))]);
        return session.Records.ResolveAmong([key], kinds).GetValueOrDefault(key)?.Record;
    }

    // a Fallout 4 shape naming a material takes its textures from it, and its alpha from both, as Outfit Studio draws it
    private static NifShape WithMaterial(ProjectSession session, NifShape shape, ICollection<string>? read)
    {
        if (shape.Material is not { Length: > 0 } name)
        {
            return shape;
        }
        var path = name.Replace('\\', '/').TrimStart('/');
        path = path.StartsWith("materials/", StringComparison.OrdinalIgnoreCase) ? path : "Materials/" + path;
        read?.Add(path);
        if (Material(session, path) is not { } material)
        {
            return shape;
        }
        var textures = shape.Textures is [{ Length: > 0 }, ..] ? shape.Textures : [material.Diffuse ?? "", material.Normal ?? ""];
        var own = shape.Alpha;
        var alpha = own is null ? material.Alpha : new ShapeAlpha(own.Blend || material.Alpha.Blend, own.Test || material.Alpha.Test, own.Test ? own.Threshold : material.Alpha.Threshold);
        return shape with { Textures = textures, Alpha = alpha.Blend || alpha.Test ? alpha : null };
    }

    // each modlist's material files, read once however many shapes name them while kept; counted, as each is a few texture paths
    private static readonly ConditionalWeakTable<ModlistContext, ByteGenerations<string, Lazy<BgsmMaterial?>>> Materials = [];

    private static BgsmMaterial? Material(ProjectSession session, string path)
    {
        var materials = Materials.GetValue(session.Modlist, _ => new(2048, StringComparer.OrdinalIgnoreCase));
        if (materials.TryGet(path, out var kept))
        {
            return kept.Value;
        }
        var made = new Lazy<BgsmMaterial?>(() =>
        {
            using var stream = session.Modlist.ReadFile(path);
            return stream is null ? null : BgsmMaterial.Read(stream);
        });
        kept = materials.GetOrAdd(path, made);
        if (ReferenceEquals(kept, made))
        {
            materials.Charge(1);
        }
        return kept.Value;
    }

    /// <summary>A texture's path relative to the data folder.</summary>
    /// <param name="path">Relative to <c>Textures</c>, as a texture set names it.</param>
    public static string TexturePath(string path)
    {
        var relative = path.Replace('\\', '/').TrimStart('/');
        return relative.StartsWith("textures/", StringComparison.OrdinalIgnoreCase) ? relative : "Textures/" + relative;
    }

    /// <summary>A mesh's shapes with their textures, or why they cannot be read.</summary>
    /// <param name="session">The project, for the data folder.</param>
    /// <param name="file">The mesh.</param>
    public static ModelInfo Read(ProjectSession session, ModelFile file)
    {
        var shapes = new List<NifShape>();
        foreach (var mesh in new[] { file.Path }.Concat(file.Attachments))
        {
            if (ModFiles.Read(session.Modlist.Data, mesh, file.Mod) is null)
            {
                return new ModelInfo(file, shapes, new NotInDataFolder(mesh));
            }
            if (!Untrusted.Run(() => NifCache.Use(session.Modlist, mesh, NifShapes.Read, file.Mod)).TryGet(out var read, out var error))
            {
                return new ModelInfo(file, shapes, error);
            }
            shapes.AddRange(read!.Select(shape => WithMaterial(session, shape, null)));
        }
        return new ModelInfo(file, shapes, null);
    }
}
