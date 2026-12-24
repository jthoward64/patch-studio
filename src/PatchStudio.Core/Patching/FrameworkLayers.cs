// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>The project's layers that frameworks apply in game, each framework's written by its writer as an export writes them.</summary>
internal sealed class FrameworkLayers
{
    // by framework writer ID, each file's content by data path
    private readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, byte[]>> _files;
    // the framework writer ID that wrote each file, by data path
    private readonly Dictionary<string, string> _writerOf;
    // the Edits written on each record, as the replay gave them
    private readonly IReadOnlyDictionary<FormKey, IReadOnlyList<(RuleLayer Layer, AppliedEdit Edit)>> _written;
    private readonly IModlistContext? _modlist;

    private FrameworkLayers(
        IReadOnlyDictionary<FormKey, IReadOnlyList<(RuleLayer Layer, AppliedEdit Edit)>> written, IReadOnlyDictionary<string, IReadOnlyDictionary<string, byte[]>> files,
        IModlistContext? modlist)
    {
        (_written, _files, _modlist) = (written, files, modlist);
        _writerOf = files.SelectMany(f => f.Value.Keys.Select(path => (Path: path, Writer: f.Key))).ToDictionary(f => f.Path, f => f.Writer, StringComparer.OrdinalIgnoreCase);
    }

    public static FrameworkLayers None { get; } = new(new Dictionary<FormKey, IReadOnlyList<(RuleLayer Layer, AppliedEdit Edit)>>(), new Dictionary<string, IReadOnlyDictionary<string, byte[]>>(), null);

    // by framework writer ID, the files its writer wrote and did not report or reported and did not write; only frameworks with any
    private IReadOnlyDictionary<string, IReadOnlyList<string>> Unread { get; init; } = new Dictionary<string, IReadOnlyList<string>>();

    // by framework writer ID, how writing its layers failed; only frameworks where it did
    private IReadOnlyDictionary<string, WriterFailed> Failed { get; init; } = new Dictionary<string, WriterFailed>();

    /// <summary>Whether no Edits were written.</summary>
    public bool IsEmpty => _written.Count == 0;

    /// <summary>Writes each framework's Edits of the replay with its writer, into memory.</summary>
    /// <param name="replay">The replay.</param>
    /// <param name="project">Names each target's file.</param>
    /// <param name="writers">The installed patchers' writers.</param>
    /// <param name="records">The records the Edits target.</param>
    /// <param name="ofType">Every record of a type, as the load order leaves it.</param>
    /// <param name="modlist">The modlist.</param>
    /// <param name="cancel">Stops between frameworks.</param>
    public static FrameworkLayers Write(
        ReplayResult replay, Project project, IEnumerable<IWriter> writers, IReadOnlyDictionary<FormKey, IRecordContext> records,
        Func<string, IEnumerable<IRecordContext>> ofType, IModlistContext modlist, CancellationToken cancel)
    {
        var byId = writers.ToDictionary(w => w.Info.Id, StringComparer.Ordinal);
        var before = replay.EditsOn.SelectMany(e => e).Select(e => e.Edit).ToLookup(e => e.Target);
        var files = new Dictionary<string, IReadOnlyDictionary<string, byte[]>>(StringComparer.Ordinal);
        var unread = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        var failed = new Dictionary<string, WriterFailed>(StringComparer.Ordinal);
        foreach (var framework in replay.Written.GroupBy(w => w.Layer.Framework!, StringComparer.Ordinal))
        {
            cancel.ThrowIfCancellationRequested();
            if (byId.GetValueOrDefault(framework.Key) is not { } writer)
            {
                continue;
            }
            var plan = RuleExports.Lift(ExportPlan.For([(writer, [.. framework.Select(w => w.Edit)])], records), replay.Matched, ofType, modlist, before);
            (files[framework.Key], var differ, var failure) = Export(plan, records, modlist, project.OutputName(framework.Key));
            if (failure is not null)
            {
                failed[framework.Key] = failure;
            }
            else if (differ.Count > 0)
            {
                unread[framework.Key] = differ;
            }
        }
        return new(replay.WrittenOn, files, modlist) { Unread = unread, Failed = failed };
    }

    /// <summary>These files still, for a replay whose Edits could not be written: every framework it has Edits for failed.</summary>
    /// <param name="replay">The replay.</param>
    /// <param name="writers">The installed patchers' writers.</param>
    /// <param name="error">What went wrong.</param>
    public FrameworkLayers Failing(ReplayResult replay, IEnumerable<IWriter> writers, Problem error)
    {
        List<WriterInfo> installed = [.. writers.Select(w => w.Info)];
        return new(replay.WrittenOn, _files, _modlist)
        {
            Failed = replay.Written.Select(w => w.Layer.Framework!).Distinct(StringComparer.Ordinal)
                .ToDictionary(f => f, f => new WriterFailed(installed.Find(w => w.Id == f) ?? new WriterInfo(f, f), error), StringComparer.Ordinal),
        };
    }

    /// <summary>Whether each record's written Edits are those these were written from.</summary>
    public bool WrittenFrom(IReadOnlyDictionary<FormKey, IReadOnlyList<(RuleLayer Layer, AppliedEdit Edit)>> written) =>
        ReferenceEquals(written, _written)
        || (written.Count == _written.Count && written.All(w => _written.TryGetValue(w.Key, out var was) && w.Value.Count == was.Count
            && w.Value.Zip(was).All(p => p.First.Layer == p.Second.Layer && Same(p.First.Edit, p.Second.Edit))));

