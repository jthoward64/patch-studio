// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Rules;

namespace PatchStudio.Core.Projects;

public static class LayerEdits
{
    /// <summary>The project with the actions applied: rules and created records to the layer, masks to the layers they name, flags,
    /// dismissals and acknowledgements to the project.</summary>
    /// <param name="project">The project.</param>
    /// <param name="layer">The ID of the layer the actions edit.</param>
    /// <param name="actions">Actions with no gestures, in order.</param>
    /// <exception cref="InvalidOperationException">The project holds no such layer, or a rule taken out or replaced, or a record taken out, is not in it.</exception>
    public static Project Apply(Project project, string layer, IEnumerable<ProjectAction> actions)
    {
        var edited = project.Layers.FirstOrDefault(l => l.Id == layer) ?? throw new InvalidOperationException($"The project has no layer {layer}");
        // made only once a rule or created record changes, so a step that only flags leaves the layer as it was
        RuleList? rules = null;
        List<CreateRecord>? created = null;
        Dictionary<Mutagen.Bethesda.Plugins.FormKey, FlagKind>? flags = null;
        Dictionary<Mutagen.Bethesda.Plugins.FormKey, IReadOnlySet<string>>? dismissals = null;
        List<Health.Acknowledgement>? acknowledged = null;
        Project? masked = null;
        foreach (var action in actions)
        {
            switch (action)
            {
                case AddRule add:
                    (rules ??= new(edited.Rules)).Add(add.Rule, null);
                    break;
                case RemoveRule remove:
                    Held((rules ??= new(edited.Rules)).Remove(remove.Rule), remove.Rule, layer);
                    break;
                case ReplaceRule replace:
                    Held((rules ??= new(edited.Rules)).Replace(replace.Old, replace.New), replace.Old, layer);
                    break;
                case CreateRecord create:
                    (created ??= [.. edited.Created]).Add(create);
                    break;
                case RemoveRecord remove:
                    created ??= [.. edited.Created];
                    if (created.RemoveAll(c => c.Record == remove.Record) == 0)
                    {
                        throw new InvalidOperationException($"Layer {layer} creates no record {remove.Record}");
                    }
                    (rules ??= new(edited.Rules)).RemoveAll(r => RuleScope.Forms(r.Filter) is { Count: 1 } forms && forms.Contains(remove.Record));
                    break;
                case SetFlag flag:
                    flags ??= [with(project.Flags)];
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
                case MaskEdits mask:
                    masked = mask.Unmask ? LayerOperations.Unmask(masked ?? project, mask.Layer, mask.Entries) : LayerOperations.Mask(masked ?? project, mask.Layer, mask.Entries);
                    break;
                case DismissSuggestion dismiss:
                    dismissals ??= [with(project.Dismissals)];
                    foreach (var record in dismiss.Records)
                    {
                        dismissals[record] = new HashSet<string>(dismissals.GetValueOrDefault(record) ?? new HashSet<string>(), StringComparer.Ordinal) { dismiss.Trait };
                    }
                    break;
                case AcknowledgeFindings acknowledge:
                    acknowledged ??= [.. project.Acknowledged];
                    acknowledged.RemoveAll(acknowledge.Items.Contains);
                    if (!acknowledge.Clear)
                    {
                        acknowledged.AddRange(acknowledge.Items.Distinct());
                    }
                    break;
                default:
                    throw new ArgumentException($"{action} is a gesture, resolved to rules before it is applied", nameof(actions));
            }
        }
        var layers = (masked ?? project).Layers;
        return project with
        {
            Layers = rules is null && created is null
                ? layers
                : [.. layers.Select(l => l.Id == layer ? l with { Rules = rules?.Rules ?? l.Rules, Created = created ?? l.Created } : l)],
            Flags = flags ?? project.Flags,
            Dismissals = dismissals ?? project.Dismissals,
            Acknowledged = acknowledged ?? project.Acknowledged,
        };
    }

    private static void Held(bool found, Rule rule, string layer)
    {
        if (!found)
        {
            throw new InvalidOperationException($"Layer {layer} holds no such rule: {rule.Filter}");
        }
    }
}
