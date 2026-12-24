// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Layout;
using PatchStudio.Core.Patchers;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;

namespace PatchStudio.Manual.Shots;

/// <summary>The reference half of each patcher's page, written from what the patcher offers over the sample games.</summary>
internal static class PatcherPages
{
    // the most options written in a sentence, and the most listed without folding them away
    private const int Inline = 8;
    private const int Unfolded = 30;

    private static readonly (string Game, Func<SampleGame> Sample)[] Games =
    [
        ("Skyrim", Skyrim),
        ("Fallout 4", () => FalloutSample.Create([LinkedMod.Fis, LinkedMod.FallUIIcons, LinkedMod.FallUIInventory, LinkedMod.ComplexSorter])),
    ];

    // what patchers only check is there, to know their mod is installed
    private static readonly string[] Plugins =
    [
        "SKSE/Plugins/CraftingCategories.dll", "SKSE/Plugins/DescriptionFramework.dll", "SKSE/Plugins/DynamicStringDistributor.dll",
        "SKSE/Plugins/InventoryInjector.dll", "SKSE/Plugins/po3_ItemEquipRestrictor.dll", "SKSE/Plugins/wheeler.dll", "F4SE/Plugins/GLXRM_SCOURGE.dll", "F4SE/Plugins/HHS.dll",
    ];

    private static SampleGame Skyrim()
    {
        var game = SkyrimSample.Create([LinkedMod.SkyUI]);
        game.Add(new SkyrimMod(ModKey.FromFileName("TheNewGentleman.esp"), SkyrimRelease.SkyrimSE));
        return game;
    }

    public static void Write(string folder)
    {
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
        var loaded = PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers"));
        // every patcher with a page of its own
        var pages = Directory.EnumerateFiles(Path.GetDirectoryName(Path.GetFullPath(folder))!, "*.md")
            .Select(f => Path.GetFileNameWithoutExtension(f))
            .Where(id => id != "index")
            .Order(StringComparer.Ordinal)
            .ToDictionary(id => id, _ => new List<(string Game, string Text)>());
        foreach (var (game, sample) in Games)
        {
            using var files = sample();
            foreach (var plugin in Plugins)
            {
                files.Put("Frameworks", plugin, []);
            }
            var session = ProjectSession.Open(
                files.Write().Open().Source, Project.New("Manual", null), Path.Combine(files.Projects, "Manual"), loaded.Loaded.Select(p => p.Patcher),
                options: SessionOptions.Default with { OffersMissing = true });
            foreach (var (manifest, patcher) in session.Patchers.Sessions.Where(s => pages.ContainsKey(s.Patcher.Id)))
            {
                if (Body(patcher) is { Length: > 0 } body)
                {
                    pages[manifest.Id].Add((game, body));
                }
            }
            foreach (var failure in session.Patchers.Failures)
            {
                Console.Error.WriteLine($"{game}: {failure}");
            }
            foreach (var (manifest, reason) in session.Patchers.Closed.Where(c => pages.ContainsKey(c.Patcher.Id)))
            {
                Console.WriteLine($"{game}: {manifest.Id} did not open: {reason}");
            }
        }
        Directory.CreateDirectory(folder);
        foreach (var (id, games) in pages)
        {
            if (games.Count == 0)
            {
                Console.WriteLine($"{id}: nothing to write");
                continue;
            }
            var page = new StringBuilder("<!-- Written by manual/patchers.sh; edit the page which includes this instead -->\n");
            // games a patcher offers the same for share one copy
            foreach (var same in games.GroupBy(g => g.Text))
            {
                if (games.Count > 1)
                {
                    page.Append(CultureInfo.InvariantCulture, $"\n## {string.Join(" and ", same.Select(g => g.Game))}\n");
                }
                page.Append(same.Key);
            }
            File.WriteAllText(Path.Combine(folder, id + ".md"), page.ToString());
            Console.WriteLine(id);
        }
    }

