// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>One part of a <c>SPECIAL:</c> rule value, as <c>DynamicPatcher._processSpecialTagIdent</c> applies it.</summary>
internal abstract record CsAction
{
    private const string Prefix = "SPECIAL";

    // the actions Complex Sorter applies; another name it warns of and passes over
    private static readonly HashSet<string> Known =
    [
        "PluginScript", "AddKeyword", "EndRuleset", "PregReplace", "SetFieldValue", "SetFieldRecRef", "RemoveINRD", "FindCustomTag", "FindCustomTagLVLI",
        "FindCustomTagLVLIOverride", "RemoveKeyword", "RecordScript", "SetVar",
    ];

    /// <returns>Null for an action PatchStudio does not apply, and for one naming what the load order or the record type lacks.</returns>
    public static CsAction? Parse(string text, CsReading reading) => CsNames.Split(text.Trim(), ':') switch
    {
        [Prefix, "EndRuleset"] => new CsEndRuleset(),
        [Prefix, "AddKeyword", var keyword] => Keyword("KWDA", keyword, reading),
        [Prefix, "AddKeyword", var path, var keyword] => Keyword(path, keyword, reading),
        [Prefix, "SetFieldRecRef", var path, var signature, var editorId] => Link(path, signature, editorId, reading),
        [_, var name, ..] when !Known.Contains(name) => new CsUnknownAction(),
        [_] => new CsUnknownAction(),
        _ => null,
    };

    // KEYWORDS is read as the record's keywords, as xEdit finds the Keywords struct by that name
    private static CsEdit? Keyword(string path, string editorId, CsReading reading)
    {
        var kind = path is "KEYWORDS" ? CsEditKind.Keyword
            : reading.Signatures.Select(s => CsPath.Of(path).Field(s)).OfType<CsListField>().FirstOrDefault()?.Adds;
        return kind is { } adds && reading.Targets.Keyword(editorId) is { } target ? new CsEdit(adds, target, editorId, null, reading.RecordType) : null;
    }

    private static CsEdit? Link(string path, string signature, string editorId, CsReading reading) =>
        reading.Signatures.Select(s => CsPath.Of(path).Field(s)).OfType<CsLinkField>().FirstOrDefault(f => f.Sets is not null) is { Sets: { } link } field
        && CsRecordTypes.SignaturesOf(field.TargetType).Contains(signature, StringComparer.Ordinal)
        && reading.Targets.Record(signature, editorId) is { } target
            ? new CsEdit(CsEditKind.Link, target, editorId, link, reading.RecordType)
            : null;
}

/// <summary>Stops the rule set the rule is in, without a tag.</summary>
internal sealed record CsEndRuleset : CsAction;

/// <summary>An action Complex Sorter does not know, such as <c>SPECIAL: EndRuleset</c> with a space, which it warns of and passes over.</summary>
internal sealed record CsUnknownAction : CsAction;

/// <summary>A change to the record, which a Trait of its own applies.</summary>
/// <param name="Kind">What it changes.</param>
/// <param name="Target">The keyword it adds, or the form it sets the link to.</param>
/// <param name="EditorId">The target's editor ID.</param>
/// <param name="Link">The link it sets, for <see cref="CsEditKind.Link"/>.</param>
/// <param name="RecordType">The signature of the records its section sorts, or <see cref="CsPath.AnyType"/>.</param>
internal sealed record CsEdit(CsEditKind Kind, FormKey Target, string EditorId, RecordLink? Link, string RecordType) : CsAction
{
    /// <summary>The name of the Trait that applies it, the same for every rule making the same change.</summary>
    public string Trait => Kind switch
    {
        CsEditKind.Keyword => $"ComplexSorter.Keyword.{EditorId}",
        CsEditKind.AttachParentSlot => $"ComplexSorter.AttachParentSlot.{EditorId}",
        _ => $"ComplexSorter.{Link}.{EditorId}",
    };
}
