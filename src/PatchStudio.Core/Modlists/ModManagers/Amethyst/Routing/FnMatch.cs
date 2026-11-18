// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Modlists.ModManagers.Amethyst.Routing;

/// <summary>A Python <c>fnmatch</c> pattern: <c>*</c>, <c>?</c>, <c>[seq]</c> and <c>[!seq]</c>, matching whole names in any case, as Amethyst matches lowercased names.</summary>
/// <remarks>Matches from several threads without allocating.</remarks>
internal sealed class FnMatch
{
    private readonly Token[] _tokens;

    private FnMatch(Token[] tokens) => _tokens = tokens;

    public static FnMatch Compile(string pattern)
    {
        List<Token> tokens = [];
        for (var i = 0; i < pattern.Length; i++)
        {
            var c = pattern[i];
            if (c == '*')
            {
                tokens.Add(new Token(TokenKind.Star));
            }
            else if (c == '?')
            {
                tokens.Add(new Token(TokenKind.Any));
            }
            // a ']' straight after the '[' is one of the set
            else if (c == '[' && pattern.IndexOf(']', i + 2, StringComparison.Ordinal) is var end and > 0)
            {
                var set = pattern[(i + 1)..end];
                tokens.Add(set.StartsWith('!', StringComparison.Ordinal) ? new Token(TokenKind.NotIn, set[1..]) : new Token(TokenKind.In, set));
                i = end;
            }
            else
            {
                tokens.Add(new Token(TokenKind.Char, c.ToString()));
            }
        }
        return new FnMatch([.. tokens]);
    }

    public bool IsMatch(ReadOnlySpan<char> name)
    {
        var (t, n) = (0, 0);
        // the last star and the name position it is retried from
        var (star, retry) = (-1, 0);
        while (n < name.Length)
        {
            if (t < _tokens.Length && _tokens[t].Kind == TokenKind.Star)
            {
                (star, retry) = (t++, n);
            }
            else if (t < _tokens.Length && _tokens[t].Matches(name[n]))
            {
                (t, n) = (t + 1, n + 1);
            }
            else if (star >= 0)
            {
                (t, n) = (star + 1, ++retry);
            }
            else
            {
                return false;
            }
        }
        while (t < _tokens.Length && _tokens[t].Kind == TokenKind.Star)
        {
            t++;
        }
        return t == _tokens.Length;
    }

    private enum TokenKind
    {
        Char,
        Any,
        Star,
        In,
        NotIn,
    }

    // Text is the character for Char, and the set with its ranges for In and NotIn
    private readonly record struct Token(TokenKind Kind, string Text = "")
    {
        public bool Matches(char c) => Kind switch
        {
            TokenKind.Char => Same(Text[0], c),
            TokenKind.Any => true,
            TokenKind.In => InSet(c),
            TokenKind.NotIn => !InSet(c),
            _ => false,
        };

        private bool InSet(char c)
        {
            for (var i = 0; i < Text.Length; i++)
            {
                if (i + 2 < Text.Length && Text[i + 1] == '-')
                {
                    if (InRange(c, Text[i], Text[i + 2]))
                    {
                        return true;
                    }
                    i += 2;
                }
                else if (Same(Text[i], c))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool InRange(char c, char low, char high) =>
            (c >= low && c <= high)
            || (char.ToLowerInvariant(c) is var lower && lower >= low && lower <= high)
            || (char.ToUpperInvariant(c) is var upper && upper >= low && upper <= high);

        private static bool Same(char a, char b) => a == b || char.ToLowerInvariant(a) == char.ToLowerInvariant(b);
    }
}
