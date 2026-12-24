// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using PatchStudio.Core.Documents;
using static PatchStudio.Core.Projects.ProjectXmlNames;

namespace PatchStudio.Core.Projects;

/// <summary>Reads and writes a project as a folder: <c>project.xml</c>, a file per layer in <c>layers/</c>, <c>ids.xml</c>, <c>annotations.xml</c>, <c>dismissals.xml</c> and <c>acknowledgements.xml</c>.</summary>
public static class ProjectFolder
{
    public const string ManifestFile = "project.xml";

    private const string LayersFolder = "layers";

    internal const string RunsFolder = "runs";

    private const string IdsFile = "ids.xml";

    private const string AnnotationsFile = "annotations.xml";

    private const string DismissalsFile = "dismissals.xml";
    private const string AcknowledgementsFile = "acknowledgements.xml";

    private static readonly XmlFormat Manifest = Format("project", "project.xsd");

    private static readonly XmlFormat Layer = Format("layer", "layer.xsd");

    private static readonly XmlFormat RunContent = Format("content", "layer.xsd");

    private static readonly XmlFormat Ids = Format("ids", "ids.xsd");

    private static readonly XmlFormat Annotations = Format("annotations", "annotations.xsd");

    private static readonly XmlFormat Dismissals = Format("dismissals", "dismissals.xsd");
    private static readonly XmlFormat Acknowledgements = Format("acknowledgements", "acknowledgements.xsd");

    /// <summary>Whether the folder holds a project.</summary>
    public static bool IsProject(string folder) => File.Exists(Path.Combine(folder, ManifestFile));

    /// <summary>Whether a project can be created in the folder: it does not exist or holds nothing.</summary>
    public static bool Fresh(string folder) => !Directory.Exists(folder) || !Directory.EnumerateFileSystemEntries(folder).Any();

    /// <summary>Writes a new project into the folder, creating it.</summary>
    /// <exception cref="ProblemException">With <see cref="NotEmpty"/>: the folder holds something already; nothing is written.</exception>
    public static void Create(string folder, Project project)
    {
        if (!Fresh(folder))
        {
            throw new ProblemException(new NotEmpty(folder));
        }
        Write(folder, project, files: true);
    }

    /// <returns>A problem when the folder is not a project this version can read; read-only when a newer version wrote any of its files.</returns>
    public static Result<LoadedProject> Load(string folder)
    {
        if (!IsProject(folder))
        {
            return new NotAProject(folder);
        }
        var saved = Standing(Path.GetFullPath(folder));
        return Manifest.Load(Path.Combine(folder, ManifestFile)).Then(manifest => Read(folder, manifest, saved));
    }

    // what a save may write over or remove
    private static SavedFiles Standing(string folder)
    {
        string[] inner = [.. new[] { LayersFolder, RunsFolder }.Select(f => Path.Combine(folder, f)).Where(Directory.Exists)];
        return SavedFiles.Standing(inner.Prepend(folder).SelectMany(f => Directory.EnumerateFiles(f, "*.xml")), inner.SelectMany(Directory.EnumerateDirectories));
    }

    /// <summary>Whether the folder holds what a run left when the app that staged it ended before saving.</summary>
    public static bool NeedsRepair(string folder) => StagingFolder.Left(Path.Combine(folder, RunsFolder)).Count > 0;

    /// <summary>Removes what runs left when the app that staged them ended before saving; what a running app is staging stays.</summary>
    public static void Repair(string folder) => StagingFolder.Sweep(Path.Combine(folder, RunsFolder));

