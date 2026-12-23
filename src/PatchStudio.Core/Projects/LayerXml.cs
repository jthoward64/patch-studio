// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using Mutagen.Bethesda.Plugins;
using static PatchStudio.Core.Projects.ProjectXmlNames;

namespace PatchStudio.Core.Projects;

internal static class LayerXml
{
    /// <summary>The layer's file: for a generated layer its run and the name of its content, which must have one, for a BodySlide layer its choices, else its content too; the settings of a layer another program builds come first.</summary>
    public static XElement ToXml(RulesLayer layer) => new(
        Name("layer"),
        new XAttribute("id", layer.Id),
        new XAttribute("name", layer.Name),
        new XAttribute("target", layer.Target),
        LayerSettings.Elements(layer),
        layer.Run is { } run
            ? RunElement(run, ContentHash(layer) ?? throw new InvalidOperationException($"Layer {layer.Id}'s content has no name yet"))
            : layer.Outfits is { } outfits ? OutfitChoicesXml.ToXml(outfits)
            : Content(layer),
        layer.Mask.Count == 0
            ? null
            : new XElement(Name("mask"), layer.Mask.Select(m => new XElement(
                Name("entry"), new XAttribute("record", m.Record.ToString()), m.Change is { } change ? ChangeXml.ToXml(change) : null))));

    /// <summary>A generated layer's content, as <c>runs/&lt;hash&gt;.xml</c> holds it.</summary>
    public static XElement RunContentXml(RulesLayer layer) => new(Name("content"), Content(layer), layer.Held.Select(h => LayerFilesXml.ToXml(h.Name, h.Files)), layer.Run is { } run ? RunInputsXml.ToXml(run.Inputs) : null);

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<RulesLayer, string> Names = [];

    /// <summary>The name a generated layer's content is kept under, a hash of what it holds, once it was read from or written to a project folder;
    /// null before.</summary>
    public static string? ContentHash(RulesLayer layer) => Names.TryGetValue(layer, out var name) ? name : null;

    /// <summary>Notes the name the layer's content is kept under.</summary>
    public static void Named(RulesLayer layer, string name) => Names.AddOrUpdate(layer, name);

    /// <summary>The content hash a generated layer's file names; null for a layer made by hand.</summary>
    public static string? ContentOf(XElement element) => (string?)element.Element(Name("run"))?.Attribute("content");

    private static object?[] Content(RulesLayer layer) =>
    [
        layer.Created.Count == 0
            ? null
            : new XElement(Name("created"), layer.Created.Select(c => new XElement(
                Name("createRecord"), new XAttribute("type", c.RecordType), new XAttribute("record", c.Record.ToString()), new XAttribute("editorId", c.EditorId)))),
        new XElement(Name("rules"), layer.Rules.Select(r => new XElement(Name("rule"), RuleXml.ToXml(r)))),
    ];

    private static XElement RunElement(LayerRun run, string content) => new(
        Name("run"),
        new XAttribute("generator", run.Generator),
        new XAttribute("version", run.Version),
        new XAttribute("ran", run.Ran),
        new XAttribute("content", content),
        run.AllRecords ? new XAttribute("allRecords", true) : null,
        run.Settings.Count == 0
            ? null
            : new XElement(Name("settings"), run.Settings.OrderBy(s => s.Key, StringComparer.Ordinal).Select(s => s.Value is IReadOnlyList<Contract.TableRow> rows
                ? new XElement(Name("table"), new XAttribute("id", s.Key), rows.Select(r => new XElement(Name("row"), r.Cells.Select(c => new XElement(Name("cell"), c)))))
                : new XElement(Name("value"), new XAttribute("id", s.Key), s.Value))),
        run.Unfollowed.Count == 0
            ? null
            : new XElement(Name("unfollowed"), run.Unfollowed.Order(StringComparer.Ordinal).Select(g => new XElement(Name("group"), new XAttribute("id", g)))));

    private static LayerRun? RunOf(XElement run)
    {
        if (((string?)run.Attribute("generator"), (string?)run.Attribute("version"), (DateTimeOffset?)run.Attribute("ran")) is not ({ } generator, { } version, { } ran))
        {
            return null;
        }
        var settings = new Dictionary<string, object>(StringComparer.Ordinal);
        foreach (var setting in run.Element(Name("settings"))?.Elements() ?? [])
        {
            if ((string?)setting.Attribute("id") is not { } id)
            {
                continue;
            }
            settings[id] = setting.Name == Name("table")
                ? (IReadOnlyList<Contract.TableRow>)[.. setting.Elements(Name("row")).Select(r => new Contract.TableRow([.. r.Elements(Name("cell")).Select(c => c.Value)]))]
                : setting.Value;
        }
        return new LayerRun(generator, version, settings, ran)
        {
            AllRecords = (bool?)run.Attribute("allRecords") ?? false,
            Unfollowed = run.Element(Name("unfollowed"))?.Elements(Name("group")).Select(g => (string?)g.Attribute("id")).OfType<string>().ToHashSet(StringComparer.Ordinal)
                ?? [with(StringComparer.Ordinal)],
        };
    }

