// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using PatchStudio.Contract.Projects;

namespace PatchStudio.Patchers.Health;

/// <summary>Tool layers in an order or with settings that leave out what another tool makes.</summary>
internal sealed class ToolLayersCheck : IHealthCheck
{
    /// <summary>DynDOLOD's option for grass LOD, as its presets name it.</summary>
    internal const string Grass = "DoGrass";

    public HealthCheckInfo Info { get; } = new("tools", Strings.CheckToolsName, Strings.CheckToolsDescription, Kinds: new Dictionary<string, string>
    {
        ["PgPatcherBelowBodySlide"] = Strings.KindPgPatcherBelowBodySlide,
        ["GrassCacheAbove"] = Strings.KindGrassCacheAbove,
        ["LodGrassOff"] = Strings.KindLodGrassOff,
        ["LodGrassNoCache"] = Strings.KindLodGrassNoCache,
        ["LodTwice"] = Strings.KindLodTwice,
        ["LodliteNoPlugin"] = Strings.KindLodliteNoPlugin,
    });

    public bool Live => true;

    public HealthResult Run(HealthAsk ask)
    {
        ArgumentNullException.ThrowIfNull(ask);
        var layers = ask.Project.Layers.Where(l => l.Enabled).ToList();
        var cached = ask.Modlist.FilesUnder("grass").Any(f => f.EndsWith(".cgid", StringComparison.OrdinalIgnoreCase));
        List<Finding> findings = [];
        // PGPatcher patches the meshes BodySlide builds only from above it
        foreach (var (at, mesh) in layers.Index().Where(l => l.Item.Tool == ToolKind.PgPatcher))
        {
            if (layers.Skip(at + 1).FirstOrDefault(l => l.Tool == ToolKind.BodySlide) is { } bodies)
            {
                findings.Add(new(HealthLevel.Warning, "PgPatcherBelowBodySlide", new PatcherText(Strings.FormatPgPatcherBelowBodySlide(mesh.Name, bodies.Name)),
                    [new LayerSubject(mesh.Id), new LayerSubject(bodies.Id)], new MoveLayer(mesh.Id, bodies.Id, true)));
            }
        }
        foreach (var (at, lod) in layers.Index().Where(l => l.Item.Tool == ToolKind.DynDolod))
        {
            var grass = lod.Lod?.Options.GetValueOrDefault(Grass);
            var caches = layers.Index().Where(l => l.Item.Tool == ToolKind.GrassCache).ToList();
            var below = cached || caches.Any(c => c.Index < at);
            if (grass != "0" && caches.FirstOrDefault(c => c.Index > at).Item is { } above)
            {
                findings.Add(new(HealthLevel.Warning, "GrassCacheAbove", new PatcherText(Strings.FormatGrassCacheAbove(above.Name, lod.Name)),
                    [new LayerSubject(above.Id), new LayerSubject(lod.Id)], new MoveLayer(above.Id, lod.Id, false)));
            }
            else if (grass == "0" && below)
            {
                findings.Add(new(HealthLevel.Warning, "LodGrassOff", new PatcherText(Strings.FormatLodGrassOff(lod.Name)), [new LayerSubject(lod.Id)],
                    new OpenLayerSettings(lod.Id, Grass)));
            }
            else if (grass == "1" && !below)
            {
                findings.Add(new(HealthLevel.Warning, "LodGrassNoCache", new PatcherText(Strings.FormatLodGrassNoCache(lod.Name)), [new LayerSubject(lod.Id)],
                    new AddToolLayer(ToolKind.GrassCache)));
            }
        }
        foreach (var lod in layers.Where(l => l.Tool == ToolKind.Lodlite))
        {
            findings.AddRange(layers.Where(l => l.Tool is ToolKind.DynDolod or ToolKind.XLodGen).Select(other =>
                new Finding(HealthLevel.Warning, "LodTwice", new PatcherText(Strings.FormatLodTwice(lod.Name, other.Name)), [new LayerSubject(lod.Id), new LayerSubject(other.Id)])));
            if (!ask.Modlist.ExtenderPlugins.Any(p => p.Name.Equals("lodlite.dll", StringComparison.OrdinalIgnoreCase)))
            {
                findings.Add(new(HealthLevel.Warning, "LodliteNoPlugin", new PatcherText(Strings.FormatLodliteNoPlugin(lod.Name)), [new LayerSubject(lod.Id)]));
            }
        }
        return findings.Count == 0 ? HealthResult.Ok(Strings.CheckToolsOk) : new HealthResult(Strings.CheckToolsFound, findings);
    }
}
