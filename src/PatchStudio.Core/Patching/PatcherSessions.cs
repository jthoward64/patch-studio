// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;
using PatchStudio.Contract;
using PatchStudio.Core.Logging;

namespace PatchStudio.Core.Patching;

/// <summary>Every loaded patcher opened for one modlist.</summary>
public sealed class PatcherSessions
{
    private readonly Dictionary<string, SessionTrait> _traits = [with(StringComparer.Ordinal)];
    private readonly Dictionary<string, SessionRecipe> _recipes = [with(StringComparer.Ordinal)];
    private readonly Lazy<IReadOnlyList<(PatcherManifest Patcher, Contract.Layout.TraitNode Layout)>> _layouts;
    private readonly Lazy<IReadOnlySet<string>> _runtimeWriters;
    // a session that fails to say counts as expanding together
    private readonly Lazy<IReadOnlySet<string>> _together;

    private readonly IReadOnlySet<string> _quiet;
    private readonly IReadOnlyDictionary<string, RuleFilePlaces> _places;
    // what each patcher has read through its own modlist, by patcher ID
    private readonly IReadOnlyDictionary<string, FileReads> _read;

    private PatcherSessions(
        IReadOnlyList<(PatcherManifest Patcher, IPatcherSession Session)> sessions, IReadOnlyList<SessionFailure> failures, IReadOnlyList<(PatcherManifest Patcher, string Reason)> closed,
        IReadOnlySet<string> quiet, IReadOnlyDictionary<string, RuleFilePlaces> places, IReadOnlyDictionary<string, FileReads> read)
    {
        (_places, _read) = (places, read);
        Sessions = sessions;
        Failures = failures;
        Closed = closed;
        _quiet = quiet;
        _layouts = new(() =>
        [
            .. sessions.Select(s => (s.Patcher, Layout: Untrusted.Try(() => s.Session.Layout)))
                .Where(l => l.Layout is not null)
                .Select(l => (l.Patcher, l.Layout!)),
        ]);
        _runtimeWriters = new(() => sessions.Where(s => (Untrusted.Try(() => s.Session.RuntimeLayers) ?? []).Count > 0)
            .SelectMany(s => s.Session.Writers.Select(w => w.Info.Id)).ToHashSet(StringComparer.Ordinal));
        _together = new(() => sessions.Where(s => !Untrusted.Run(() => s.Session.ExpandsTogether).TryGet(out var together, out _) || together).Select(s => s.Patcher.Id).ToHashSet(StringComparer.Ordinal));
        foreach (var (patcher, session) in sessions)
        {
            foreach (var trait in session.Traits)
            {
                _traits[QualifiedNames.Of(patcher.Id, trait.Info.Name)] = new SessionTrait(QualifiedNames.Of(patcher.Id, trait.Info.Name), patcher, trait);
            }
            foreach (var recipe in session.Recipes)
            {
                _recipes[QualifiedNames.Of(patcher.Id, recipe.Info.Name)] = new SessionRecipe(QualifiedNames.Of(patcher.Id, recipe.Info.Name), patcher, recipe);
            }
        }
    }

    /// <summary>The patchers that apply to the modlist, with their sessions.</summary>
    public IReadOnlyList<(PatcherManifest Patcher, IPatcherSession Session)> Sessions { get; }

    /// <summary>Patchers whose session threw while opening.</summary>
    public IReadOnlyList<SessionFailure> Failures { get; }

    /// <summary>Patchers that do not apply to the modlist, with why.</summary>
    public IReadOnlyList<(PatcherManifest Patcher, string Reason)> Closed { get; }

    public IEnumerable<SessionTrait> Traits => _traits.Values;

    /// <summary>How each patcher lays out its Traits; a patcher whose layout throws is left out.</summary>
    public IReadOnlyList<(PatcherManifest Patcher, Contract.Layout.TraitNode Layout)> Layouts => _layouts.Value;

    public IEnumerable<SessionRecipe> Recipes => _recipes.Values;

    /// <summary>The Recipes of the patchers the user has not quieted.</summary>
    public IEnumerable<SessionRecipe> SuggestingRecipes => Recipes.Where(r => !_quiet.Contains(r.Patcher.Id));

    /// <summary>Whether the user quietened a patcher's Recipes.</summary>
    /// <param name="patcher">The patcher's ID.</param>
    public bool IsQuiet(string patcher) => _quiet.Contains(patcher);

    public IEnumerable<IWriter> Writers => Sessions.SelectMany(s => s.Session.Writers);

    /// <summary>Whether a framework applies in game what the writer writes: its patcher has runtime layers to read it.</summary>
    /// <param name="writer">The writer's ID.</param>
    public bool AppliesAtRuntime(string writer) => _runtimeWriters.Value.Contains(writer);

