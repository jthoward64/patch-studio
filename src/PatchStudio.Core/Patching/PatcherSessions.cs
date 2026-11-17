// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Core.Patching;

/// <summary>Every loaded patcher opened for one modlist.</summary>
public sealed class PatcherSessions
{
    private readonly Dictionary<string, SessionTrait> _traits = [with(StringComparer.Ordinal)];
    private readonly Dictionary<string, SessionRecipe> _recipes = [with(StringComparer.Ordinal)];

    private PatcherSessions(IReadOnlyList<(PatcherManifest Patcher, IPatcherSession Session)> sessions, IReadOnlyList<SessionFailure> failures)
    {
        Sessions = sessions;
        Failures = failures;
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

    public IEnumerable<SessionTrait> Traits => _traits.Values;

    public IEnumerable<SessionRecipe> Recipes => _recipes.Values;

    public IEnumerable<IWriter> Writers => Sessions.SelectMany(s => s.Session.Writers);

    public IEnumerable<IRuntimeLayer> RuntimeLayers => Sessions.SelectMany(s => s.Session.RuntimeLayers);

    public IEnumerable<IRecordPreview> Previews => Sessions.SelectMany(s => s.Session.Previews);

    public static PatcherSessions Open(IEnumerable<IPatcher> patchers, IModlistContext modlist)
    {
        var sessions = new List<(PatcherManifest, IPatcherSession)>();
        var failures = new List<SessionFailure>();
        foreach (var patcher in patchers)
        {
            var session = Untrusted.Try(() => new Box(patcher.Open(modlist)), out var error);
            if (error is not null)
            {
                failures.Add(new SessionFailure(patcher.Manifest, error));
            }
            else if (session?.Session is { } opened)
            {
                sessions.Add((patcher.Manifest, opened));
            }
        }
        return new PatcherSessions(sessions, failures);
    }

    public SessionTrait? FindTrait(string qualifiedName) => _traits.GetValueOrDefault(qualifiedName);

    public SessionRecipe? FindRecipe(string qualifiedName) => _recipes.GetValueOrDefault(qualifiedName);

    private sealed record Box(IPatcherSession? Session);
}
