// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Resources;

/// <summary>One test of a rule's filter as the user reads it, such as <c>has keyword ArmorHeavy</c>.</summary>
internal static class FilterText
{
    /// <param name="test">A filter that is no combination of others.</param>
    /// <param name="formName">A form's name or editor ID.</param>
    public static string Of(RuleFilter test, Func<FormKey, string> formName) => test switch
    {
        HasKeyword has => Formats.Format(Formats.FilterHasKeyword, Keyword(has.Keyword, formName)),
        EffectHasKeyword has => Formats.Format(Formats.FilterEffectHasKeyword, Keyword(has.Keyword, formName)),
        TextMatches text => Cased(Formats.Format(text.Match == TextMatch.Equals ? Formats.FilterTextEquals : Formats.FilterTextContains, Source(text.Source), text.Text), text.Case),
        DefinedIn defined => Cased(Formats.Format(Formats.FilterDefinedIn, defined.Plugin), defined.Case),
        InRange { Min: { } min, Max: { } max } range => Formats.Format(Formats.FilterFromTo, RecordLabels.Field(range.Field), RecordLabels.Number(min), RecordLabels.Number(max)),
        InRange { Min: { } min } range => Formats.Format(Formats.FilterAtLeast, RecordLabels.Field(range.Field), RecordLabels.Number(min)),
        InRange { Max: { } max } range => Formats.Format(Formats.FilterAtMost, RecordLabels.Field(range.Field), RecordLabels.Number(max)),
        HasBipedSlot slot => Formats.Format(Formats.FilterHasSlot, slot.Slot),
        LinksTo links => Formats.Format(Formats.FilterLinksTo, RecordLabels.Link(links.Link), formName(links.Form)),
        InList list => Formats.Format(Formats.FilterInList, RecordLabels.List(list.List), formName(list.Form)),
        TraitIs trait => Formats.Format(Formats.FilterTraitIs, trait.Trait, trait.Value),
        FormIs form => Formats.Format(Formats.FilterFormIs, formName(form.Form)),
        IsDeleted => Strings.FilterIsDeleted,
        Chance chance => Formats.Format(Formats.FilterChance, RecordLabels.Number(chance.Percent)),
        LinkedRecord linked => Formats.Format(Formats.FilterLinked, RecordLabels.Link(linked.Link), Of(linked.Filter, formName)),
        RecordTypeIs type => type.RecordType,
        FrameworkFilter framework => $"{framework.Key} = {framework.Value}",
        _ => test.ToString(),
    };

    private static string Keyword(KeywordRef keyword, Func<FormKey, string> formName) => keyword switch
    {
        KeywordForm form => formName(form.FormKey),
        RuntimeKeyword created => created.EditorId,
        _ => throw new System.Diagnostics.UnreachableException(),
    };

    private static string Source(TextSource source) => source switch
    {
        TextSource.EditorId => Strings.FilterSourceEditorId,
        TextSource.Name => Strings.FilterSourceName,
        TextSource.KeywordEditorIds => Strings.FilterSourceKeywords,
        TextSource.Model => Strings.FilterSourceModel,
        TextSource.MaleSkeletonModel => Strings.FilterSourceMaleSkeleton,
        TextSource.FemaleSkeletonModel => Strings.FilterSourceFemaleSkeleton,
        _ => source.ToString(),
    };

    private static string Cased(string text, TextCase textCase) => textCase == TextCase.Exact ? Formats.Format(Formats.FilterMatchingCase, text) : text;
}