    private static string Body(IPatcherSession session)
    {
        var text = new StringBuilder();
        if (session.Traits.Count > 0)
        {
            text.Append("\n### Traits\n");
            Node(text, session.Layout, session.Traits.ToDictionary(t => t.Info.Name, t => t.Info), null, 4);
        }
        if (session.Recipes.Count > 0)
        {
            text.Append("\n### Recipes\n");
            foreach (var recipe in session.Recipes.Select(r => r.Info))
            {
                text.Append(CultureInfo.InvariantCulture, $"\n#### {Escape(recipe.DisplayName)}\n\n{Sentence(recipe.Description ?? "")}\n");
            }
        }
        if (session.Previews.Count > 0)
        {
            text.Append("\n### Previews\n");
            foreach (var preview in session.Previews.Select(p => p.Info))
            {
                text.Append(CultureInfo.InvariantCulture, $"\n#### {Escape(preview.Name)}\n\n{Sentence(preview.Description ?? "")}\n");
            }
        }
        if (session.RuntimeLayers.Count + session.Writers.Count > 0)
        {
            text.Append("\n### Rule Files\n");
            foreach (var layer in session.RuntimeLayers)
            {
                text.Append(CultureInfo.InvariantCulture, $"\nReads: {Sentence(layer.Info.Description ?? layer.Info.Name)}\n");
            }
            foreach (var writer in session.Writers)
            {
                text.Append(CultureInfo.InvariantCulture, $"\nWrites: {Sentence(writer.Info.Description ?? writer.Info.DisplayName)}\n");
            }
        }
        return text.ToString();
    }

    private static void Node(StringBuilder text, TraitNode node, Dictionary<string, TraitInfo> traits, string? heading, int level)
    {
        var name = node.Name ?? heading;
        if (node is TraitSection section)
        {
            Heading(text, node, node.Name, level);
            foreach (var child in section.Children)
            {
                Node(text, child, traits, null, node.Name is null ? level : level + 1);
            }
            return;
        }
        Heading(text, node, name, level);
        switch (node)
        {
            case TraitCheckboxes c:
                Options(text, "Any of", c.Traits, traits);
                break;
            case TraitList l:
                Options(text, "Any of", l.Traits, traits);
                break;
            case TraitField f:
                text.Append(CultureInfo.InvariantCulture, $"\n{Sentence(traits[f.Trait].Description ?? "")}\n");
                break;
            case TraitRadios r:
                Options(text, "One of", r.Traits, traits);
                break;
            case TraitSelect s:
                Options(text, "One of", s.Traits, traits);
                Options(text, "Also any of", s.Toggles ?? [], traits);
                if (s.Refinement is { } refinement)
                {
                    Node(text, refinement, traits, null, level);
                }
                break;
            case TraitPair p:
                Node(text, p.First, traits, null, level);
                Node(text, p.Second, traits, null, level);
                break;
            case TraitChoice c:
                Tree(text, c, traits);
                break;
            default:
                throw new InvalidOperationException($"no page wording for {node.GetType().Name}");
        }
    }

    // a branch per line with its Traits, its own branches nested under it; a long tree folds each top branch away
    private static void Tree(StringBuilder text, TraitChoice choice, Dictionary<string, TraitInfo> traits)
    {
        var tree = choice.Branches.Where(b => !ListsTheRest(b, choice)).Select(b => (b.Name, Lines: Lines(b.Name, b.Content, traits, 0))).ToList();
        var folded = tree.Sum(b => b.Lines.Count) > Unfolded;
        text.Append('\n');
        foreach (var (name, lines) in tree)
        {
            if (folded && lines.Count > 1)
            {
                // the summary stands for the branch's own line, less its name
                var own = lines[0][$"- {Escape(name)}".Length..].TrimStart(':', ' ');
                text.Append("\n<details>\n<summary>").Append(Escape(name)).Append("</summary>\n\n");
                if (own.Length > 0)
                {
                    text.Append(own).Append(".\n\n");
                }
                lines.Skip(1).ToList().ForEach(l => text.Append(l.AsSpan(2)).Append('\n'));
                text.Append("\n</details>\n");
            }
            else
            {
                lines.ForEach(l => text.Append(l).Append('\n'));
            }
        }
    }

    // a branch offering everything the others do
    private static bool ListsTheRest(TraitBranch branch, TraitChoice choice) =>
        choice.Branches.Count > 2
        && TraitLayouts.Traits(branch.Content).ToHashSet(StringComparer.Ordinal) is var own
        && choice.Branches.Where(b => !ReferenceEquals(b, branch)).All(b => own.IsSupersetOf(First(b.Content)));

