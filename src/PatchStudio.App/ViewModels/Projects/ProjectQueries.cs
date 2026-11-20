// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;
using System.Reactive.Linq;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Assets.Swf;
using PatchStudio.Core.Caching;
using PatchStudio.Core.Coverage;
using PatchStudio.Core.Inspection;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Models;
using PatchStudio.ViewModels.Previews;
using PatchStudio.ViewModels.Projects.Filters;

namespace PatchStudio.ViewModels.Projects;

/// <summary>What the project's panels read of the session: records, previews, meshes, textures and icons, each off the UI thread.</summary>
/// <param name="opening">The project, once open.</param>
internal sealed class ProjectQueries(Task<ProjectSession> opening)
{
    // each generation half the budget, so at most thumbnails, the 3D view's textures and its drawn meshes 64 MB each, and movies and skin patterns 32 MB, are kept
    private readonly TaskGenerations<(string Path, int Size), DdsImage?> _thumbnails = new(32L << 20, image => image?.Bgra.Length ?? 0);
    private readonly TaskGenerations<string, RgbaImage?> _drawnTextures = new(32L << 20, image => image?.Rgba.Length ?? 0, StringComparer.OrdinalIgnoreCase);
    private readonly TaskGenerations<(int Width, int Height), RgbaImage> _checkers = new(16L << 20, image => image.Rgba.Length);
    private readonly TaskGenerations<ModelFile, IReadOnlyList<RenderPart>> _drawings = new(32L << 20, parts => parts.Sum(p => p.Bytes));
    private readonly TaskGenerations<string, SwfMovie?> _movies = new(16L << 20, m => m?.Bytes ?? 0, StringComparer.OrdinalIgnoreCase);

