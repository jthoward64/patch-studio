// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Df;

/// <summary>A description a line gives a form.</summary>
/// <param name="Form">The form.</param>
/// <param name="Text">The description, as written to the line's end or next bar.</param>
/// <param name="Priority">Its priority; the highest stands, the first read of equals.</param>
/// <param name="Source">The line.</param>
internal sealed record DfEntry(FormKey Form, string Text, int Priority, RuleSource Source);

/// <summary>The installed <c>_DESC.ini</c> files as Description Framework reads them (Configuration.cpp:1-150).</summary>
internal sealed class DfRules
{
    public const string Tag = "_DESC";

    private readonly Dictionary<FormKey, DfEntry> _standing = [];
    private readonly List<DfEntry> _lines = [];

    /// <summary>Every line read, in order.</summary>
    public IReadOnlyList<DfEntry> Lines => _lines;

    /// <summary>The description that stands for each form.</summary>
    public IReadOnlyDictionary<FormKey, DfEntry> Standing => _standing;

    /// <summary>Files go directly in the data folder, placed by name.</summary>
    public static RuleFilePlaces Places { get; } = new([], [], name => Named(name) ? name : null);

    /// <summary>Loose files directly in the data folder whose name ends <c>_DESC.ini</c>, by path lower-cased.</summary>
    public static DfRules Read(IModlistContext modlist)
    {
        var rules = new DfRules();
        var editorIds = GameEditorIds.For(modlist);
        var files = modlist.FilesUnder("")
            .Where(p => !p.Contains('/', StringComparison.Ordinal) && Named(p) && modlist.IsLoose(p))
            .Order(Comparer<string>.Create((a, b) => string.CompareOrdinal(AsciiText.Lower(a), AsciiText.Lower(b))));
        foreach (var file in files)
        {
            using var reader = new StreamReader(modlist.OpenFile(file)!, new UTF8Encoding(false), detectEncodingFromByteOrderMarks: false);
            var lines = reader.ReadToEnd().Split('\n');
            for (var i = 0; i < lines.Length; i++)
            {
                // without the CR of a CRLF line, as DF's getline in text mode (Configuration.cpp:89-104)
                var line = lines[i] is [.., '\r'] ? lines[i][..^1] : lines[i];
                if (Parse(line, new RuleSource(file, i + 1), modlist, editorIds) is { } entry)
                {
                    rules._lines.Add(entry);
                    if (!rules._standing.TryGetValue(entry.Form, out var standing) || standing.Priority < entry.Priority)
                    {
                        rules._standing[entry.Form] = entry;
                    }
                }
            }
        }
        return rules;
    }

    // a line throwing is skipped whole, as a priority that does not read
    private static DfEntry? Parse(string line, RuleSource source, IModlistContext modlist, GameEditorIds editorIds)
    {
        if (line.Replace(" ", "", StringComparison.Ordinal) is ['#' or ';', ..])
        {
            return null;
        }
        var tokens = line.Split('|');
        if (tokens.Length < 2 || tokens[1].Length == 0 || Form(tokens[0], modlist, editorIds) is not { } form)
        {
            return null;
        }
        var priority = tokens.Length >= 3 ? CNumbers.Stoi(tokens[2]) : new CNumber(0, CNumberError.None, true);
        return priority.Value is { } value ? new DfEntry(form, tokens[1], (int)value, source) : null;
    }

    // an editor ID the game's map holds, else hex~Plugin
    private static FormKey? Form(string text, IModlistContext modlist, GameEditorIds editorIds)
    {
        if ((editorIds.Find(text) ?? modlist.FindKeyword(text)) is { } named)
        {
            return named;
        }
        var tilde = text.IndexOf('~', StringComparison.Ordinal);
        return tilde >= 0 && CNumbers.Stoul(text[..tilde], 16) is { Value: { } id } ? FormRefs.Local(text[(tilde + 1)..], (uint)id, modlist) : null;
    }

    /// <summary>The line's rule: its form gets the description.</summary>
    public static Rule AsRule(DfEntry entry) => new(new FormIs(entry.Form), [new Contract.Edits.SetDescription(entry.Text)], entry.Source);

    private static bool Named(string name) => name.EndsWith(Tag + ".ini", StringComparison.Ordinal);
}
