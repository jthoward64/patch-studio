// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Rules;

namespace PatchStudio.Core.Projects;

public static class LayerEdits
{
    /// <summary>The project with the actions applied: rules and created records to the layer, flags to the project.</summary>
    /// <param name="project">The project.</param>
    /// <param name="layer">The ID of the layer the actions edit.</param>
    /// <param name="actions">Actions with no gestures, in order.</param>
    /// <exception cref="InvalidOperationException">The project holds no such layer, or a rule taken out or replaced is not in it.</exception>
    public static Project Apply(Project project, string layer, IEnumerable<ProjectAction> actions)
    {
        var edited = project.Layers.FirstOrDefault(l => l.Id == layer) ?? throw new InvalidOperationException($"The project has no layer {layer}");
        var rules = edited.Rules.ToList();
        var created = edited.Created.ToList();
        var flags = new Dictionary<Mutagen.Bethesda.Plugins.FormKey, FlagKind>(project.Flags);
        foreach (var action in actions)
        {
            switch (action)
            {
                case AddRule add:
                    rules.Add(add.Rule);
                    break;
                case RemoveRule remove:
                    rules.RemoveAt(IndexOf(rules, remove.Rule, layer));
                    break;
                case ReplaceRule replace:
                    var at = IndexOf(rules, replace.Old, layer);
                    rules.RemoveAt(at);
                    rules.InsertRange(at, replace.New);
                    break;
                case CreateRecord create:
                    created.Add(create);
                    break;
                case SetFlag flag:
                    foreach (var record in flag.Records)
                    {
                        if (flag.Flag == FlagKind.None)
                        {
                            flags.Remove(record);
                        }
                        else
                        {
                            flags[record] = flag.Flag;
                        }
                    }
                    break;
                default:
                    throw new ArgumentException($"{action} is a gesture, resolved to rules before it is applied", nameof(actions));
            }
        }
        return project with
        {
            Layers = [.. project.Layers.Select(l => ReferenceEquals(l, edited) ? l with { Rules = rules, Created = created } : l)],
            Flags = flags,
        };
    }

    private static int IndexOf(List<Rule> rules, Rule rule, string layer) =>
        rules.FindIndex(r => r.Equals(rule)) is var at and >= 0 ? at : throw new InvalidOperationException($"Layer {layer} holds no such rule: {rule.Filter}");
}
