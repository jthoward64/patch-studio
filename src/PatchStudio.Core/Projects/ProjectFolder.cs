// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using PatchStudio.Core.Documents;
using static PatchStudio.Core.Projects.ProjectXmlNames;

namespace PatchStudio.Core.Projects;

/// <summary>Reads and writes a project as a folder: <c>project.xml</c>, a file per layer in <c>layers/</c>, <c>ids.xml</c>, <c>annotations.xml</c> and <c>dismissals.xml</c>.</summary>
public static class ProjectFolder
{
    public const string ManifestFile = "project.xml";

    private const string LayersFolder = "layers";

    private const string RunsFolder = "runs";

    private const string IdsFile = "ids.xml";

    private const string AnnotationsFile = "annotations.xml";

    private const string DismissalsFile = "dismissals.xml";

    private static readonly XmlFormat Manifest = Format("project", "project.xsd");

    private static readonly XmlFormat Layer = Format("layer", "layer.xsd");

    private static readonly XmlFormat RunContent = Format("content", "layer.xsd");

    private static readonly XmlFormat Ids = Format("ids", "ids.xsd");

    private static readonly XmlFormat Annotations = Format("annotations", "annotations.xsd");

    private static readonly XmlFormat Dismissals = Format("dismissals", "dismissals.xsd");

    /// <summary>Whether the folder holds a project.</summary>
    public static bool IsProject(string folder) => File.Exists(Path.Combine(folder, ManifestFile));

    /// <returns>A problem when the folder is not a project this version can read; read-only when a newer version wrote any of its files.</returns>
    public static Result<LoadedProject> Load(string folder) =>
        IsProject(folder) ? Manifest.Load(Path.Combine(folder, ManifestFile)).Then(manifest => Read(folder, manifest)) : new NotAProject(folder);

    // a newer version's file is not checked against the schema, so what does not read in it is skipped
    private static Result<LoadedProject> Read(string folder, LoadedXml manifest)
    {
        var path = Path.Combine(folder, ManifestFile);
        var newer = manifest.FromNewerVersion;
        if (ManifestXml.FromXml(manifest.Root, newer, Path.GetFileName(Path.TrimEndingDirectorySeparator(folder))) is not { } project)
        {
            return new UnreadablePart(path, DocumentPart.ProjectModlist);
        }
        var layers = new List<RulesLayer>();
        foreach (var id in StackOrder.Layers(project.Stack).Select(l => l.Layer).Distinct(StringComparer.Ordinal))
        {
            var file = LayerPath(folder, id);
            if (!File.Exists(file))
            {
                return new UnreadablePart(file, DocumentPart.ProjectLayer);
            }
            if (!Layer.Load(file).TryGet(out var loaded, out var problem))
            {
                return problem;
            }
            newer |= loaded.FromNewerVersion;
            XElement? content = null;
            if (LayerXml.ContentOf(loaded.Root) is { } hash)
            {
                var run = RunPath(folder, hash);
                if (!File.Exists(run))
                {
                    return new UnreadablePart(run, DocumentPart.ProjectLayer);
                }
                if (!RunContent.Load(run).TryGet(out var read, out var unread))
                {
                    return unread;
                }
                (content, newer) = (read.Root, newer | read.FromNewerVersion);
            }
            var carried = LayerXml.ContentOf(loaded.Root) is { } stored && Directory.Exists(RecordsPath(folder, stored)) ? StoredRecords.Read(RecordsPath(folder, stored)) : null;
            if (LayerXml.FromXml(loaded.Root, loaded.FromNewerVersion, content, carried) is not { } layer || layer.Id != id)
            {
                return new UnreadablePart(file, DocumentPart.ProjectAction);
            }
            layers.Add(LayerXml.ContentOf(loaded.Root) is { } held ? layer with { Files = LayerFiles.Read(FilesPath(RunPath(folder, held))) } : layer);
        }
        var registry = IdRegistry.Empty;
        var ids = Path.Combine(folder, IdsFile);
        if (File.Exists(ids))
        {
            if (!Ids.Load(ids).TryGet(out var loaded, out var problem))
            {
                return problem;
            }
            newer |= loaded.FromNewerVersion;
            registry = IdsXml.FromXml(loaded.Root);
        }
        IReadOnlyDictionary<Mutagen.Bethesda.Plugins.FormKey, FlagKind> flags = new Dictionary<Mutagen.Bethesda.Plugins.FormKey, FlagKind>();
        var annotations = Path.Combine(folder, AnnotationsFile);
        if (File.Exists(annotations))
        {
            if (!Annotations.Load(annotations).TryGet(out var loaded, out var problem))
            {
                return problem;
            }
            newer |= loaded.FromNewerVersion;
            flags = AnnotationsXml.FromXml(loaded.Root);
        }
        IReadOnlyDictionary<Mutagen.Bethesda.Plugins.FormKey, IReadOnlySet<string>> dismissals = new Dictionary<Mutagen.Bethesda.Plugins.FormKey, IReadOnlySet<string>>();
        var dismissed = Path.Combine(folder, DismissalsFile);
        if (File.Exists(dismissed))
        {
            if (!Dismissals.Load(dismissed).TryGet(out var loaded, out var problem))
            {
                return problem;
            }
            newer |= loaded.FromNewerVersion;
            dismissals = DismissalsXml.FromXml(loaded.Root);
        }
        return Result.Ok(new LoadedProject(project with { Layers = layers, Ids = registry, Flags = flags, Dismissals = dismissals }, newer));
    }

