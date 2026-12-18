// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace PatchStudio.Patchers.Kit;

/// <summary>
/// One field's terms weighted as scikit-learn's TfidfVectorizer weighs them: lowercased, counted, the count dampened to
/// one plus its log where asked, times the term's inverse document frequency, the whole scaled to length one.
/// </summary>
/// <param name="Terms">The terms, each at its column.</param>
/// <param name="Idf">Each term's inverse document frequency.</param>
/// <param name="Split">How a text is cut into terms.</param>
/// <param name="Sublinear">Whether a count is dampened.</param>
public sealed record TermWeights(IReadOnlyList<string> Terms, IReadOnlyList<float> Idf, TermSplit Split, bool Sublinear)
{
    private readonly Dictionary<string, int> _columns = Terms.Index().ToDictionary(t => t.Item, t => t.Index, StringComparer.Ordinal);

    /// <summary>A text's weights by column; columns it lacks are nothing.</summary>
    /// <param name="text">The text.</param>
    [SuppressMessage("Globalization", "CA1308", Justification = "the terms were learned lower case")]
    public IReadOnlyDictionary<int, double> Weights(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        Dictionary<int, double> counts = [];
        foreach (var term in Split.Terms(text.ToLowerInvariant()))
        {
            if (_columns.TryGetValue(term, out var column))
            {
                counts[column] = counts.GetValueOrDefault(column) + 1;
            }
        }
        foreach (var column in counts.Keys)
        {
            counts[column] = (Sublinear ? 1 + Math.Log(counts[column]) : counts[column]) * Idf[column];
        }
        var length = Math.Sqrt(counts.Values.Sum(v => v * v));
        return length == 0 ? counts : counts.ToDictionary(c => c.Key, c => c.Value / length);
    }
}

/// <summary>How scikit-learn cuts a text into terms.</summary>
/// <param name="Characters">Whether terms are runs of characters within a word, padded with a space each side, rather
/// than words.</param>
/// <param name="Shortest">The fewest characters a run has.</param>
/// <param name="Longest">The most characters a run has.</param>
/// <param name="AnyNonSpace">For words, whether any run without whitespace is one rather than two or more word
/// characters.</param>
public sealed record TermSplit(bool Characters, int Shortest, int Longest, bool AnyNonSpace)
{
    /// <summary>A lowercased text's terms in order, repeats kept.</summary>
    /// <param name="text">The text.</param>
    public IEnumerable<string> Terms(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (!Characters)
        {
            return Runs(text, AnyNonSpace ? r => !Rune.IsWhiteSpace(r) : WordCharacter).Where(r => AnyNonSpace || r.Length >= 2).Select(Join);
        }
        return Runs(text, r => !Rune.IsWhiteSpace(r)).SelectMany(CharacterRuns);
    }

    private IEnumerable<string> CharacterRuns(Rune[] word)
    {
        Rune[] padded = [new(' '), .. word, new(' ')];
        for (var n = Shortest; n <= Longest; n++)
        {
            if (padded.Length <= n)
            {
                yield return Join(padded);
                yield break;
            }
            for (var at = 0; at + n <= padded.Length; at++)
            {
                yield return Join(padded[at..(at + n)]);
            }
        }
    }

    private static bool WordCharacter(Rune rune) => Rune.IsLetterOrDigit(rune) || Rune.IsNumber(rune) || rune.Value == '_';

    private static string Join(Rune[] runes) => string.Concat(runes.Select(r => r.ToString()));

    private static IEnumerable<Rune[]> Runs(string text, Func<Rune, bool> inside)
    {
        List<Rune> run = [];
        foreach (var rune in text.EnumerateRunes())
        {
            if (inside(rune))
            {
                run.Add(rune);
            }
            else if (run.Count > 0)
            {
                yield return [.. run];
                run.Clear();
            }
        }
        if (run.Count > 0)
        {
            yield return [.. run];
        }
    }
}
