// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Contract;

/// <param name="Name">Unique within the patcher; qualified as <c>patcherId:name</c> elsewhere.</param>
/// <param name="DisplayName">What the user sees.</param>
/// <param name="Description">What the Recipe selects.</param>
public sealed record RecipeInfo(string Name, string DisplayName, string? Description = null);

/// <summary>Picks Traits for records: always-on suggestions, and more when the user runs it.</summary>
public interface IRecipe
{
    /// <summary>Identity and description.</summary>
    RecipeInfo Info { get; }

    /// <summary>The type of run it belongs to; null when it only makes always-on suggestions, which the host's Apply Suggestions takes.</summary>
    RecipeType? Type => null;

    /// <summary>The record types it suggests for, as <see cref="IRecordContext.RecordType"/> names them.</summary>
    IReadOnlySet<string> RecordTypes { get; }

    /// <summary>What a run of its type asks the user, read through <see cref="RecipeAsk.Value{T}(RecipeSetting{T})"/>.</summary>
    IReadOnlyList<RecipeSetting> Settings => [];

    /// <summary>Qualified names (<c>patcherId:name</c>) of every Trait it can suggest; any patcher's.</summary>
    /// <remarks>A run replacing what records have takes these off first.</remarks>
    IReadOnlySet<string> Traits { get; }

    /// <summary>Whose meshes each of <see cref="Traits"/> is measured on, by qualified name; one left out does not depend on meshes.</summary>
    /// <remarks>A run measuring one sex replaces only Traits measured on that sex alone, or on none.</remarks>
    IReadOnlyDictionary<string, IReadOnlySet<MaleFemaleGender>> Measured => new Dictionary<string, IReadOnlySet<MaleFemaleGender>>();

    /// <summary>The Traits the Recipe suggests for the record, each with why.</summary>
    /// <param name="record">The record with the project's Edits applied.</param>
    /// <param name="ask">What is asked.</param>
    IEnumerable<Suggestion> Suggest(IRecordContext record, RecipeAsk ask);

    /// <summary>In a run, Edits the Recipe makes on the record itself rather than through a Trait, such as a value worked out for it, and on records it
    /// makes through <see cref="RecipeAsk.Records"/>.</summary>
    /// <remarks>Applied as the user's own Edits, each in place of one the user made to the same part.</remarks>
    /// <param name="record">The record with the project's Edits applied.</param>
    /// <param name="ask">What is asked; <see cref="RecipeAsk.Running"/> is true.</param>
    IEnumerable<Edit> Edits(IRecordContext record, RecipeAsk ask) => [];
}

/// <param name="Modlist">The modlist as the record asked about sees it: each record another links to as the layers below the run leave it, with what
/// installed frameworks do to it, and the records those layers create; what is read through it counts as the run's input.</param>
/// <param name="Dismissed">Qualified names the user dismissed for the record; not offered, and suggesting nothing in turn.</param>
/// <param name="Running">Whether the user runs the Recipe, so it also suggests what it is less sure of; otherwise only what is shown always.</param>
/// <param name="Sex">Whose meshes to measure; null for both.</param>
public sealed record RecipeAsk(IModlistContext Modlist, IReadOnlySet<string> Dismissed, bool Running = false, MaleFemaleGender? Sex = null)
{
    /// <summary>The keywords the record carries only because other suggestions are assumed taken, to see what follows from them.</summary>
    public IReadOnlySet<FormKey> Assumed { get; init; } = new HashSet<FormKey>();

    /// <summary>Qualified names of the Traits the run replaces: suggest them even where the record shows one already, unless it shows that one.</summary>
    public IReadOnlySet<string> Replacing { get; init; } = new HashSet<string>();

    /// <summary>Makes records of the project's own for the run's Edits; null outside a run.</summary>
    public IRecordMaker? Records { get; init; }

    /// <summary>The values the user picked for the run's settings, by <see cref="RecipeSetting.Id"/>; empty outside a run.</summary>
    public IReadOnlyDictionary<string, object> Settings { get; init; } = new Dictionary<string, object>();

    /// <summary>The value picked for a setting, or its default where none was.</summary>
    /// <typeparam name="T">The setting's value type.</typeparam>
    /// <param name="setting">The setting.</param>
    public T Value<T>(RecipeSetting<T> setting)
        where T : notnull =>
        Settings.TryGetValue((setting ?? throw new ArgumentNullException(nameof(setting))).Id, out var value) && value is T picked ? picked : setting.Default;

    /// <summary>Always-on suggestions with nothing dismissed, reading the modlist given.</summary>
    public static RecipeAsk Shown(IModlistContext modlist) => new(modlist, new HashSet<string>());
}

/// <param name="Trait">The suggested Trait's qualified name.</param>
/// <param name="Reason">Why, such as the word in the name or the keyword already there.</param>
/// <param name="Sex">Whose meshes it was measured on; null when it does not depend on them.</param>
/// <param name="Fallback">Whether it is a default: left out where another of its exclusive group is suggested, and built on only once nothing else would replace it.</param>
/// <param name="Rule">The installed rule line that decided it, whose <paramref name="Reason"/> is the same for every record it decides; null when none did.</param>
/// <param name="Value">What to set an <see cref="IValueTrait"/> to; null for any other Trait.</param>
public sealed record Suggestion(string Trait, string Reason, MaleFemaleGender? Sex = null, bool Fallback = false, RuleSource? Rule = null, TraitValue? Value = null);
