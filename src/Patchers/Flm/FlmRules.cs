// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Flm;

/// <summary>FLM's configs as rules, their forms looked up as FLM does at data load (Manipulator.hpp:743-1486).</summary>
/// <param name="config">The configs.</param>
/// <param name="collections">Their collections.</param>
/// <param name="modlist">Finds the forms.</param>
/// <param name="records">The lists copied, as the plugins, the project's Edits and the frameworks before FLM leave them; <paramref name="modlist"/>'s when null.</param>
internal sealed class FlmRules(FlmConfig config, FlmCollections collections, IModlistContext modlist, IRuntimeRecords? records)
{
    /// <summary>The <see cref="FrameworkAction.Key"/> of a collection's members, its value the collection's <see cref="FlmCollections.Definition"/>.</summary>
    public const string CollectionKey = "Collection";

    /// <summary>The <see cref="FrameworkAction.Key"/> of a form named by a runtime form ID past the game's own masters, its value as written.</summary>
    public const string RuntimeIdKey = "RuntimeId";

    /// <summary>The <see cref="FrameworkAction.Key"/> of a mod event's additions, its value <c>Event|forms</c>.</summary>
    public const string ModEventKey = "ModEvent";

    private readonly Dictionary<string, IReadOnlyList<FormKey>> _aliases = [with(StringComparer.Ordinal)];
    private readonly Dictionary<string, IReadOnlyList<Change>> _groups = [with(StringComparer.Ordinal)];

    /// <summary>Each line's rules in the order FLM applies them: pair and vanilla list keys first, then FormList lines.</summary>
    /// <remarks>A pair is two rules, one per list, each addition naming the other half; a collection's members are a
    /// <see cref="FrameworkAction"/> naming it, its members worked out by <see cref="FlmMembership.Members"/>.</remarks>
    public static IReadOnlyList<Rule> Resolve(FlmConfig config, FlmCollections collections, IModlistContext modlist, IRuntimeRecords? records = null) =>
        new FlmRules(config, collections, modlist, records).Resolve();

    /// <summary>Whether any line copies a list, so its rule depends on what that list holds.</summary>
    public static bool CopiesLists(FlmConfig config) => config.Entries.SelectMany(Items).OfType<FlmItem.ListCopy>().Any();

    private static IReadOnlyList<FlmItem> Items(FlmEntry entry) => entry switch
    {
        FlmEntry.Group group => group.Items,
        FlmEntry.Add add => add.Items,
        FlmEntry.ModEvent modEvent => modEvent.Items,
        _ => [],
    };

    private List<Rule> Resolve()
    {
        List<(FlmApply Apply, Rule Rule)> staged = [];
        foreach (var entry in config.Entries)
        {
            switch (entry)
            {
                case FlmEntry.Alias alias:
                    Alias(alias);
                    break;
                case FlmEntry.Group group:
                    Group(group);
                    break;
                case FlmEntry.Add add when Destinations(add.Destination) is { Count: > 0 } lists && Changes(add.Items) is { Count: > 0 } changes:
                    staged.Add((add.Apply, new Rule(Lists(lists), changes, add.Source)));
                    break;
                case FlmEntry.ModEvent modEvent when Destinations(modEvent.Destination) is { Count: > 0 } lists && Changes(modEvent.Items) is { Count: > 0 } changes:
                    staged.Add((FlmApply.FormList, new Rule(Lists(lists), [new FrameworkAction(FlmFramework.Id, ModEventKey, $"{modEvent.Event}|{Written(changes)}")], modEvent.Source)));
                    break;
                case FlmEntry.Pair pair:
                    staged.AddRange(Pair(pair).Select(r => (pair.Lists.Apply, r)));
                    break;
                default:
                    break;
            }
        }
        return [.. staged.OrderBy(s => s.Apply).Select(s => s.Rule)];
    }

