// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.BodySlide;

/// <summary>Finds the projects a build of an outfit reads beside its own, wherever they are; BodySlide's code then picks among them.</summary>
/// <param name="projects">Every project.</param>
/// <param name="exists">Whether the modlist has a file BodySlide can read, relative to the data folder.</param>
/// <param name="home">The folder BodySlide keeps its projects in, relative to the data folder.</param>
internal sealed class ProjectLinks(IReadOnlyList<LinkedProject> projects, Func<string, bool> exists, string home)
{
    private readonly bool _any = projects.Any(p => p.AddOn || p.Bases.Count > 0);
    private readonly bool _bodyOnly = projects.Any(p => p.AddOn && p.BodyOnly);
    private readonly ILookup<string, LinkedProject> _named = projects.ToLookup(p => p.Id.Name, StringComparer.OrdinalIgnoreCase);
    private readonly ILookup<string, LinkedProject> _keyed = projects.Where(p => p.Key.Length > 0).ToLookup(p => p.Key, StringComparer.Ordinal);
    private readonly ILookup<string, LinkedProject> _addOnsByName = AddOns(projects, b => b.Name, StringComparer.OrdinalIgnoreCase);
    private readonly ILookup<string, LinkedProject> _addOnsByKey = AddOns(projects, b => b.Key, StringComparer.Ordinal);
    private readonly ILookup<string, LinkedProject> _inFolder = projects.Where(p => !p.AddOn).ToLookup(p => p.Folder, StringComparer.OrdinalIgnoreCase);

    /// <returns>The outfit with what it is linked to.</returns>
    public Outfit Linked(Outfit outfit, LinkedProject project)
    {
        if (!_any)
        {
            return outfit;
        }
        var found = new HashSet<LinkedProject>(ReferenceEqualityComparer.Instance) { project };
        Follow([project], found);
        var body = Body(project, found);
        if (found.Count == 1)
        {
            return outfit with { MissingBase = MissingBase(project) };
        }
        // the first of a name is the one BodySlide lists
        found.UnionWith([.. found.SelectMany(p => _named[p.Id.Name])]);
        found.Remove(project);
        List<LinkedProject> others = [.. found.OrderBy(p => p.Id.File, StringComparer.OrdinalIgnoreCase).ThenBy(p => p.Id.Name, StringComparer.Ordinal)];
        return outfit with
        {
            MissingBase = MissingBase(project),
            Definition = OutfitRecipes.Hash(string.Join('\n', others.Select(p => $"{p.Id.File}|{p.Definition}").Prepend(outfit.Definition))),
            LinkedProjects = [.. others.Select(p => $"{home}/SliderSets/{p.Id.File}").Distinct(StringComparer.OrdinalIgnoreCase)],
            LinkedFiles = [.. others.SelectMany(p => p.Files).Concat(body is null ? [] : [body]).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase)],
        };
    }

    /// <returns>Whether BodySlide builds an add-on only as part of its base project, as both make the same file of the same mesh.</returns>
    public bool IsPartOfBase(LinkedProject project) =>
        project.AddOn && Base(project) is { } other && other != project && Same(project.Folder, other.Folder) && Same(project.Source, other.Source) && Same(project.Output, other.Output);

    private static bool Same(string? one, string? other) => string.Equals(one, other, StringComparison.OrdinalIgnoreCase);

    // the one of the name unless it is known to be another; copies of a project can share its key
    private LinkedProject? Base(LinkedProject project)
    {
        if (project.Bases is not [var name, ..])
        {
            return null;
        }
        var (named, keyed) = (_named[name.Name].FirstOrDefault(), name.Key.Length > 0 ? _keyed[name.Key].FirstOrDefault() : null);
        return named is null || (keyed is not null && named.Key.Length > 0 && named.Key != name.Key) ? keyed : named;
    }

    // the first that is not there, going up
    private string? MissingBase(LinkedProject project)
    {
        var passed = new HashSet<LinkedProject>(ReferenceEqualityComparer.Instance);
        for (var at = project; at is { Bases: [var name, ..] } && passed.Add(at);)
        {
            if (Base(at) is not { } next)
            {
                return name.Name.Length > 0 ? name.Name : name.Key;
            }
            at = next;
        }
        return null;
    }

    // base projects upwards, and the add-ons of each
    private void Follow(IEnumerable<LinkedProject> from, HashSet<LinkedProject> found)
    {
        var next = new Queue<LinkedProject>(from);
        while (next.TryDequeue(out var project))
        {
            foreach (var other in project.Bases.Take(1).Concat(project.Needed).SelectMany(Called).Concat(AddOnsOf(project)))
            {
                if (found.Add(other))
                {
                    next.Enqueue(other);
                }
            }
        }
    }

    // the body an outfit was made over, when add-ons have sliders only for the body in it; gives the file it names when that is not listed
    private string? Body(LinkedProject project, HashSet<LinkedProject> found)
    {
        if (!_bodyOnly)
        {
            return null;
        }
        var bodies = project.Body is { } body
            ? _named[body.Name].Concat(_addOnsByName[body.Name]).ToList()
            : [.. project.Folders.Where(f => !string.Equals(f, project.Folder, StringComparison.OrdinalIgnoreCase)).SelectMany(f => _inFolder[f])];
        var with = new HashSet<LinkedProject>(ReferenceEqualityComparer.Instance);
        foreach (var one in bodies)
        {
            var theirs = new HashSet<LinkedProject>(ReferenceEqualityComparer.Instance) { one };
            Follow([one], theirs);
            if (theirs.Any(p => p.AddOn && p.BodyOnly))
            {
                with.UnionWith(theirs);
            }
        }
        found.UnionWith(with);
        return with.Count > 0 && project.Body?.File is { Length: > 0 } file && SliderXml.Within($"{home}/{file}") is { } path && exists(path) ? path : null;
    }

    private IEnumerable<LinkedProject> Called(ProjectName name) => _named[name.Name].Concat(name.Key.Length > 0 ? _keyed[name.Key] : []);

    private IEnumerable<LinkedProject> AddOnsOf(LinkedProject project) =>
        _addOnsByName[project.Id.Name].Concat(project.Key.Length > 0 ? _addOnsByKey[project.Key] : []);

    private static ILookup<string, LinkedProject> AddOns(IReadOnlyList<LinkedProject> projects, Func<ProjectName, string> of, StringComparer comparer) =>
        projects.Where(p => p.AddOn).SelectMany(p => p.Bases.Select(of).Where(b => b.Length > 0).Distinct(comparer).Select(b => (Base: b, AddOn: p))).ToLookup(b => b.Base, b => b.AddOn, comparer);
}
