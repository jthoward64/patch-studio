// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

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

    /// <returns>Null for an action PatchStudio does not apply, and for one on a field the record type lacks.</returns>
    public static CsAction? Parse(string text, CsReading reading) => CsNames.Split(text.Trim(), ':') switch
    {
        [Prefix, "EndRuleset"] => new CsEndRuleset(),
        [Prefix, "AddKeyword", var keyword] => Keyword("KWDA", keyword, reading),
        [Prefix, "AddKeyword", var path, var keyword] => Keyword(path, keyword, reading),
        [Prefix, "SetFieldRecRef", var path, var signature, var editorId] => Link(path, signature, editorId, reading),
        [Prefix, "FindCustomTag", var section] => new CsFindTag(section, false),
        [Prefix, "FindCustomTagLVLI" or "FindCustomTagLVLIOverride", var section] => new CsFindTag(section, true),
        [_, var name, ..] when !Known.Contains(name) => new CsUnknownAction(),
        [_] => new CsUnknownAction(),
        _ => null,
    };

    // KEYWORDS is read as the record's keywords, as xEdit finds the Keywords struct by that name
    private static CsEdit? Keyword(string path, string editorId, CsReading reading)
    {
        var kind = path is "KEYWORDS" ? CsEditKind.Keyword
            : reading.Signatures.Select(s => CsPath.Of(path).Field(s)).OfType<CsListField>().FirstOrDefault()?.Adds;
        return kind is { } adds ? new CsEdit(adds, editorId, CsEdit.Keyword, null, reading.RecordType) : null;
    }

    private static CsEdit? Link(string path, string signature, string editorId, CsReading reading) =>
        reading.Signatures.Select(s => CsPath.Of(path).Field(s)).OfType<CsLinkField>().FirstOrDefault(f => f.Sets is not null) is { Sets: { } link } field
        && CsRecordTypes.SignaturesOf(field.TargetType).Contains(signature, StringComparer.Ordinal)
            ? new CsEdit(CsEditKind.Link, editorId, signature, link, reading.RecordType)
            : null;
}

/// <summary>Stops the rule set the rule is in, without a tag.</summary>
internal sealed record CsEndRuleset : CsAction;

/// <summary>
/// The tag ident of the first line of a naming rule section whose keywords the record has, each or <c>*</c>, as
/// <c>DynamicPatcher._findTagForWeaponByDynRules</c> finds it; when one does, it is the rule's ident.
/// </summary>
/// <param name="Section">The section, such as <c>_custom_naming_no_innr_weapons</c>.</param>
/// <param name="Listed">Whether it tests the record a leveled list's first entry names, followed through leveled lists.</param>
internal sealed record CsFindTag(string Section, bool Listed) : CsAction
{
    public string? Find(CsRecord record, CsState state)
    {
        if ((Listed ? record.Listed() : record) is not { } tested || state.Naming(Section) is not { } lines)
        {
            return null;
        }
        foreach (var (key, value) in lines)
        {
            if (key is not ("ADD_EMPTY_RULESET" or "MODIFICATION_INSTRUCTIONS")
                && key.Split(',').Select(k => k.Trim()).All(k => k == "*" || (k.Contains(':', StringComparison.Ordinal) ? tested.KeywordsByFile : tested.Keywords).Contains(k)))
            {
                return value;
            }
        }
        return null;
    }
}

/// <summary>An action Complex Sorter does not know, such as <c>SPECIAL: EndRuleset</c> with a space, which it warns of and passes over.</summary>
internal sealed record CsUnknownAction : CsAction;

/// <summary>A change to the record, which a Trait of its own applies.</summary>
/// <param name="Kind">What it changes.</param>
/// <param name="EditorId">The editor ID of the keyword it adds, or of the record it sets the link to.</param>
/// <param name="Signature">The signature of the record <paramref name="EditorId"/> names.</param>
/// <param name="Link">The link it sets, for <see cref="CsEditKind.Link"/>.</param>
/// <param name="RecordType">The signature of the records its section sorts, or <see cref="CsPath.AnyType"/>.</param>
internal sealed record CsEdit(CsEditKind Kind, string EditorId, string Signature, RecordLink? Link, string RecordType) : CsAction
{
    public const string Keyword = "KYWD";

    /// <summary>The name of the Trait that applies it, the same for every rule making the same change.</summary>
    public string Trait => Kind switch
    {
        CsEditKind.Keyword => $"ComplexSorter.Keyword.{EditorId}",
        CsEditKind.AttachParentSlot => $"ComplexSorter.AttachParentSlot.{EditorId}",
        _ => $"ComplexSorter.{Link}.{EditorId}",
    };
}
