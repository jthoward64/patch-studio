// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using PatchStudio.Contract.Projects;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Health;

/// <summary>BodySlide's outfits as built into the modlist outside any project: meshes no mod gives, and what BodySlide leaves aside.</summary>
internal sealed class BodySlideCheck : IHealthCheck
{
    private const int Shown = 5;

    public HealthCheckInfo Info { get; } = new("bodyslide", Strings.CheckBodySlideName, Strings.CheckBodySlideDescription, Kinds: new Dictionary<string, string>
    {
        ["MeshMissing"] = Strings.KindBodySlideMissing,
        ["MeshShipped"] = Strings.KindBodySlideShipped,
        ["NoSource"] = Strings.KindBodySlideNoSource,
        ["Leftovers"] = Strings.KindBodySlideLeftovers,
    });

    public bool Live => true;

    public HealthResult Run(HealthAsk ask)
    {
        ArgumentNullException.ThrowIfNull(ask);
        if (ask.Modlist.BodySlideBuilds() is not { } built || built is { OutputMods: [], Missing: [], Shipped: [], NoSource: [] })
        {
            return HealthResult.Ok(Strings.CheckBodySlideNone);
        }
        Subject[] mod = [.. built.OutputMods.Select(m => new ModSubject(m))];
        var noLayer = !ask.Project.Layers.Any(l => l.Tool == ToolKind.BodySlide);
        List<Finding> findings = [];
        if (built.Missing.Count > 0)
        {
            findings.Add(new(HealthLevel.Warning, "MeshMissing", new PatcherText(Strings.FormatBodySlideMissing(built.Missing.Count, Names(built.Missing))), mod,
                noLayer ? new AddToolLayer(ToolKind.BodySlide) : null));
        }
        if (built.Shipped.Count > 0)
        {
            findings.Add(new(HealthLevel.Info, "MeshShipped", new PatcherText(Strings.FormatBodySlideShipped(built.Shipped.Count, Names(built.Shipped))), mod,
                noLayer ? new AddToolLayer(ToolKind.BodySlide) : null));
        }
        if (built.NoSource.Count > 0)
        {
            findings.Add(new(HealthLevel.Info, "NoSource", new PatcherText(Strings.FormatBodySlideNoSource(built.NoSource.Count, Names(built.NoSource))), []));
        }
        if (built.Leftovers.Count > 0)
        {
            findings.Add(new(HealthLevel.Info, "Leftovers", new PatcherText(Strings.FormatBodySlideLeftovers(built.Leftovers.Count, Punctuation.List(built.OutputMods), Punctuation.Shortened([.. built.Leftovers], Shown))),
                [.. mod, .. built.Leftovers.Select(l => new FileSubject(l))]));
        }
        return new HealthResult(built.Missing.Count > 0 ? Strings.CheckBodySlideFound : Strings.CheckBodySlideOk, findings);
    }

    private static string Names(IReadOnlyList<BodySlideOutput> outputs) => Punctuation.Shortened([.. outputs.Select(o => o.Outfits[0])], Shown);
}