    public async Task<InspectedRecord> InspectAsync(RecordKind kind, RecordSummary record)
    {
        var session = await opening.ConfigureAwait(false);
        return await Task.Run(() =>
        {
            session.Contexts(kind, [record]);
            var layers = session.Layers(record.FormKey, Strings.EditsLayer);
            return RecordInspector.Read(session.Records.Data, kind, record, layers.Layers, layers.KeywordName);
        }).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<ModelInfo>> ModelsAsync(RecordKind kind, RecordSummary record)
    {
        var session = await opening.ConfigureAwait(false);
        return await Task.Run(() => ModelAssets.Of(session, session.Contexts(kind, [record]).Single())).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<ModelFile>> MeshFilesAsync(RecordKind kind, RecordSummary record)
    {
        var session = await opening.ConfigureAwait(false);
        return await Task.Run(() => ModelAssets.Files(session, session.Contexts(kind, [record]).Single())).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<ModelFile>> BodyFilesAsync(RecordKind kind, RecordSummary record)
    {
        var session = await opening.ConfigureAwait(false);
        return await Task.Run(() => ModelAssets.Body(session, session.Contexts(kind, [record]).Single())).ConfigureAwait(false);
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
        var session = await opening.ConfigureAwait(false);
        return await Task.Run(() =>
        {
            var results = CoverageDebug.Results(session, session.Contexts(kind, [record]).Single(), sex);
            return (IReadOnlyList<RenderPart>)[.. CoverageRayMesh.Of(results.SelectMany(r => r.Hits ?? [])).Select(p =>
                new RenderPart(p.Beyond ? p.Part with { Shape = p.Part.Shape with { Alpha = new ShapeAlpha(true, false, 0) } } : p.Part, RayColour(p.Kind, p.Beyond), null))];
        }).ConfigureAwait(false);
    }

    // one pixel, blue green red alpha; past the cloth at half alpha, so it shows through
    private static RgbaImage RayColour(RayKind kind, bool beyond)
    {
        var alpha = beyond ? (byte)128 : (byte)255;
        byte[] bgra = kind switch
        {
            RayKind.Blocked => [110, 200, 80, alpha],
            RayKind.SeeThrough => [60, 200, 230, alpha],
            _ => [70, 70, 220, 255],
        };
        return RgbaImage.Of(new DdsImage(1, 1, bgra));
    }

    // meshes and textures come from the load order alone, so a mesh drawn once is drawn the same again, its parts the same objects
    public Task<IReadOnlyList<RenderPart>> DrawAsync(ModelFile file) =>
        _drawings.Get(file, async key =>
        {
            var session = await opening.ConfigureAwait(false);
            var parts = await Task.Run(() => ModelAssets.Geometry(session, key)).ConfigureAwait(false);
            return await Task.WhenAll(parts.Select(async part =>
            {
                // skin is never shown: a pattern the size of its texture stands in, whichever mesh carries it
                if (part.Shape.Skin)
                {
                    var size = part.Shape.Textures is [{ Length: > 0 } skin, ..] ? await Task.Run(() => Untrusted(() => ModelAssets.TextureSize(session, skin))).ConfigureAwait(false) : null;
                    return new RenderPart(part, await CheckerAsync(size ?? (1024, 1024)).ConfigureAwait(false), null);
                }
                var diffuse = part.Shape.Textures is [{ Length: > 0 } d, ..] ? DrawnTexture(d) : Task.FromResult<RgbaImage?>(null);
                var normal = part.Shape.Textures is [_, { Length: > 0 } n, ..] ? DrawnTexture(n) : Task.FromResult<RgbaImage?>(null);
                return new RenderPart(part, await diffuse.ConfigureAwait(false), await normal.ConfigureAwait(false));
            })).ConfigureAwait(false);
        });

    private Task<RgbaImage> CheckerAsync((int Width, int Height) size) =>
        _checkers.Get(size, s => Task.Run(() => RgbaImage.Of(TestPattern.Checker(s.Width, s.Height, 1024))));

    // a texture that is missing or does not decode, for whatever reason, leaves its shape untextured
    [SuppressMessage("Design", "CA1031", Justification = "Third-party texture data can fail to decode in any way; the shape is drawn without it")]
    private async Task<RgbaImage?> DrawnTexture(string path)
    {
        try
        {
            return await _drawnTextures.Get(path, async key =>
            {
                var session = await opening.ConfigureAwait(false);
                return await Task.Run(() => ModelAssets.Texture(session, key, 1024) is { } image ? RgbaImage.Of(image) : null).ConfigureAwait(false);
            }).ConfigureAwait(false);
        }
        catch (Exception)
        {
            return null;
        }
    }

    // thumbnails are small and repeat across shapes and records
    public Task<DdsImage?> TextureAsync(string path, int maxSize) =>
        _thumbnails.Get((path.ToUpperInvariant(), maxSize), async _ =>
        {
            var session = await opening.ConfigureAwait(false);
            return await Task.Run(() => ModelAssets.Texture(session, path, maxSize)).ConfigureAwait(false);
        });

    // icon files are few and shared by many records
    public Task<SwfMovie?> MovieAsync(string path) =>
        _movies.Get(path, async key =>
        {
            var session = await opening.ConfigureAwait(false);
            return await Task.Run(() => IconAssets.Movie(session, key)).ConfigureAwait(false);
        });

    public async Task<string?> SvgAsync(string path)
    {
        var session = await opening.ConfigureAwait(false);
        return await Task.Run(() => IconAssets.Svg(session, path)).ConfigureAwait(false);
    }

    // one texture is viewed at a time, so it is not kept
    public async Task<DdsImage?> FullTextureAsync(string path)
    {
        var session = await opening.ConfigureAwait(false);
        return await Task.Run(() => ModelAssets.Texture(session, path)).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<OutfitGroup>> OutfitsAsync()
    {
        var session = await opening.ConfigureAwait(false);
        return await Task.Run(() => Outfits.Of(session)).ConfigureAwait(false);
    }

    public async Task<RecordPreviews> PreviewAsync(RecordKind kind, RecordSummary record)
    {
        var session = await opening.ConfigureAwait(false);
        return await Task.Run(() =>
        {
            session.Contexts(kind, [record]);
            return new RecordPreviews(session.Patchers.Previews.Any(p => p.Info.RecordTypes.Contains(kind.Name)), session.Previews(record.FormKey), RecordCard.Of(session, record));
        }).ConfigureAwait(false);
    }

    public async Task<IReadOnlySet<FormKey>> SameMeshesAsync(RecordKind kind, IReadOnlyList<RecordSummary> records, bool textures)
    {
        var session = await opening.ConfigureAwait(false);
        return await Task.Run(() => SameMeshes.As(session.Records, kind, records, textures)).ConfigureAwait(false);
    }

    public async Task<IReadOnlySet<FormKey>> ChangedByAsync(RecordKind kind, IReadOnlyList<RecordSummary> records, string framework)
    {
        var session = await opening.ConfigureAwait(false);
        return await Task.Run(() => session.ChangedBy(kind, records, framework)).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<string>> KeywordsAsync(RecordKind kind)
    {
        var session = await opening.ConfigureAwait(false);
        return await Task.Run(() => session.KeywordsUsedOn(kind.Name)).ConfigureAwait(false);
    }

    public async Task<IReadOnlySet<FormKey>> PassingAsync(RecordKind kind, IReadOnlyList<RecordSummary> records, RuleFilter filter)
    {
        var session = await opening.ConfigureAwait(false);
        return await Task.Run(() => session.Passing(kind, records, filter)).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<TraitGroup>> TraitGroupsAsync(RecordKind kind, IReadOnlyList<RecordSummary> records)
    {
        var session = await opening.ConfigureAwait(false);
        return await Task.Run(() => session.TraitGroupsOn(kind, records)).ConfigureAwait(false);
    }

    public async Task<IReadOnlySet<FormKey>> WithTraitOfAsync(RecordKind kind, IReadOnlyList<RecordSummary> records, string group)
    {
        var session = await opening.ConfigureAwait(false);
        return await Task.Run(() => session.WithTraitOf(kind, records, group)).ConfigureAwait(false);
    }

    /// <summary>What the record list's filters ask of the session.</summary>
    public FilterLookups Filters => new(SameMeshesAsync, OutfitsAsync, RacesAsync, ChangedByAsync, KeywordsAsync, PassingAsync, TraitGroupsAsync, WithTraitOfAsync);

    public async Task<IReadOnlyList<IRecordContext>> ListedAsync(RecordKind kind, IReadOnlyList<RecordSummary> records)
    {
        var session = await opening.ConfigureAwait(false);
        return await Task.Run(() => session.Listed(kind, records)).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<IReadOnlyList<FormKey>>> StacksAsync(RecordKind kind, IReadOnlyList<RecordSummary> records, bool textures)
    {
        var session = await opening.ConfigureAwait(false);
        return await Task.Run(() => SameMeshes.Stacks(session.Records, kind, records, textures)).ConfigureAwait(false);
    }

    public async Task<RaceSupport> RacesAsync(RecordKind kind, IReadOnlyList<RecordSummary> records)
    {
        var session = await opening.ConfigureAwait(false);
        return await Task.Run(() => ArmorRaces.Of(session.Records, kind, records)).ConfigureAwait(false);
    }

    public async Task<RecordCatalog> ReadAsync(RecordKind kind)
    {
        var session = await opening.ConfigureAwait(false);
        return await Task.Run(() => session.Catalog(kind)).ConfigureAwait(false);
    }
}
