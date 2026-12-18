// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Frozen;
using System.Text.RegularExpressions;

namespace PatchStudio.Core.Records.Sets;

/// <summary>The words of a name or editor ID that tell one design from another.</summary>
internal static partial class SetWords
{
    private static readonly FrozenSet<string> Pieces = Of(
        "helmet helm hood hat cap circlet crown mask cowl headgear head cuirass armor armour chest torso body breastplate robe robes "
        + "outfit clothes clothing suit dress shirt pants trousers skirt top bottom gauntlets gloves bracers vambraces hands arm arms "
        + "left right leg legs boots shoes greaves feet sandals shield cloak cape scarf necklace amulet ring belt bag backpack "
        + "pauldrons tassets underarmor under piece plate gear set mantle sleeves stockings anklet anklets collar choker earrings earring bra panties "
        + "panty heels corset harness thighband thighbands leggings garter garters bracelet bracelets socks lingerie bodysuit jacket coat vest "
        + "shorts jeans boot glove sock bottoms headband veil wig tiara");

    private static readonly FrozenSet<string> Variants = Of(
        "red blue black white green brown grey gray yellow orange purple pink gold golden silver dark light heavy "
        + "var variant alt alternate version ver v a b c d e f hooded open closed clean dirty worn new old torn male female m f gnd "
        + "enchanted nif dds bgsm 1st first person 1stperson");

    private static readonly FrozenSet<string> Sides = Of("l r lft rgt");

    private static readonly FrozenSet<string> Stops = Of("of the an and with for in on to by de la le du");

    private static readonly FrozenSet<string> Numerals = Of("i ii iii iv v vi vii viii ix x xi xii");

    /// <summary>The text's words, upper case, split at a change from lower to upper case and from a letter to a digit.</summary>
    public static IReadOnlyList<string> Words(string? text) => [.. Parts(text).Select(w => w.ToUpperInvariant())];

    /// <summary>The text's words as written, split as <see cref="Words"/> splits them.</summary>
    public static IReadOnlyList<string> Parts(string? text) =>
        [.. NotWord().Split(LetterToDigit().Replace(LowerToUpper().Replace(text ?? "", "$1 $2"), "$1 $2")).Where(w => w.Length > 0)];

    /// <summary>Whether the word, in any case, names a kind of piece, such as HELMET or CUIRASS.</summary>
    public static bool Piece(string word) => Pieces.Contains(word);

    /// <summary>The words all the editor IDs share, in the first's order and each capitalized: <c>Elven</c> of <c>ArmorElvenCuirass</c> and <c>ArmorElvenBoots</c>.</summary>
    /// <param name="editorIds">The editor IDs.</param>
    /// <param name="pieces">Whether piece words are kept.</param>
    /// <param name="besides">Words left out.</param>
    public static string Shared(IReadOnlyList<string?> editorIds, bool pieces = false, string? besides = null)
    {
        ArgumentNullException.ThrowIfNull(editorIds);
        var words = editorIds.Select(p => Words(p).ToHashSet(StringComparer.Ordinal)).ToList();
        var left = Words(besides).ToHashSet(StringComparer.Ordinal);
        return string.Concat(Parts(editorIds is [var first, ..] ? first : null)
            .Where(w => (pieces || !Piece(w)) && !left.Contains(w.ToUpperInvariant()) && words.All(p => p.Contains(w.ToUpperInvariant())))
            .Select(w => char.ToUpperInvariant(w[0]) + w[1..]));
    }

    /// <summary>The words left once piece and variant words and those given are dropped.</summary>
    /// <param name="text">A name or editor ID.</param>
    /// <param name="drop">Further words to drop.</param>
    /// <param name="trailing">Whether a closing number or numeral, a variant's index, is dropped first.</param>
    public static IReadOnlyList<string> Stem(string? text, IReadOnlySet<string> drop, bool trailing)
    {
        var words = Words(text);
        var end = words.Count;
        while (trailing && end > 0 && (words[end - 1].All(char.IsDigit) || Numerals.Contains(words[end - 1])))
        {
            end--;
        }
        return [.. words.Take(end).Where(w => !Pieces.Contains(w) && !Variants.Contains(w) && !drop.Contains(w))];
    }

    /// <summary>Whether the keyword is a material keyword, and if so the words naming its material, upper case.</summary>
    /// <param name="keyword">A keyword's editor ID, such as <c>ArmorMaterialIronBanded</c>, whose words are IRON and BANDED.</param>
    public static IReadOnlyList<string>? Material(string keyword) => MaterialKeyword().Match(keyword) is { Success: true } match ? Words(match.Groups[1].Value) : null;

    /// <summary>The model codes the name carries, upper case: <c>T51</c> of <c>T-51 Left Arm</c>; not a version such as <c>V2</c>.</summary>
    public static IReadOnlySet<string> Models(string? name) =>
        Model().Matches(name ?? "").Select(m => (m.Groups[1].Value + m.Groups[2].Value).ToUpperInvariant()).ToHashSet(StringComparer.Ordinal);

    /// <summary>Whether the word, in any case, can name a design: not a piece, variant, side, number or small word.</summary>
    public static bool Design(string word) =>
        word.Length > 1 && !word.All(char.IsAsciiDigit) && !Pieces.Contains(word) && !Variants.Contains(word) && !Sides.Contains(word) && !Stops.Contains(word);

    private static FrozenSet<string> Of(string words) => words.Split(' ').ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    [GeneratedRegex("([a-z])([A-Z])")]
    private static partial Regex LowerToUpper();

    [GeneratedRegex(@"([A-Za-z])(\d)")]
    private static partial Regex LetterToDigit();

    [GeneratedRegex("^(?:DLC[12])?ArmorMaterial(.*)$", RegexOptions.IgnoreCase)]
    private static partial Regex MaterialKeyword();

    [GeneratedRegex(@"(?<![A-Za-z0-9])([A-UW-Za-uw-z])-?(\d+)(?![A-Za-z0-9])")]
    private static partial Regex Model();

    [GeneratedRegex(@"[\W_]+")]
    private static partial Regex NotWord();
}
