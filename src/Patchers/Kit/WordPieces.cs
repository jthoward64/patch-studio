// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text;

namespace PatchStudio.Patchers.Kit;

/// <summary>
/// BERT's uncased WordPiece tokenizer as Hugging Face's <c>tokenizers</c> runs it with no special tokens: control
/// characters dropped, whitespace made spaces, CJK ideographs set apart, accents stripped, lowercased, split at whitespace
/// and punctuation, then each word cut into the longest pieces the vocabulary has, a word with a piece it lacks unknown.
/// </summary>
public sealed class WordPieces
{
    private const string Continued = "##";
    private const int LongestWord = 100;

    private readonly Dictionary<string, int> _ids;

    /// <summary>A tokenizer over a vocabulary.</summary>
    /// <param name="vocabulary">The pieces, each at its id.</param>
    /// <param name="unknown">The id of the unknown piece.</param>
    public WordPieces(IReadOnlyList<string> vocabulary, int unknown)
    {
        ArgumentNullException.ThrowIfNull(vocabulary);
        _ids = vocabulary.Index().ToDictionary(v => v.Item, v => v.Index, StringComparer.Ordinal);
        Unknown = unknown;
    }

    /// <summary>The id of the unknown piece.</summary>
    public int Unknown { get; }

    /// <summary>The ids of a text's pieces in order.</summary>
    /// <param name="text">The text.</param>
    public IReadOnlyList<int> Ids(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        List<int> ids = [];
        foreach (var word in Words(Normalized(text)))
        {
            Pieces(word, ids);
        }
        return ids;
    }

    private void Pieces(Rune[] word, List<int> ids)
    {
        if (word.Length > LongestWord)
        {
            ids.Add(Unknown);
            return;
        }
        var start = ids.Count;
        for (var from = 0; from < word.Length;)
        {
            var found = -1;
            var to = word.Length;
            for (; to > from; to--)
            {
                var piece = (from > 0 ? Continued : "") + string.Concat(word[from..to].Select(r => r.ToString()));
                if (_ids.TryGetValue(piece, out found))
                {
                    break;
                }
            }
            if (to == from)
            {
                ids.RemoveRange(start, ids.Count - start);
                ids.Add(Unknown);
                return;
            }
            ids.Add(found);
            from = to;
        }
    }

    private static string Normalized(string text)
    {
        var cleaned = new StringBuilder(text.Length);
        foreach (var rune in text.EnumerateRunes())
        {
            if (rune.Value is 0 or 0xFFFD || Control(rune))
            {
                continue;
            }
            if (Space(rune))
            {
                cleaned.Append(' ');
            }
            else if (Ideograph(rune.Value))
            {
                cleaned.Append(' ').Append(rune).Append(' ');
            }
            else
            {
                cleaned.Append(rune);
            }
        }
        var lowered = new StringBuilder(cleaned.Length);
        foreach (var rune in cleaned.ToString().Normalize(NormalizationForm.FormD).EnumerateRunes())
        {
            if (Rune.GetUnicodeCategory(rune) != UnicodeCategory.NonSpacingMark)
            {
                lowered.Append(Rune.ToLowerInvariant(rune));
            }
        }
        return lowered.ToString();
    }

    private static IEnumerable<Rune[]> Words(string text)
    {
        List<Rune> word = [];
        foreach (var rune in text.EnumerateRunes())
        {
            if (Rune.IsWhiteSpace(rune) || Punctuation(rune))
            {
                if (word.Count > 0)
                {
                    yield return [.. word];
                    word.Clear();
                }
                if (!Rune.IsWhiteSpace(rune))
                {
                    yield return [rune];
                }
            }
            else
            {
                word.Add(rune);
            }
        }
        if (word.Count > 0)
        {
            yield return [.. word];
        }
    }

    private static bool Control(Rune rune) =>
        rune.Value is not ('\t' or '\n' or '\r') && Rune.GetUnicodeCategory(rune) is UnicodeCategory.Control or UnicodeCategory.Format
            or UnicodeCategory.Surrogate or UnicodeCategory.PrivateUse or UnicodeCategory.OtherNotAssigned;

    private static bool Space(Rune rune) => rune.Value is '\t' or '\n' or '\r' or ' ' || Rune.GetUnicodeCategory(rune) == UnicodeCategory.SpaceSeparator;

    private static bool Punctuation(Rune rune) =>
        rune.Value is (>= 33 and <= 47) or (>= 58 and <= 64) or (>= 91 and <= 96) or (>= 123 and <= 126) || Rune.GetUnicodeCategory(rune) is UnicodeCategory.ConnectorPunctuation
            or UnicodeCategory.DashPunctuation or UnicodeCategory.OpenPunctuation or UnicodeCategory.ClosePunctuation or UnicodeCategory.InitialQuotePunctuation
            or UnicodeCategory.FinalQuotePunctuation or UnicodeCategory.OtherPunctuation;

    private static bool Ideograph(int c) =>
        c is (>= 0x4E00 and <= 0x9FFF) or (>= 0x3400 and <= 0x4DBF) or (>= 0x20000 and <= 0x2A6DF) or (>= 0x2A700 and <= 0x2B73F) or (>= 0x2B740 and <= 0x2B81F)
            or (>= 0x2B820 and <= 0x2CEAF) or (>= 0xF900 and <= 0xFAFF) or (>= 0x2F800 and <= 0x2FA1F);
}
