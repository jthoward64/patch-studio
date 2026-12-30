// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;
using System.Reactive.Linq;
using System.Runtime.CompilerServices;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Assets.Swf;
using PatchStudio.Core.Caching;
using PatchStudio.Core.MeshShape;
using PatchStudio.Core.Inspection;
using PatchStudio.Core.NpcAppearance;
using PatchStudio.Core.NpcAppearance.Import;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using PatchStudio.Core.Records.Sets;
using PatchStudio.Resources;
using PatchStudio.Svg;
using PatchStudio.ViewModels.BodySlide;
using PatchStudio.ViewModels.Models;
using PatchStudio.ViewModels.Previews;
using PatchStudio.ViewModels.Projects.Filters;

namespace PatchStudio.ViewModels.Projects;

/// <summary>What the project's panels read of the session: records, previews, meshes, textures and icons, each off the UI thread.</summary>
/// <param name="opening">The project as it is open now, once it is.</param>
internal sealed class ProjectQueries(Func<Task<ProjectSession>> opening)
{
    // what was read of a session's modlist, gone with it
    private readonly ConditionalWeakTable<ProjectSession, ReadFiles> _read = [];

    private sealed class ReadFiles
    {
        // each generation half the budget, so at most thumbnails, the 3D view's textures and its drawn meshes 64 MB each, and movies and skin patterns 32 MB, are kept
        public TaskGenerations<(string Path, int Size), DdsImage?> Thumbnails { get; } = new(32L << 20, image => image?.Bgra.Length ?? 0);

        public TaskGenerations<string, RgbaImage?> DrawnTextures { get; } = new(32L << 20, image => image?.Rgba.Length ?? 0, StringComparer.OrdinalIgnoreCase);

        public TaskGenerations<(int Width, int Height), RgbaImage> Checkers { get; } = new(16L << 20, image => image.Rgba.Length);

        public TaskGenerations<(ModelFile File, bool Skin), IReadOnlyList<RenderPart>> Drawings { get; } = new(32L << 20, parts => parts.Sum(p => p.Bytes));

        public TaskGenerations<string, SwfMovie?> Movies { get; } = new(16L << 20, m => m?.Bytes ?? 0, StringComparer.OrdinalIgnoreCase);
    }

    public async Task<InspectedRecord> InspectAsync(RecordKind kind, RecordSummary record)
    {
        var session = await opening().ConfigureAwait(false);
        return await Task.Run(() =>
        {
            session.Contexts(kind, [record]);
            var layers = session.Layers(record.FormKey, Strings.EditsLayer);
            return RecordInspector.Read(session.Records.Data, kind, record, layers.Layers, layers.KeywordName, layers.Decided);
        }).ConfigureAwait(false);
    }