    // a newer version's file is not checked against the schema, so what does not read in it is skipped
    private static Result<LoadedProject> Read(string folder, LoadedXml manifest, SavedFiles saved)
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
            LayerFiles Files(string named) =>
                LayerXml.ContentOf(loaded.Root) is { } held ? LayerFilesXml.FromXml(named, content, RunContents.FilesOf(Path.Combine(folder, RunsFolder), held, named)) : LayerFiles.None;
            var whole = layer with { Files = Files(RulesLayer.FilesName), State = Files(RulesLayer.StateName) };
            if (LayerXml.ContentOf(loaded.Root) is { } name)
            {
                LayerXml.Named(whole, name);
            }
            Kept(saved, file, whole, loaded.FromNewerVersion);
            layers.Add(whole);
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
            Kept(saved, ids, registry, loaded.FromNewerVersion);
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
            Kept(saved, annotations, flags, loaded.FromNewerVersion);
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
            Kept(saved, dismissed, dismissals, loaded.FromNewerVersion);
        }
        IReadOnlyList<Health.Acknowledgement> acknowledged = [];
        var acknowledgements = Path.Combine(folder, AcknowledgementsFile);
        if (File.Exists(acknowledgements))
        {
            if (!Acknowledgements.Load(acknowledgements).TryGet(out var loaded, out var problem))
            {
                return problem;
            }
            newer |= loaded.FromNewerVersion;
            acknowledged = AcknowledgementsXml.FromXml(loaded.Root);
            Kept(saved, acknowledgements, acknowledged, loaded.FromNewerVersion);
        }
        return Result.Ok(new LoadedProject(project with { Layers = layers, Ids = registry, Flags = flags, Dismissals = dismissals, Acknowledged = acknowledged, Saved = saved }, newer));
    }

    /// <summary>Writes into the project's folder what changed since the project was last read from or written to it in this session, and removes
    /// the files of layers it no longer holds and run content no layer names; a generated layer's content is written once, under its hash. Each file is
    /// replaced whole, and nothing is removed before what takes its place lasts; files layers hold are in the folder from then on, and those something
    /// else in this process still holds stay.</summary>
    /// <exception cref="ProblemException">With <see cref="ProjectFolderGone"/>: the folder holds no project, moved or deleted since; with
    /// <see cref="WrittenByNewer"/>: a file the save would write or remove was written by a newer version; with <see cref="ProjectFilesChanged"/>:
    /// one is not as this session last read or wrote it. Either way nothing is written.</exception>
    /// <param name="folder">The project's folder.</param>
    /// <param name="project">The project.</param>
    /// <param name="overwrite">Whether files something else has changed are written over and removed too.</param>
    public static void Save(string folder, Project project, bool overwrite = false)
    {
        if (!IsProject(folder))
        {
            throw new ProblemException(new ProjectFolderGone(folder));
        }
        Write(folder, project, files: true, overwrite);
    }

    /// <summary>Writes the project into any folder, creating it, as <see cref="Save"/> writes into its own.</summary>
    /// <param name="folder">The folder.</param>
    /// <param name="project">The project.</param>
    /// <param name="files">Whether the files layers hold go with it; without them the folder is not yet whole.</param>
    /// <param name="overwrite">As <see cref="Save"/> takes it.</param>
    internal static void Write(string folder, Project project, bool files, bool overwrite = false)
    {
        ArgumentNullException.ThrowIfNull(project);
        var saved = project.Saved;
        folder = Path.GetFullPath(folder);
        using var held = LayerHolds.Of(project);
        var runs = Path.Combine(folder, RunsFolder);
        List<RunContents.Staged> staged = [];
        try
        {
            Dictionary<RulesLayer, string> names = [with(ReferenceEqualityComparer.Instance)];
            foreach (var layer in project.Layers.Where(l => l.Run is not null))
            {
                if (LayerXml.ContentHash(layer) is { } known && RunContents.Holds(runs, known, layer, files))
                {
                    names[layer] = known;
                    continue;
                }
                Directory.CreateDirectory(runs);
                var content = RunContents.Stage(runs, layer);
                staged.Add(content);
                names[layer] = content.Name;
            }
            HashSet<string> named = [.. names.Values];
            var layers = Path.Combine(folder, LayersFolder);
            List<string> stale =
            [
                .. Directory.Exists(layers) ? Directory.EnumerateFiles(layers, "*.xml").Where(f => project.Layers.All(l => LayerPath(folder, l.Id) != f)) : [],
                .. Directory.Exists(runs) ? Directory.EnumerateFiles(runs, "*.xml").Where(f => !named.Contains(Path.GetFileNameWithoutExtension(f))) : [],
            ];
            // one this session never knew of may be another's, still being written
            bool Ours(string own) => overwrite || saved.Knows(own);
            List<string> unusedOwn = Directory.Exists(layers) ? [.. Directory.EnumerateDirectories(layers).Where(d => Ours(d) && project.Layers.All(l => LayerOwn(folder, l.Id) != d))] : [];
            List<string> unusedRecords =
                Directory.Exists(runs)
                    ? [.. Directory.EnumerateDirectories(runs).Where(d => Ours(d) && !named.Contains(Path.GetFileName(d)) && !Path.GetFileName(d).StartsWith(StagingFolder.Prefix, StringComparison.Ordinal))]
                    : [];
            List<(string Path, object Part, Func<XElement> Xml)> parts =
            [
                .. project.Layers.Select(l => (LayerPath(folder, l.Id), (object)l, (Func<XElement>)(() => LayerXml.ToXml(l)))),
                (Path.Combine(folder, IdsFile), project.Ids, () => IdsXml.ToXml(project.Ids)),
                (Path.Combine(folder, AnnotationsFile), project.Flags, () => AnnotationsXml.ToXml(project.Flags)),
                (Path.Combine(folder, DismissalsFile), project.Dismissals, () => DismissalsXml.ToXml(project.Dismissals)),
                (Path.Combine(folder, AcknowledgementsFile), project.Acknowledged, () => AcknowledgementsXml.ToXml(project.Acknowledged)),
            ];
            var changed = parts.Where(p => !saved.Holds(p.Path, p.Part)).ToList();
            var manifestPath = Path.Combine(folder, ManifestFile);
            var manifest = XmlFormat.Bytes(ManifestXml.ToXml(project));
            var manifestChanged = !File.Exists(manifestPath) || !File.ReadAllBytes(manifestPath).AsSpan().SequenceEqual(manifest);
            List<string> touched = [.. changed.Select(p => p.Path), .. manifestChanged ? [manifestPath] : Array.Empty<string>(), .. stale];
            if (touched.FirstOrDefault(XmlFormat.FromNewer) is { } newer)
            {
                throw new ProblemException(new WrittenByNewer(newer));
            }
            if (!overwrite && touched.FirstOrDefault(f => !saved.Stands(f)) is { } other)
            {
                throw new ProblemException(new ProjectFilesChanged(other));
            }
            foreach (var content in staged)
            {
                RunContents.Place(runs, content, files);
            }
            Disk.Flush(staged.Where(_ => files).SelectMany(c => c.Files.SelectMany(h => h.Files.List.Keys.Select(f => Path.Combine(RunContents.FilesOf(runs, c.Name, h.Name), f)))).Where(File.Exists));
            foreach (var content in staged)
            {
                RunContents.Name(runs, content);
                saved.Keep(RunPath(folder, content.Name));
                saved.KeepFolder(RecordsPath(folder, content.Name));
            }
            foreach (var (layer, name) in names)
            {
                LayerXml.Named(layer, name);
            }
            foreach (var (path, part, xml) in changed)
            {
                XmlFormat.Write(path, XmlFormat.Bytes(xml()));
                saved.Keep(path, part);
            }
            if (manifestChanged)
            {
                XmlFormat.Write(manifestPath, manifest);
                saved.Keep(manifestPath);
            }
            unusedRecords.RemoveAll(LayerFolder.Held);
            if (unusedRecords.Any(r => new[] { RulesLayer.FilesName, RulesLayer.StateName }.Any(f => Directory.Exists(RunContents.FilesOf(runs, Path.GetFileName(r), f)))))
            {
                Disk.Flush([manifestPath]);
            }
            foreach (var file in stale)
            {
                File.Delete(file);
                saved.Forget(file);
            }
            foreach (var records in unusedRecords.Concat(unusedOwn))
            {
                Directory.Delete(records, recursive: true);
                saved.Forget(records);
            }
            StagingFolder.Sweep(runs);
        }
        finally
        {
            foreach (var content in staged)
            {
                content.Dispose();
            }
        }
    }

    // what a newer version wrote is written again on the next save, which refuses it
    private static void Kept(SavedFiles saved, string path, object part, bool newer)
    {
        if (!newer)
        {
            saved.Read(Path.GetFullPath(path), part);
        }
    }

    /// <summary>A folder for what a layer keeps besides itself, such as reports of its runs; it goes when the layer does.</summary>
    public static string LayerOwn(string folder, string id) => Path.Combine(Path.GetFullPath(folder), LayersFolder, id);

    private static string LayerPath(string folder, string id) => Path.Combine(folder, LayersFolder, id + ".xml");

    private static string RunPath(string folder, string hash) => Path.Combine(folder, RunsFolder, hash + ".xml");

    private static string RecordsPath(string folder, string hash) => Path.Combine(folder, RunsFolder, hash);

    private static XmlFormat Format(string root, string schema) =>
        new(Name(root), XmlSchemas.FromResource(typeof(ProjectFolder).Assembly, $"PatchStudio.Core.Projects.{schema}"));
}