    /// <param name="element">The layer.</param>
    /// <param name="lenient">Whether a rule or created record that does not read is skipped, as in a file a newer version wrote; otherwise the layer does not read.</param>
    /// <param name="content">A generated layer's content, read from where the layer names it; null when it is not there.</param>
    /// <returns>Null when the layer does not read.</returns>
    /// <param name="carried">The records a generated layer stores, read from where the layer names its content.</param>
    public static RulesLayer? FromXml(XElement element, bool lenient, XElement? content = null, IReadOnlyList<Mutagen.Bethesda.Plugins.Records.IMajorRecordGetter>? carried = null)
    {
        if (((string?)element.Attribute("id"), (string?)element.Attribute("name"), (string?)element.Attribute("target")) is not ({ } id, { } name, { } target))
        {
            return null;
        }
        var mask = element.Element(Name("mask"))?.Elements(Name("entry")).Select(Masked).ToList() ?? [];
        var patching = element.Element(Name(MeshPatchingXml.Element)) is { } patched ? MeshPatchingXml.FromXml(patched) : null;
        var behaviors = element.Element(Name(BehaviorPatchingXml.Element)) is { } applied ? BehaviorPatchingXml.FromXml(applied) : null;
        var mark = element.Element(Name(DerivedLayerXml.Element));
        var derived = mark is null ? null : DerivedLayerXml.FromXml(mark);
        var picks = mark is null ? FieldPicks.Default : FieldPicksXml.FromXml(mark);
        var lod = element.Element(Name(LodSettingsXml.Element)) is { } distant ? LodSettingsXml.FromXml(distant) : null;
        var terrain = element.Element(Name(TerrainSettingsXml.Element)) is { } land ? TerrainSettingsXml.FromXml(land) : null;
        var grass = element.Element(Name(GrassSettingsXml.Element)) is { } grown ? GrassSettingsXml.FromXml(grown) : null;
        var lips = element.Element(Name(LipChoicesXml.Element)) is { } spoken ? LipChoicesXml.FromXml(spoken) : null;
        var voices = element.Element(Name(VoiceChoicesXml.Element)) is { } voiced ? VoiceChoicesXml.FromXml(voiced) : null;
        var faces = element.Element(Name(NpcFaceChoicesXml.Element)) is { } chosen ? NpcFaceChoicesXml.FromXml(chosen) : null;
        LayerRun? run = null;
        if (element.Element(Name("run")) is { } ran)
        {
            if ((run = RunOf(ran)) is null || content is null)
            {
                return null;
            }
            run = run with { Inputs = content.Element(Name("inputs")) is { } inputs ? RunInputsXml.FromXml(inputs) : RunInputs.None };
            element = content;
        }
        var outfits = element.Element(Name(OutfitChoicesXml.Element)) is { } choices ? OutfitChoicesXml.FromXml(choices) : null;
        var rules = element.Element(Name("rules"))?.Elements(Name("rule")).Select(RuleXml.FromXml).ToList() ?? [];
        var created = element.Element(Name("created"))?.Elements(Name("createRecord")).Select(Created).ToList() ?? [];
        return !lenient && (rules.Contains(null) || created.Contains(null) || mask.Contains(null))
            ? null
            : new RulesLayer(id, name, target, [.. rules.OfType<Contract.Rules.Rule>()], [.. created.OfType<CreateRecord>()]) { Run = run, Outfits = outfits, Faces = faces, Patching = patching, Behaviors = behaviors, Derived = derived, Picks = picks, Lod = lod, Terrain = terrain, Grass = grass, Lips = lips, Voices = voices, Mask = [.. mask.OfType<MaskEntry>()], Carried = carried ?? [] };
    }

    private static MaskEntry? Masked(XElement e)
    {
        if (!FormKey.TryFactory((string?)e.Attribute("record"), out var record))
        {
            return null;
        }
        if (e.Elements().FirstOrDefault() is not { } change)
        {
            return new MaskEntry(record);
        }
        return ChangeXml.FromXml(change) is { } read ? new MaskEntry(record, read) : null;
    }

    private static CreateRecord? Created(XElement e) =>
        (string?)e.Attribute("type") is { Length: > 0 } type && FormKey.TryFactory((string?)e.Attribute("record"), out var record) && (string?)e.Attribute("editorId") is { } editorId
            ? new CreateRecord(type, record, editorId)
            : null;
}
