// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>
/// What a condition's field reads on a record, as <c>DynamicPatcher</c> reads it: an xEdit path, one followed through a link with
/// <c>:link:</c>, a count, or a special identifier. Each is null for a field PatchStudio does not read on the section's record type.
/// </summary>
internal static class CsOperands
{
    /// <summary>The field <c>BP</c> stands for.</summary>
    public const string Biped = "BOD2 - Biped Body Template\\First Person Flags";

    private const string Link = ":link:";
    private const string Count = ":keywordsCount";
    private const string Listed = "SPECIAL:LeveledItemReference:";
    private const string ListPrefix = "KEYWORDS:";

    private static readonly CsPath BipedFlags = CsPath.Of(Biped);
    private static readonly CsPath Effects = CsPath.Of("Effects");
    private static readonly CsPath Entry = CsPath.Of("Leveled List Entries\\Leveled List Entry\\LVLO\\Reference");

    /// <summary>The text a field reads, as xEdit's <c>GetElementEditValues</c> or the special identifier gives it; empty for an element the record lacks.</summary>
    /// <param name="field">The field as the condition names it.</param>
    /// <param name="recordType">The signature of the records the section sorts, or <see cref="CsPath.AnyType"/>.</param>
    public static Func<CsRecord, CsState, string>? Text(string field, string recordType)
    {
        if (field.StartsWith("SPECIAL:TagIdent", StringComparison.Ordinal))
        {
            return (_, state) => state.Ident;
        }
        switch (field)
        {
            case "SPECIAL:MasterESP":
                return (r, _) => r.Master;
            case "SPECIAL:WinningOverrideESP":
                return (r, _) => r.Winner;
            case "BP:flagsCount":
                return (r, _) => Number(BipedFlags.Resolve(r) is { } flags ? CsFlagsField.SetCount(flags.Value) : 0);
            case "BPNotFace:flagsCount":
                return (r, _) => Number(BipedFlags.Resolve(r) is { Field: CsFlagsField bits } flags ? bits.Matching(flags.Value, CsFlagNames.Biped.Where(f => !CsFlagNames.Face.Contains(f))) : 0);
            default:
                break;
        }
        if (field.StartsWith(Listed, StringComparison.Ordinal))
        {
            var path = CsPath.Of(field[Listed.Length..]);
            return Entry.Field("LVLI") is CsLinkField entry && Targets(entry).Any(s => path.Field(s) is not null)
                ? (r, _) => r.Listed() is { } listed ? path.Resolve(listed)?.Text ?? "" : ""
                : null;
        }
        if (field.StartsWith("SPECIAL:", StringComparison.Ordinal))
        {
            return null;
        }
        if (field.IndexOf(Link, StringComparison.Ordinal) is > 0 and var at)
        {
            var (from, to) = (CsPath.Of(field[..at]), CsPath.Of(field[(at + Link.Length)..]));
            return Signatures(recordType).Any(s => from.Field(s) is CsLinkField link && Targets(link).Any(t => to.Field(t) is not null))
                ? (r, _) => from.Resolve(r)?.Target is { } target ? to.Resolve(target)?.Text ?? "" : ""
                : null;
        }
        if (field.EndsWith(Count, StringComparison.Ordinal))
        {
            var path = CsPath.Of(field[..^Count.Length]);
            return path.ReadOn(recordType) ? (r, _) => Number(path.Resolve(r)?.Count ?? 0) : null;
        }
        var element = CsPath.Of(field == "BP" ? Biped : field);
        return element.ReadOn(recordType) ? (r, _) => element.Resolve(r)?.Text ?? "" : null;
    }

    /// <summary>
    /// The editor IDs a list field reads: <c>KEYWORDS</c> the record's keywords', <c>EFFECTS</c> its effects' base effects', <c>KEYWORDS:</c> and a
    /// path the keywords' there.
    /// </summary>
    public static Func<CsRecord, IEnumerable<string>>? Names(string field, string recordType) => field switch
    {
        "KEYWORDS" => r => r.Keywords,
        "EFFECTS" => Effects.ReadOn(recordType) ? r => (Effects.Resolve(r)?.Items ?? []).Select(e => e.Child("EFID")?.EditorId).OfType<string>() : null,
        _ when field.StartsWith(ListPrefix, StringComparison.Ordinal) => Keywords(field[ListPrefix.Length..], recordType),
        _ => null,
    };

    /// <summary>The editor IDs of the records a list of links at a path names, as <c>hasKeyword</c> reads them.</summary>
    public static Func<CsRecord, IEnumerable<string>>? Keywords(string field, string recordType)
    {
        var path = CsPath.Of(field);
        return Signatures(recordType).Any(s => path.Field(s) is CsListField) ? r => path.Resolve(r)?.EditorIds ?? [] : null;
    }

    /// <summary>The flags at a field, as <c>hasFlag</c> and <c>hasOnlyFlags</c> read them; <c>BP</c> is a body part's first person flags.</summary>
    public static CsPath? Flags(string field, string recordType)
    {
        var path = CsPath.Of(field == "BP" ? Biped : field);
        return Signatures(recordType).Any(s => path.Field(s) is CsFlagsField) ? path : null;
    }

    private static IEnumerable<string> Signatures(string recordType) => recordType == CsPath.AnyType ? CsRecordTypes.All : [recordType];

    private static IEnumerable<string> Targets(CsLinkField link) => CsRecordTypes.SignaturesOf(link.TargetType);

    private static string Number(int count) => count.ToString(CultureInfo.InvariantCulture);
}