    /// <summary>The runtime layers in the order their frameworks patch in game.</summary>
    public IEnumerable<IRuntimeLayer> RuntimeLayers => Sessions.SelectMany(s => s.Session.RuntimeLayers).OrderBy(l => l.Info.Stage, RuntimeStage.GameOrder);

    public IEnumerable<IRecordPreview> Previews => Sessions.SelectMany(s => s.Session.Previews);

    /// <summary>The patchers' Traits saying facts about outfits, gathered once.</summary>
    public Facts.OutfitFactMap Facts => field ??= PatchStudio.Core.Facts.OutfitFactMap.Of(this);

    /// <summary>What one open patcher reads in game and writes on export, read through its own code; empty when it is not open.</summary>
    /// <remarks>Reading the layers can read the patcher's rule files.</remarks>
    public Result<(IReadOnlyList<RuntimeLayerInfo> Layers, IReadOnlyList<WriterInfo> Writers)> Parts(string patcher) =>
        Sessions.FirstOrDefault(s => s.Patcher.Id == patcher).Session is { } session
            ? Untrusted.Run(() => ((IReadOnlyList<RuntimeLayerInfo>)[.. session.RuntimeLayers.Select(l => l.Info)], (IReadOnlyList<WriterInfo>)[.. session.Writers.Select(w => w.Info)]))
            : Result.Ok<(IReadOnlyList<RuntimeLayerInfo>, IReadOnlyList<WriterInfo>)>(([], []));

    public IEnumerable<IImporter> Importers => Sessions.SelectMany(s => s.Session.Importers);

    /// <param name="patchers">The patchers to open.</param>
    /// <param name="modlist">The modlist to open them for.</param>
    /// <param name="quiet">IDs of the patchers whose Recipes suggest nothing.</param>
    public static PatcherSessions Open(IEnumerable<IPatcher> patchers, IModlistContext modlist, IReadOnlySet<string>? quiet = null)
    {
        var sessions = new List<(PatcherManifest, IPatcherSession)>();
        var failures = new List<SessionFailure>();
        var closed = new List<(PatcherManifest, string)>();
        List<IPatcher> all = [.. patchers];
        // a partition each, so one slow patcher holds up no other
        var log = Log.For("Patchers");
        var read = new Dictionary<string, FileReads>(StringComparer.Ordinal);
        foreach (var (patcher, files, opening, error, started) in all.AsParallel().AsOrdered().WithDegreeOfParallelism(Math.Clamp(all.Count, 1, 512)).Select(Opened))
        {
            var id = patcher.Manifest.Id;
            read.TryAdd(id, files.Read);
            if (error is not null || opening is null)
            {
                var problem = error ?? new NoSession();
                log.PatcherFailed(id, problem);
                failures.Add(new SessionFailure(patcher.Manifest, problem));
            }
            else if (opening.Session is { } opened)
            {
                if (Untrusted.Run(() => Offered(opened, id, started, log)).TryGet(out _, out var broken))
                {
                    sessions.Add((patcher.Manifest, opened));
                }
                else
                {
                    log.PatcherFailed(id, broken);
                    failures.Add(new SessionFailure(patcher.Manifest, broken));
                }
            }
            else
            {
                log.PatcherClosed(id, opening.Reason!);
                closed.Add((patcher.Manifest, opening.Reason!));
            }
        }
        return new PatcherSessions(sessions, failures, closed, quiet ?? new HashSet<string>(), Places(all), read);

        (IPatcher, PatcherFiles, PatcherOpening?, Problem?, Since) Opened(IPatcher patcher)
        {
            var started = Since.Now();
            var own = Log.For("Patchers." + patcher.Manifest.Id);
            var files = new PatcherFiles(modlist, own);
            return Untrusted.Run(() => patcher.Open(files, own)) is var opened && opened.TryGet(out var opening, out var error)
                ? (patcher, files, opening, null, started)
                : (patcher, files, null, error, started);
        }
    }

    /// <summary>Where each patcher's runtime layers read rule files, by patcher ID, as the patchers say without being opened.</summary>
    public static IReadOnlyDictionary<string, RuleFilePlaces> Places(IEnumerable<IPatcher> patchers) =>
        patchers.Select(p => (p.Manifest.Id, Places: Untrusted.Try(() => p.RuleFilePlaces))).Where(p => p.Places is not null)
            .ToDictionary(p => p.Id, p => p.Places!, StringComparer.Ordinal);

    /// <summary>Every file the patcher has read or looked for through its own modlist, and every folder it has listed, so far.</summary>
    /// <param name="patcher">The patcher's ID.</param>
    internal FileReads? ReadBy(string patcher) => _read.GetValueOrDefault(patcher);

    /// <summary>Where an open patcher's runtime layers read rule files; null when it reads none a user could pick or is not open.</summary>
    /// <param name="patcher">The patcher's ID.</param>
    public RuleFilePlaces? PlacesOf(string patcher) => Sessions.Any(s => s.Patcher.Id == patcher) ? _places.GetValueOrDefault(patcher) : null;