    public async Task<InspectedRecord> CompareAsync(RecordKind kind, RecordSummary record)
    {
        var session = await opening().ConfigureAwait(false);
        return await Task.Run(() =>
        {
            session.Contexts(kind, [record]);
            var layers = session.Layers(record.FormKey, Strings.EditsLayer, l => Formats.Format(Formats.CompareWith, DerivedLayerTexts.For(l).Name));
            var read = RecordInspector.Read(session.Records.Data, kind, record, layers.Layers, decided: layers.Decided) with { Offered = layers.Offered };
            var names = session.Resolved(read.Forms).ToDictionary(r => r.FormKey, r => r.Name is { Length: > 0 } name ? name : r.EditorId);
            return read.Named(f => names.GetValueOrDefault(f) ?? layers.KeywordName(f));
        }).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<ModelInfo>> ModelsAsync(RecordKind kind, RecordSummary record)
    {
        var session = await opening().ConfigureAwait(false);
        return await Task.Run(() => ModelAssets.Of(session, session.Contexts(kind, [record]).Single())).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<ModelFile>> MeshFilesAsync(RecordKind kind, RecordSummary record)
    {
        var session = await opening().ConfigureAwait(false);
        return await Task.Run(() => ModelAssets.Files(session, session.Contexts(kind, [record]).Single())).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<ModelFile>> BodyFilesAsync(RecordKind kind, RecordSummary record)
    {
        var session = await opening().ConfigureAwait(false);
        return await Task.Run(() => ModelAssets.Body(session, session.Contexts(kind, [record]).Single())).ConfigureAwait(false);
    }

    public async Task<ModelInfo> ModelAsync(ModelFile file)
    {
        var session = await opening().ConfigureAwait(false);
        return await Task.Run(() => ModelAssets.Read(session, file)).ConfigureAwait(false);
    }

    public async Task<ModlistOutfits> ModlistOutfitsAsync()
    {
        var session = await opening().ConfigureAwait(false);
        return await Task.Run(() => ModlistOutfits.Read(session)).ConfigureAwait(false);
    }

    /// <summary>The NPCs whose face more than one plugin gives, and the faces each can take.</summary>
    public async Task<NpcAppearance.ModlistNpcs> NpcsAsync()
    {
        var session = await opening().ConfigureAwait(false);
        return await Task.Run(() =>
        {
            var npcs = NpcOptionFinder.Find(session.Records);
            var donors = NpcDonors.Read(session.Records);
            var forms = npcs.SelectMany(n => n.Options.SelectMany(o => o.WillBeRace is { } race ? [o.Race, race] : Array.Empty<FormKey>()).Concat(n.Template is { } t ? [t] : []))
                .Concat(donors.Select(d => d.Race)).Distinct();
            var kind = session.Records.Kind("Npc");
            var catalog = session.Catalog(kind);
            var summaries = npcs.Select(n => catalog.Find(n.Npc)).OfType<RecordSummary>().ToDictionary(r => r.FormKey);
            return new NpcAppearance.ModlistNpcs(npcs, kind, summaries, FormNames.Of(session, forms), FaceFields.Of(session.Records.Data.Source.Release), donors);
        }).ConfigureAwait(false);
    }

    /// <summary>What an EasyNPC or NPC2 file's face choices come to in the modlist; null when the file is neither.</summary>
    public async Task<NpcImported?> NpcChoicesAsync(string path)
    {
        var session = await opening().ConfigureAwait(false);
        return await Task.Run(() => ImportedFaces.Read(path) is { } faces ? NpcChoiceImport.Resolve(session.Records, faces) : null).ConfigureAwait(false);
    }

    /// <summary>A face as one plugin gives an NPC, to draw: its FaceGen head from the mod that has it, and the body it is made for; null when the plugin has no such NPC.</summary>
    public async Task<(ModelFile? Head, IReadOnlyList<ModelFile> Body)?> NpcFaceAsync(FormKey face, ModKey plugin, string? faceGenMod)
    {
        var session = await opening().ConfigureAwait(false);
        return await Task.Run(() => NpcHeads.Of(session, face, plugin, faceGenMod)).ConfigureAwait(false);
    }

    /// <summary>The NPCs whose winning FaceGen mesh lacks a head part their winning record gives them.</summary>
    public async Task<IReadOnlySet<FormKey>> FaceGenMismatchesAsync()
    {
        var session = await opening().ConfigureAwait(false);
        return await Task.Run(IReadOnlySet<FormKey> () => session.Modlist.FaceGen().Mismatches.Select(m => m.Npc).ToHashSet()).ConfigureAwait(false);
    }

    /// <summary>What building the NPC Appearance layer would name on its log, worked out without building.</summary>
    public async Task<NpcAppearance.NpcWarnings> NpcWarningsAsync(string layer, CancellationToken cancel)
    {
        var session = await opening().ConfigureAwait(false);
        return await Task.Run(
            () =>
            {
                var problems = new NpcFaceBuild(session).Plan(layer, cancel).Problems;
                return NpcAppearance.NpcWarnings.Of(problems, FormNames.Of(session, Resources.ProblemText.Forms(problems)));
            },
            cancel).ConfigureAwait(false);
    }

    [SuppressMessage("Design", "CA1031", Justification = "A texture header that does not read leaves the shape untextured")]
    private static (int Width, int Height)? Untrusted(Func<(int Width, int Height)?> read)
    {
        try
        {
            return read();
        }
        catch (Exception)
        {
            return null;
        }
    }

    public async Task<IReadOnlyList<RenderPart>> RaysAsync(RecordKind kind, RecordSummary record, MaleFemaleGender sex)
    {
        var session = await opening().ConfigureAwait(false);
        return await Task.Run(() =>
        {
            var results = MeshShapeDebug.Results(session, session.Contexts(kind, [record]).Single(), sex);
            return (IReadOnlyList<RenderPart>)[.. MeshShapeRayMesh.Of(results.SelectMany(r => r.Hits ?? [])).Select(p =>
                new RenderPart(p.Beyond ? p.Part with { Shape = p.Part.Shape with { Alpha = new ShapeAlpha(true, false, 0) } } : p.Part, RayColour(p.Kind, p.Beyond), null))];
        }).ConfigureAwait(false);
    }

    // one pixel, blue green red alpha; a hit past the cloth at half alpha, so it shows through
    private static RgbaImage RayColour(RayKind kind, bool beyond)
    {
        var colour = RayColours.Of(kind);
        var alpha = beyond && kind != RayKind.Open ? (byte)128 : (byte)255;
        byte[] bgra = [colour.B, colour.G, colour.R, alpha];
        return RgbaImage.Of(new DdsImage(1, 1, bgra));
    }

    // meshes and textures come from the load order alone, so a mesh drawn once is drawn the same again, its parts the same objects
    /// <param name="file">The mesh.</param>
    /// <param name="skin">Whether skin is drawn with its own textures rather than a pattern standing in for it.</param>
    public async Task<IReadOnlyList<RenderPart>> DrawAsync(ModelFile file, bool skin = false)
    {
        var session = await opening().ConfigureAwait(false);
        return await _read.GetOrCreateValue(session).Drawings.Get(
            (file, skin), async key => await DrawnAsync(session, await Task.Run(() => ModelAssets.Geometry(session, key.File)).ConfigureAwait(false), key.Skin, key.File.Mod).ConfigureAwait(false)).ConfigureAwait(false);
    }

    /// <summary>Draws a mesh the data folder does not have, with textures from it.</summary>
    /// <param name="mesh">The mesh.</param>
    /// <param name="skin">As <see cref="DrawAsync(ModelFile, bool)"/> takes it.</param>
    public async Task<IReadOnlyList<RenderPart>> DrawAsync(byte[] mesh, bool skin)
    {
        var session = await opening().ConfigureAwait(false);
        return await DrawnAsync(session, await Task.Run(() => ModelAssets.GeometryOf(session, new MemoryStream(mesh))).ConfigureAwait(false), skin, null).ConfigureAwait(false);
    }

    private async Task<IReadOnlyList<RenderPart>> DrawnAsync(ProjectSession session, IReadOnlyList<MeshPart> parts, bool skin, string? mod) =>
        // shapes the game leaves undrawn, such as an author's hidden helper shell or ground plane, are not drawn either
        await Task.WhenAll(parts.Where(p => p.Shape.Drawn).Select(async part =>
        {
            // skin unasked for: a pattern the size of its texture stands in, whichever mesh carries it
            if (part.Shape.Skin && !skin)
            {
                var size = part.Shape.Textures is [{ Length: > 0 } texture, ..] ? await Task.Run(() => Untrusted(() => ModelAssets.TextureSize(session, texture, mod))).ConfigureAwait(false) : null;
                return new RenderPart(part, await CheckerAsync(session, size ?? (1024, 1024)).ConfigureAwait(false), null);
            }
            var diffuse = part.Shape.Textures is [{ Length: > 0 } d, ..] ? DrawnTexture(session, d, mod) : Task.FromResult<RgbaImage?>(null);
            var normal = part.Shape.Textures is [_, { Length: > 0 } n, ..] ? DrawnTexture(session, n, mod) : Task.FromResult<RgbaImage?>(null);
            var faceTint = part.Shape is { FaceTint: true, Textures: [_, _, _, _, _, _, { Length: > 0 } t, ..] } ? DrawnTexture(session, t, mod) : Task.FromResult<RgbaImage?>(null);
            var colour = await diffuse.ConfigureAwait(false) is { } found ? ShapeTints.Apply(found, await faceTint.ConfigureAwait(false), part.Shape.Tint) : null;
            return new RenderPart(part, colour, await normal.ConfigureAwait(false));
        })).ConfigureAwait(false);

    private Task<RgbaImage> CheckerAsync(ProjectSession session, (int Width, int Height) size) =>
        _read.GetOrCreateValue(session).Checkers.Get(size, s => Task.Run(() => RgbaImage.Of(TestPattern.Checker(s.Width, s.Height, 1024))));

    // a texture that is missing or does not decode, for whatever reason, leaves its shape untextured
    [SuppressMessage("Design", "CA1031", Justification = "Third-party texture data can fail to decode in any way; the shape is drawn without it")]
    private async Task<RgbaImage?> DrawnTexture(ProjectSession session, string path, string? mod)
    {
        try
        {
            return await _read.GetOrCreateValue(session).DrawnTextures.Get(
                mod is null ? path : $"{mod}>{path}", _ => Task.Run(() => ModelAssets.Texture(session, path, 1024, mod) is { } image ? RgbaImage.Of(image) : null)).ConfigureAwait(false);
        }
        catch (Exception)
        {
            return null;
        }
    }

    // thumbnails are small and repeat across shapes and records
    public async Task<DdsImage?> TextureAsync(string path, int maxSize)
    {
        var session = await opening().ConfigureAwait(false);
        return await _read.GetOrCreateValue(session).Thumbnails.Get(
            (path.ToUpperInvariant(), maxSize), _ => Task.Run(() => ModelAssets.Texture(session, path, maxSize))).ConfigureAwait(false);
    }

    // icon files are few and shared by many records
    public async Task<SwfMovie?> MovieAsync(string path)
    {
        var session = await opening().ConfigureAwait(false);
        return await _read.GetOrCreateValue(session).Movies.Get(path, key => Task.Run(() => IconAssets.Movie(session, key))).ConfigureAwait(false);
    }

    public async Task<SvgPicture?> SvgAsync(string path)
    {
        var session = await opening().ConfigureAwait(false);
        return await Task.Run(() => IconAssets.Svg(session, path) is { } svg ? SvgPicture.Draw(svg) : null).ConfigureAwait(false);
    }

    // one texture is viewed at a time, so it is not kept
    public async Task<DdsImage?> FullTextureAsync(string path)
    {
        var session = await opening().ConfigureAwait(false);
        return await Task.Run(() => ModelAssets.Texture(session, path)).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<OutfitGroup>> OutfitsAsync()
    {
        var session = await opening().ConfigureAwait(false);
        return await Task.Run(() => Outfits.Of(session)).ConfigureAwait(false);
    }

    public async Task<RecordPreviews> PreviewAsync(RecordKind kind, RecordSummary record)
    {
        var session = await opening().ConfigureAwait(false);
        return await Task.Run(() =>
        {
            session.Contexts(kind, [record]);
            var card = RecordCard.Of(session, record);
            return new RecordPreviews(session.Patchers.Previews.Any(p => p.Info.RecordTypes.Contains(kind.Name)), session.Previews(record.FormKey), card?.Card, card?.Keywords);
        }).ConfigureAwait(false);
    }

    public async Task<IReadOnlySet<FormKey>> SameMeshesAsync(RecordKind kind, IReadOnlyList<RecordSummary> records, bool textures)
    {
        var session = await opening().ConfigureAwait(false);
        return await Task.Run(() => SameMeshes.As(session.Records, kind, records, textures)).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<ArmorSet>> SameSetAsync(IReadOnlyList<RecordSummary> armors)
    {
        var session = await opening().ConfigureAwait(false);
        return await Task.Run(() => ArmorSets.Of(session.Records, session.Modlist.ModOf, armors)).ConfigureAwait(false);
    }

    public async Task<RecordFacts> FactsAsync(RecordKind kind, IReadOnlyList<RecordSummary> records, CancellationToken cancel)
    {
        var session = await opening().ConfigureAwait(false);
        return await Task.Run(() => session.FactsOn(kind, records, cancel), cancel).ConfigureAwait(false);
    }

    public async Task<IReadOnlySet<FormKey>> LayerRecordsAsync(string layer)
    {
        var session = await opening().ConfigureAwait(false);
        return await Task.Run(() => session.ContentOf(layer).Records).ConfigureAwait(false);
    }

    public async Task<IReadOnlySet<FormKey>> PoorFitAsync(RecordKind kind, IReadOnlyList<RecordSummary> records, MaleFemaleGender sex, CancellationToken cancel)
    {
        var session = await opening().ConfigureAwait(false);
        return await Task.Run(() => PoorFit.Among(session, kind, records, sex, cancel), cancel).ConfigureAwait(false);
    }

    /// <summary>What the record list's filters ask of the session.</summary>
    /// <param name="meshShape">Whether the session measures mesh shape.</param>
    public FilterLookups Filters(bool meshShape) => new(SameMeshesAsync, SameSetAsync, OutfitsAsync, RacesAsync, FactsAsync, LayerRecordsAsync, meshShape ? PoorFitAsync : null);

    public async Task<IReadOnlyList<IRecordContext>> ListedAsync(RecordKind kind, IReadOnlyList<RecordSummary> records)
    {
        var session = await opening().ConfigureAwait(false);
        return await Task.Run(() => session.Listed(kind, records)).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<IReadOnlyList<FormKey>>> StacksAsync(RecordKind kind, IReadOnlyList<RecordSummary> records, bool textures)
    {
        var session = await opening().ConfigureAwait(false);
        return await Task.Run(() => SameMeshes.Stacks(session.Records, kind, records, textures)).ConfigureAwait(false);
    }

    public async Task<RaceSupport> RacesAsync(RecordKind kind, IReadOnlyList<RecordSummary> records)
    {
        var session = await opening().ConfigureAwait(false);
        return await Task.Run(() => ArmorRaces.Of(session.Records, kind, records)).ConfigureAwait(false);
    }

    public async Task<RecordCatalog> ReadAsync(RecordKind kind)
    {
        var session = await opening().ConfigureAwait(false);
        return await Task.Run(() => session.Catalog(kind)).ConfigureAwait(false);
    }
}
