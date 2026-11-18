// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Patchers.Flm;

/// <summary>When <c>AddAll</c> applies an entry's additions (Manipulator.hpp:284-296).</summary>
internal enum FlmApply
{
    Plant,
    BToys,
    GToys,
    HairColors,
    AtronachForge,
    AtronachForgeSigil,
    FormList,
}

/// <summary>An item of a list of forms (Manipulator.hpp:1434-1486).</summary>
internal abstract record FlmItem
{
    /// <summary>One form.</summary>
    public sealed record Form(FlmReference Reference) : FlmItem;

    /// <summary><c>*List</c>: the list's forms as plugins leave it.</summary>
    public sealed record ListCopy(FlmReference List) : FlmItem;

    /// <summary><c>#Name</c>: a group's forms and a collection's; in a group, a collection's only.</summary>
    public sealed record Named(string Name) : FlmItem;
}

/// <summary>The form lists an entry adds to.</summary>
internal abstract record FlmDestination
{
    /// <summary><c>#Name</c>: an alias's lists.</summary>
    public sealed record Alias(string Name) : FlmDestination;

    /// <summary>One list.</summary>
    public sealed record List(FlmReference Reference) : FlmDestination;

    /// <summary>A vanilla list FLM finds by editor ID.</summary>
    public sealed record Vanilla(string EditorId) : FlmDestination;
}

/// <summary>A config line FLM parses, its references not yet looked up.</summary>
/// <param name="Source">The line.</param>
internal abstract record FlmEntry(RuleSource Source)
{
    /// <summary><c>Alias = Name|List,...</c>.</summary>
    public sealed record Alias(RuleSource Source, string Name, IReadOnlyList<FlmReference> Lists) : FlmEntry(Source);

    /// <summary><c>Group = Name|Item,...</c>.</summary>
    public sealed record Group(RuleSource Source, string Name, IReadOnlyList<FlmItem> Items) : FlmEntry(Source);

    /// <summary>A FormList, BToys, GToys or HairColors line whose filter is met.</summary>
    public sealed record Add(RuleSource Source, FlmApply Apply, FlmDestination Destination, IReadOnlyList<FlmItem> Items) : FlmEntry(Source);

    /// <summary>A pair key's line whose filter is met.</summary>
    public sealed record Pair(RuleSource Source, FlmPair Lists, FlmReference First, FlmReference Second) : FlmEntry(Source);

    /// <summary><c>Collection = Name|FormType|Keyword,-Keyword,...[|Filter]</c>, its form type in lower case and its filter decided.</summary>
    public sealed record Collection(RuleSource Source, string Name, string FormType, IReadOnlyList<FlmCollectionKeyword> Keywords, FlmFilterResult Filter)
        : FlmEntry(Source);

    /// <summary><c>ModEvent = Event|List|Item,...</c>: additions made when another mod sends the event.</summary>
    public sealed record ModEvent(RuleSource Source, string Event, FlmDestination Destination, IReadOnlyList<FlmItem> Items) : FlmEntry(Source);
}

/// <summary>A keyword a collection's members must have, or must not when excluded.</summary>
internal sealed record FlmCollectionKeyword(FlmReference Keyword, bool Excluded);