    // everything a session offers but its runtime layers, asked once so a session that cannot answer fails as one that cannot open
    private static int Offered(IPatcherSession session, string id, Since started, ILogger log)
    {
        var (traits, recipes) = (session.Traits.Select(t => t.Info.Name).Count(), session.Recipes.Select(r => r.Info.Name).Count());
        var (writers, previews, importers) = (session.Writers.Count, session.Previews.Count, session.Importers.Count);
        log.PatcherOpened(id, started, traits, recipes, writers, previews, importers);
        return traits + recipes + writers + previews + importers;
    }

    /// <summary>The sessions with every runtime layer's files read, a patcher whose reading throws failed as one whose opening throws is.</summary>
    public PatcherSessions WithLayersRead()
    {
        var log = Log.For("Patchers");
        var read = Sessions.AsParallel().AsOrdered().WithDegreeOfParallelism(Math.Clamp(Sessions.Count, 1, 512))
            .Select(s => (Session: s, Error: LayersOf(s.Patcher.Id, s.Session, log)))
            .ToList();
        return new PatcherSessions(
            [.. read.Where(r => r.Error is null).Select(r => r.Session)],
            [.. Failures, .. read.Where(r => r.Error is not null).Select(r => new SessionFailure(r.Session.Patcher, r.Error!))],
            Closed,
            _quiet,
            _places,
            _read);
    }

    private static Problem? LayersOf(string id, IPatcherSession session, ILogger log)
    {
        var started = Since.Now();
        // a layer's problems are read with its files, failing its patcher when they cannot be
        if (Untrusted.Run(() => session.RuntimeLayers.Select(l => (Layer: l, l.Problems)).ToList()).TryGet(out var layers, out var error))
        {
            if (layers.Count > 0)
            {
                log.LayersOpened(id, layers.Count, started);
            }
            return null;
        }
        log.LayersFailed(id, error);
        return error;
    }

    public SessionTrait? FindTrait(string qualifiedName) => _traits.GetValueOrDefault(qualifiedName);

    /// <summary>Whether the patcher's Traits applied to one record make Edits that depend on each other, as <see cref="IPatcherSession.ExpandsTogether"/>.</summary>
    /// <param name="patcher">The patcher's ID.</param>
    public bool ExpandsTogether(string patcher) => _together.Value.Contains(patcher);

    public SessionRecipe? FindRecipe(string qualifiedName) => _recipes.GetValueOrDefault(qualifiedName);

    /// <summary>A Trait's name as the Traits panel shows it; its qualified name when no patcher offers it now.</summary>
    public string TraitName(string qualifiedName) => FindTrait(qualifiedName)?.Trait.Info.DisplayName ?? qualifiedName;

    /// <summary>The group of Edits the user made directly.</summary>
    public const string ManualGroup = "Manual";

    /// <summary>The group an Edit belongs to: its Trait's, or <see cref="ManualGroup"/>; a Trait no patcher offers now is its patcher ID.</summary>
    public string GroupOf(EditOrigin origin) => origin switch
    {
        ProjectOrigin { Trait: { } trait } => FindTrait(trait)?.Group ?? QualifiedNames.PatcherOf(trait),
        ProjectOrigin => ManualGroup,
        RuntimeOrigin runtime => runtime.Framework,
        LayerOrigin layer => GroupOf(layer.Project),
    };

    /// <summary>The Edits the Traits applied to a record make, each patcher's expanded together, with the Trait each is attributed to, and the
    /// patchers that failed to.</summary>
    /// <param name="record">The record as the load order leaves it.</param>
    /// <param name="applied">The Traits applied to it, in the order applied.</param>
    public (IReadOnlyList<(SessionTrait Trait, Contract.Edits.Edit Edit)> Edits, IReadOnlyList<Problem> Problems) Expand(IRecordContext record, IEnumerable<SessionTrait> applied)
    {
        var (edits, problems) = (new List<(SessionTrait, Contract.Edits.Edit)>(), new List<Problem>());
        foreach (var group in applied.GroupBy(t => t.Patcher.Id, StringComparer.Ordinal))
        {
            var session = Sessions.First(s => s.Patcher.Id == group.Key).Session;
            var traits = group.ToDictionary<SessionTrait, ITrait>(t => t.Trait, ReferenceEqualityComparer.Instance);
            if (!Untrusted.Run(() => session.Expand(record, [.. traits.Keys]).ToList()).TryGet(out var expanded, out var error))
            {
                problems.Add(new TraitsFailed(group.First().Patcher.Name, record.FormKey, record.RecordType, error));
                continue;
            }
            foreach (var edit in expanded)
            {
                if (traits.TryGetValue(edit.Trait, out var trait))
                {
                    edits.Add((trait, edit.Edit));
                }
            }
        }
        return (edits, problems);
    }

}
