// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Facts;

/// <summary>Something about an outfit a user can say of it whatever keywords describe it, such as what its top is.</summary>
/// <param name="Id">Names it in mappings, presets and the app's text.</param>
/// <param name="States">What it can be; <see cref="OutfitFacts.None"/>, for none of them, comes on top of these.</param>
/// <param name="AskedWhen">It is asked only while one of these holds; null to ask it always.</param>
/// <param name="Default">The state it takes once asked while nothing says it, such as opaque for how see-through a garment is; null for none.</param>
/// <param name="HiddenWhen">It is not asked while any of these holds, such as a bra's question for a helmet; null to hide it never.</param>
/// <param name="RuledOut">States it cannot be while another fact is as said, such as a covered top on bikini armor; null for none.</param>
/// <param name="Defaults">
/// States it takes in place of <paramref name="Default"/> while another fact is as said, such as a low flash risk for a short skirt; saying that other
/// fact sets it to them again. Null for none.
/// </param>
public sealed record OutfitFact(
    string Id, IReadOnlyList<string> States, IReadOnlyList<FactIs>? AskedWhen = null, string? Default = null, IReadOnlyList<FactIs>? HiddenWhen = null,
    IReadOnlyList<FactExcludes>? RuledOut = null, IReadOnlyList<FactDefault>? Defaults = null)
{
    /// <returns>The state it takes given the answers so far while nothing says it; null for none.</returns>
    public string? DefaultFor(IReadOnlyDictionary<string, string> answers) => Defaults?.FirstOrDefault(d => d.When.Holds(answers))?.State ?? Default;
}

/// <summary>The state a fact takes by default while another fact is as said.</summary>
/// <param name="When">The other fact as it sets the default.</param>
/// <param name="State">The state taken.</param>
public sealed record FactDefault(FactIs When, string State);

/// <summary>States a fact cannot be while another fact is one of some states.</summary>
/// <param name="When">The other fact as it rules them out.</param>
/// <param name="States">The states ruled out.</param>
public sealed record FactExcludes(FactIs When, IReadOnlyList<string> States);

/// <summary>A fact being one of some of its states.</summary>
public sealed record FactIs(string Fact, IReadOnlyList<string> States)
{
    /// <summary>A fact being one of the states named.</summary>
    public FactIs(string fact, string state, params string[] more) : this(fact, [state, .. more])
    {
    }

    /// <summary>Whether the answers given hold it; a fact not answered is <see cref="OutfitFacts.None"/>.</summary>
    public bool Holds(IReadOnlyDictionary<string, string> answers) => States.Contains(answers.GetValueOrDefault(Fact) ?? OutfitFacts.None);
}

/// <summary>Traits of a patcher saying, together, that each of some facts is one of its states.</summary>
/// <param name="When">The facts it says, all of them at once.</param>
/// <param name="Traits">The patcher's Traits, named as in <see cref="TraitInfo.Name"/>.</param>
/// <param name="WriteOnly">
/// Whether the Traits are only written for the facts, never read as saying them, as one keyword several facts each put on cannot say which of them
/// holds.
/// </param>
/// <param name="CoveredByAll">Whether its vocabulary reads an outfit covering all as covering what it says, so it need not be said of one.</param>
public sealed record FactKeywords(IReadOnlyList<FactIs> When, IReadOnlyList<string> Traits, bool WriteOnly = false, bool CoveredByAll = false)
{
    /// <summary>Whether the answers given hold every fact it says.</summary>
    public bool Holds(IReadOnlyDictionary<string, string> answers) => When.All(w => w.Holds(answers));
}