    /// <summary>The files the framework's writer wrote without reporting them or reported without writing them, as data paths; the frameworks read
    /// neither.</summary>
    public IReadOnlyList<string> Unreported(string framework) => Unread.GetValueOrDefault(framework) ?? [];

    /// <summary>How the framework's writer failed writing its layers; null when it did not.</summary>
    public WriterFailed? Failure(string framework) => Failed.GetValueOrDefault(framework);

    /// <summary>The data paths of the files the framework's layers are written to; none when it has none.</summary>
    public IReadOnlyCollection<string> FilesOf(string framework) => _files.TryGetValue(framework, out var files) ? [.. files.Keys] : [];

    /// <summary>The frameworks whose files differ from those of the layers before.</summary>
    public IReadOnlySet<string> ChangedFrom(FrameworkLayers before) =>
        _files.Keys.Union(before._files.Keys, StringComparer.Ordinal)
            .Where(f => !(_files.TryGetValue(f, out var now) && before._files.TryGetValue(f, out var was) && SameFiles(now, was)))
            .ToHashSet(StringComparer.Ordinal);

    /// <summary>The modlist with every framework's files installed after every other mod.</summary>
    public IModlistContext Over(IModlistContext modlist) => OverlaidFiles.Written(modlist, _files.Values.SelectMany(f => f).ToDictionary(f => f.Key, f => f.Value, StringComparer.OrdinalIgnoreCase));

    /// <summary>Whether the rule is a line of these files, read back by its framework, rather than one installed.</summary>
    public bool Holds(RuleSource? rule) => rule is not null && _writerOf.ContainsKey(DataPath.Normalize(rule.Path));

    /// <summary>Whether a framework gives the Edit from a line of these files, whether or not the line was matched to the layer's Edit.</summary>
    public bool Gives(EditOrigin origin) => origin is LayerOrigin || (origin is RuntimeOrigin runtime && Holds(runtime.Rule));

    /// <summary>The writer ID of the framework whose file of these gives the Edit; null for an Edit no line of these gives.</summary>
    public string? WriterOf(EditOrigin origin) => origin switch
    {
        LayerOrigin layer => _writerOf.GetValueOrDefault(DataPath.Normalize(layer.Runtime.Rule.Path)),
        RuntimeOrigin runtime => _writerOf.GetValueOrDefault(DataPath.Normalize(runtime.Rule.Path)),
        _ => null,
    };

    /// <summary>Where a framework's Edit comes from: the layer whose Edit it applies when it read it from these files, else its own line.</summary>
    public EditOrigin Origin(RuntimeOrigin runtime, Edit edit)
    {
        if (!_writerOf.TryGetValue(DataPath.Normalize(runtime.Rule.Path), out var framework))
        {
            return runtime;
        }
        var change = Canonical(edit.Change);
        var applied = (_written.GetValueOrDefault(edit.Target) ?? []).LastOrDefault(w => w.Layer.Framework == framework && Canonical(w.Edit.Edit.Change) == change).Edit;
        return applied?.Origin is ProjectOrigin project ? new LayerOrigin(project, runtime) : runtime;
    }

    // the files the writer reported and wrote, those it did one of only, and how it failed
    private static (Dictionary<string, byte[]> Files, IReadOnlyList<string> Differ, WriterFailed? Failure) Export(
        ExportPlan plan, IReadOnlyDictionary<FormKey, IRecordContext> records, IModlistContext modlist, string name)
    {
        var output = new MemoryFiles();
        var exported = Exporter.Export(plan, records, modlist, output, _ => name);
        var reported = exported.Files.Select(DataPath.Normalize).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var written = output.Files.Keys.Select(DataPath.Normalize).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return (
            reported.Where(written.Contains).ToDictionary(f => f, f => output.Read(f)!, StringComparer.OrdinalIgnoreCase),
            [.. reported.Union(written, StringComparer.OrdinalIgnoreCase).Except(reported.Intersect(written, StringComparer.OrdinalIgnoreCase), StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase)],
            exported.Problems.OfType<WriterFailed>().FirstOrDefault());
    }

    // a keyword named by editor ID as the form it names, as a framework reading the file finds it
    private Change Canonical(Change change) => change switch
    {
        AddKeyword { Keyword: RuntimeKeyword named } when _modlist?.FindKeyword(named.EditorId) is { } form => new AddKeyword(new KeywordForm(form)),
        RemoveKeyword { Keyword: RuntimeKeyword named } when _modlist?.FindKeyword(named.EditorId) is { } form => new RemoveKeyword(new KeywordForm(form)),
        _ => change,
    };

    private static bool Same(AppliedEdit first, AppliedEdit second) =>
        first.Edit == second.Edit
        && first.Origin is ProjectOrigin a && second.Origin is ProjectOrigin b && ReferenceEquals(a.Rule, b.Rule) && a.Trait == b.Trait && a.Recipe == b.Recipe && a.Layer == b.Layer;

    private static bool SameFiles(IReadOnlyDictionary<string, byte[]> first, IReadOnlyDictionary<string, byte[]> second) =>
        first.Count == second.Count && first.All(f => second.TryGetValue(f.Key, out var other) && f.Value.AsSpan().SequenceEqual(other));
}
