// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Buffers;
using System.Globalization;

namespace PatchStudio.Core.Modlists.Bash;

/// <summary>A LOOT condition on a masterlist tag: <c>file</c>, <c>active</c> and <c>checksum</c> calls joined by <c>not</c>, <c>and</c>, <c>or</c> and brackets.</summary>
internal abstract record TagCondition
{
    // LOOT reads a file name holding any of these as a regex
    private static readonly SearchValues<char> RegexCharacters = SearchValues.Create(":\\*?|()[]{}+^$");

    /// <summary>Whether it holds for the modlist.</summary>
    public abstract bool Holds(ITagFacts facts);

    /// <exception cref="FormatException">Not of the grammar above, or a path written as a regex.</exception>
    public static TagCondition Parse(string text)
    {
        var parser = new Parser(text);
        var condition = parser.Or();
        parser.End();
        return condition;
    }

    private sealed record Not(TagCondition Inner) : TagCondition
    {
        public override bool Holds(ITagFacts facts) => !Inner.Holds(facts);
    }

    private sealed record All(IReadOnlyList<TagCondition> Parts) : TagCondition
    {
        public override bool Holds(ITagFacts facts) => Parts.All(p => p.Holds(facts));
    }

    private sealed record Any(IReadOnlyList<TagCondition> Parts) : TagCondition
    {
        public override bool Holds(ITagFacts facts) => Parts.Any(p => p.Holds(facts));
    }

    private sealed record FileThere(string Path) : TagCondition
    {
        public override bool Holds(ITagFacts facts) => facts.Exists(Path);
    }

    private sealed record PluginActive(string Plugin) : TagCondition
    {
        public override bool Holds(ITagFacts facts) => facts.Active(Plugin);
    }

    private sealed record ChecksumIs(string Path, uint Crc) : TagCondition
    {
        public override bool Holds(ITagFacts facts) => facts.Checksum(Path) == Crc;
    }

    private sealed class Parser(string text)
    {
        private int _at;

        public TagCondition Or()
        {
            List<TagCondition> parts = [And()];
            while (Word("or"))
            {
                parts.Add(And());
            }
            return parts.Count == 1 ? parts[0] : new Any(parts);
        }

        public void End()
        {
            Skip();
            if (_at < text.Length)
            {
                throw Error("more after the condition");
            }
        }

        private TagCondition And()
        {
            List<TagCondition> parts = [Unary()];
            while (Word("and"))
            {
                parts.Add(Unary());
            }
            return parts.Count == 1 ? parts[0] : new All(parts);
        }

        private TagCondition Unary()
        {
            if (Word("not"))
            {
                return new Not(Unary());
            }
            if (Symbol('('))
            {
                var inner = Or();
                Expect(')');
                return inner;
            }
            var name = Name();
            Expect('(');
            TagCondition call = name switch
            {
                "file" => new FileThere(Path()),
                "active" => new PluginActive(Path()),
                "checksum" => new ChecksumIs(Path(), Comma(Hex)),
                _ => throw Error($"a call of {name}, which is not read"),
            };
            Expect(')');
            return call;
        }

        private T Comma<T>(Func<T> next)
        {
            Expect(',');
            return next();
        }

        private string Path()
        {
            var path = Quoted();
            return path.AsSpan(path.LastIndexOf('/', StringComparison.Ordinal) + 1).IndexOfAny(RegexCharacters) >= 0 ? throw Error($"a path written as a regex: {path}") : path;
        }

        private string Quoted()
        {
            Expect('"');
            var end = text.IndexOf('"', _at, StringComparison.Ordinal);
            if (end < 0)
            {
                throw Error("an unclosed string");
            }
            var value = text[_at..end];
            _at = end + 1;
            return value;
        }

        private uint Hex()
        {
            Skip();
            var start = _at;
            while (_at < text.Length && char.IsAsciiHexDigit(text[_at]))
            {
                _at++;
            }
            return uint.TryParse(text.AsSpan(start, _at - start), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var value) ? value : throw Error("a checksum that is not hexadecimal");
        }

        private string Name()
        {
            Skip();
            var start = _at;
            while (_at < text.Length && (char.IsAsciiLetter(text[_at]) || text[_at] == '_'))
            {
                _at++;
            }
            return _at > start ? text[start.._at] : throw Error("a function name");
        }

        private bool Word(string word)
        {
            Skip();
            if (string.CompareOrdinal(text, _at, word, 0, word.Length) == 0 && (_at + word.Length == text.Length || !char.IsAsciiLetter(text[_at + word.Length])))
            {
                _at += word.Length;
                return true;
            }
            return false;
        }

        private bool Symbol(char symbol)
        {
            Skip();
            if (_at < text.Length && text[_at] == symbol)
            {
                _at++;
                return true;
            }
            return false;
        }

        private void Expect(char symbol)
        {
            if (!Symbol(symbol))
            {
                throw Error($"'{symbol}'");
            }
        }

        private void Skip()
        {
            while (_at < text.Length && char.IsWhiteSpace(text[_at]))
            {
                _at++;
            }
        }

        private FormatException Error(string what) => new($"{text}: at {_at}, {what}");
    }
}