    /// <summary>Writes the project into the folder, creating it, and removes the files of layers it no longer holds and run content no layer
    /// names; a generated layer's content is written once, under its hash.</summary>
    /// <exception cref="ProblemException">With <see cref="WrittenByNewer"/>: a file in the folder was written by a newer version; nothing is written.</exception>
    public static void Save(string folder, Project project)
    {
        var layers = Path.Combine(folder, LayersFolder);
        var stale = Directory.Exists(layers)
            ? Directory.EnumerateFiles(layers, "*.xml").Where(f => project.Layers.All(l => !string.Equals(LayerPath(folder, l.Id), f, StringComparison.Ordinal))).ToList()
            : [];
        var contents = project.Layers.Where(l => l.Run is not null).Select(l => (Layer: l, Path: RunPath(folder, LayerXml.ContentHash(l))))
            .DistinctBy(c => c.Path, StringComparer.Ordinal).ToList();
        var runs = Path.Combine(folder, RunsFolder);
        var unused = Directory.Exists(runs)
            ? Directory.EnumerateFiles(runs, "*.xml").Where(f => contents.All(c => !string.Equals(c.Path, f, StringComparison.Ordinal))).ToList()
            : [];
        stale.AddRange(unused);
        var unusedRecords = Directory.Exists(runs)
            ? Directory.EnumerateDirectories(runs).Where(d => contents.All(c => !string.Equals(Path.ChangeExtension(c.Path, null), d, StringComparison.Ordinal))).ToList()
            : [];
        string[] written = [Path.Combine(folder, ManifestFile), Path.Combine(folder, IdsFile), Path.Combine(folder, AnnotationsFile), Path.Combine(folder, DismissalsFile), .. project.Layers.Select(l => LayerPath(folder, l.Id)), .. stale];
        if (written.FirstOrDefault(XmlFormat.FromNewer) is { } newer)
        {
            throw new ProblemException(new WrittenByNewer(newer));
        }
        foreach (var (layer, path) in contents.Where(c => !File.Exists(c.Path)))
        {
            XmlFormat.Save(path, LayerXml.RunContentXml(layer));
        }
        foreach (var (layer, path) in contents.Where(c => c.Layer.Carried.Count > 0 && !Directory.Exists(Path.ChangeExtension(c.Path, null))))
        {
            StoredRecords.Write(layer.Carried, Path.ChangeExtension(path, null));
        }
        foreach (var (layer, path) in contents.Where(c => c.Layer.Files.Count > 0 && !Directory.Exists(FilesPath(c.Path))))
        {
            LayerFiles.Write(layer.Files, FilesPath(path));
        }
        foreach (var layer in project.Layers)
        {
            XmlFormat.Save(LayerPath(folder, layer.Id), LayerXml.ToXml(layer));
        }
        XmlFormat.Save(Path.Combine(folder, IdsFile), IdsXml.ToXml(project.Ids));
        XmlFormat.Save(Path.Combine(folder, AnnotationsFile), AnnotationsXml.ToXml(project.Flags));
        XmlFormat.Save(Path.Combine(folder, DismissalsFile), DismissalsXml.ToXml(project.Dismissals));
        XmlFormat.Save(Path.Combine(folder, ManifestFile), ManifestXml.ToXml(project));
        foreach (var file in stale)
        {
            File.Delete(file);
        }
        foreach (var records in unusedRecords)
        {
            Directory.Delete(records, recursive: true);
        }
    }

    private static string LayerPath(string folder, string id) => Path.Combine(folder, LayersFolder, id + ".xml");

    private static string RunPath(string folder, string hash) => Path.Combine(folder, RunsFolder, hash + ".xml");

    // beside a run's stored records
    private static string FilesPath(string run) => Path.Combine(Path.ChangeExtension(run, null), "files");

    private static string RecordsPath(string folder, string hash) => Path.Combine(folder, RunsFolder, hash);

    private static XmlFormat Format(string root, string schema) =>
        new(Name(root), XmlSchemas.FromResource(typeof(ProjectFolder).Assembly, $"PatchStudio.Core.Projects.{schema}"));
}