    private static IEnumerable<string> First(TraitNode node) => TraitLayouts.Traits(node is TraitPair pair ? pair.First : node);

    private static List<string> Lines(string name, TraitNode content, Dictionary<string, TraitInfo> traits, int depth)
    {
        List<string> own = [];
        List<(string Name, TraitNode Content)> children = [];
        Gather(content, traits, own, children);
        var line = $"{new string(' ', depth * 2)}- {Escape(name)}{(own.Count > 0 ? ": " + string.Join(", ", own.Distinct()) : "")}";
        List<string> lines = [line, .. children.SelectMany(c => Lines(c.Name, c.Content, traits, depth + 1))];
        if (content is TraitPair { Second: var second })
        {
            lines.Add($"{new string(' ', (depth + 1) * 2)}- {Escape(second.Name ?? "")}: any from {string.Join(", ", second.Sections.Select(s => Escape(s.Name ?? "")))}");
        }
        return lines;
    }

    private static void Gather(TraitNode node, Dictionary<string, TraitInfo> traits, List<string> own, List<(string Name, TraitNode Content)> children)
    {
        switch (node)
        {
            case TraitSection section:
                foreach (var child in section.Children)
                {
                    Gather(child, traits, own, children);
                }
                break;
            case TraitChoice choice:
                children.AddRange(choice.Branches.Select(b => (b.Name, b.Content)));
                break;
            case TraitPair pair:
                Gather(pair.First, traits, own, children);
                break;
            case TraitSelect select when select.Sections.Any(s => s.Name is not null):
                children.AddRange(select.Sections.Select(s => (s.Name ?? "", (TraitNode)new TraitSelect(null, s.Traits))));
                break;
            case TraitCheckboxes or TraitRadios or TraitList or TraitField or TraitSelect:
                own.AddRange(TraitLayouts.Traits(node).Select(n => Escape(traits[n].DisplayName)));
                break;
            default:
                throw new InvalidOperationException($"no page wording for {node.GetType().Name}");
        }
    }

    private static void Heading(StringBuilder text, TraitNode node, string? name, int level)
    {
        if (name is not null)
        {
            text.Append(CultureInfo.InvariantCulture, $"\n{new string('#', level)} {Escape(name)}\n");
        }
        if (node.Help is { } help)
        {
            text.Append(CultureInfo.InvariantCulture, $"\n{Escape(help)}\n");
        }
    }

    private static void Options(StringBuilder text, string lead, IReadOnlyList<string> names, Dictionary<string, TraitInfo> traits)
    {
        if (names.Count == 0)
        {
            return;
        }
        var options = names.Select(n => traits[n]).Select(t => Escape(t.Missing is { } mod ? $"{t.DisplayName} (needs {mod})" : t.DisplayName)).ToList();
        if (options.Count <= Inline)
        {
            text.Append(CultureInfo.InvariantCulture, $"\n{lead}: {string.Join(", ", options)}.\n");
            return;
        }
        var folded = options.Count > Unfolded;
        // the blank lines have the list read as Markdown inside the element
        var opening = folded ? "\n<details>\n<summary>" : "\n";
        var closing = folded ? $" these {options.Count.ToString(CultureInfo.InvariantCulture)}</summary>\n\n" : ":\n\n";
        text.Append(opening).Append(lead).Append(closing);
        foreach (var option in options)
        {
            text.Append(CultureInfo.InvariantCulture, $"- {option}\n");
        }
        if (folded)
        {
            text.Append("\n</details>\n");
        }
    }

    private static string Sentence(string text) => Escape(text) is var escaped && escaped.EndsWith('.', StringComparison.Ordinal) ? escaped : escaped + ".";

    private static string Escape(string text) =>
        text.ReplaceLineEndings(" ").Replace("<", "&lt;", StringComparison.Ordinal).Replace("|", "\\|", StringComparison.Ordinal).Replace("*", "\\*", StringComparison.Ordinal).Replace("_", "\\_", StringComparison.Ordinal);
}