    // a second alias of a name is invalid, as is one naming no form list; its references are looked up all the same
    private void Alias(FlmEntry.Alias alias)
    {
        List<FormKey> lists = [.. alias.Lists.Select(List).OfType<FormKey>()];
        if (lists.Count > 0)
        {
            _aliases.TryAdd(alias.Name, lists);
        }
    }

    // a group's #name is a collection only
    private void Group(FlmEntry.Group group)
    {
        List<Change> forms = [.. group.Items.SelectMany(i => i is FlmItem.Named named ? Collection(named.Name) : Changes([i]))];
        if (forms.Count > 0)
        {
            _groups.TryAdd(group.Name, forms);
        }
    }

    private IEnumerable<Rule> Pair(FlmEntry.Pair pair)
    {
        if (List(new FlmReference.EditorId(pair.Lists.First)) is not { } firstList || List(new FlmReference.EditorId(pair.Lists.Second)) is not { } secondList
            || pair.First.Resolve(modlist) is not { } first || pair.Second.Resolve(modlist) is not { } second)
        {
            return [];
        }
        return
        [
            new Rule(new FormIs(firstList), [new AddToFormList(first, new FormListEntry(secondList, second))], pair.Source),
            new Rule(new FormIs(secondList), [new AddToFormList(second, new FormListEntry(firstList, first))], pair.Source),
        ];
    }

    private List<FormKey> Destinations(FlmDestination destination) => destination switch
    {
        FlmDestination.Alias alias => [.. _aliases.GetValueOrDefault(alias.Name, [])],
        FlmDestination.List list => List(list.Reference) is { } form ? [form] : [],
        FlmDestination.Vanilla vanilla => List(new FlmReference.EditorId(vanilla.EditorId)) is { } form ? [form] : [],
        _ => [],
    };

    // forms found, in order; what is not simulated is carried as written
    private List<Change> Changes(IEnumerable<FlmItem> items) =>
    [
        .. items.SelectMany(item => item switch
        {
            FlmItem.Form { Reference: FlmReference.RuntimeId runtime } when runtime.Resolve(modlist) is null => [new FrameworkAction(FlmFramework.Id, RuntimeIdKey, runtime.Text)],
            FlmItem.Form form => form.Reference.Resolve(modlist) is { } found ? [new AddToFormList(found)] : [],
            FlmItem.ListCopy copy => List(copy.List) is { } list ? Contents(list, modlist, records).Select(f => (Change)new AddToFormList(f)) : [],
            FlmItem.Named named => _groups.GetValueOrDefault(named.Name, []).Concat(Collection(named.Name)),
            _ => [],
        }),
    ];

    private IEnumerable<Change> Collection(string name) =>
        collections.Declares(name) ? [new FrameworkAction(FlmFramework.Id, CollectionKey, collections.Definition(name))] : [];

    private FormKey? List(FlmReference reference) =>
        reference.Resolve(modlist) is { } form && modlist.Record(form, "FormList") is not null ? form : null;

    /// <summary>A form list's items as FLM finds them at data load.</summary>
    public static IEnumerable<FormKey> Contents(FormKey list, IModlistContext modlist, IRuntimeRecords? records) =>
        (records?.Record(list, "FormList") ?? modlist.Record(list, "FormList"))?.FormListItems ?? [];

    private static RuleFilter Lists(List<FormKey> lists) =>
        lists.Distinct().ToList() is [var one] ? new FormIs(one) : new AnyOf([.. lists.Distinct().Select(l => new FormIs(l))]);

    private static string Written(IEnumerable<Change> changes) => string.Join(',', changes.Select(c => c switch
    {
        AddToFormList add => FormRefs.Tilde(add.Item),
        FrameworkAction { Key: CollectionKey } collection => "#" + FlmCollections.NameOf(collection.Value),
        FrameworkAction action => action.Value,
        _ => throw new System.Diagnostics.UnreachableException(),
    }));
}
