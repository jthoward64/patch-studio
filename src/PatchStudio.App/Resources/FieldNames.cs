// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Resources;

/// <summary>A record field's name as the inspector shows it.</summary>
internal static class FieldNames
{
    /// <param name="name">The field's name as the record's reader gives it.</param>
    /// <returns>The label of a field the editor knows, or else of one the regression checks report (its <c>FieldName</c> string); a list entry's position
    /// from 1, nothing for one named by its value; else the name in words.</returns>
    public static string Of(string name) => name switch
    {
        ['[', .. var inner, ']'] when int.TryParse(inner, NumberStyles.None, CultureInfo.InvariantCulture, out var index) => $"#{index + 1}",
        ['[', ..] => "",
        _ when Enum.IsDefined(typeof(RecordField), name) => RecordLabels.Field(Enum.Parse<RecordField>(name)),
        _ when Enum.IsDefined(typeof(RecordLink), name) => RecordLabels.Link(Enum.Parse<RecordLink>(name)),
        _ => Strings.ResourceManager.GetString("FieldName" + name, CultureInfo.CurrentUICulture) ?? Words(name),
    };

    /// <returns>A name from code as words: <c>ArmorRating</c> as "Armor rating", <c>EditorID</c> as "Editor ID", <c>ActsLike44</c> as "Acts like 44".</returns>
    public static string Words(string name)
    {
        name = name.Replace('_', ' ').Trim();
        var words = new List<string>();
        var start = 0;
        for (var i = 1; i <= name.Length; i++)
        {
            if (i == name.Length || Boundary(name, i))
            {
                words.Add(name[start..i].Trim());
                start = i;
            }
        }
        var text = new StringBuilder();
        for (var i = 0; i < words.Count; i++)
        {
            var word = words[i];
            var acronym = word.Length > 1 && word.All(c => char.IsUpper(c) || char.IsDigit(c));
            text.Append(i == 0 ? "" : " ").Append(acronym ? word : i == 0 ? char.ToUpperInvariant(word[0]) + word[1..] : char.ToLowerInvariant(word[0]) + word[1..]);
        }
        return text.ToString();
    }

    private static bool Boundary(string name, int i)
    {
        char before = name[i - 1], at = name[i];
        return (char.IsUpper(at) && (char.IsLower(before) || char.IsDigit(before)))
            || (char.IsUpper(at) && char.IsUpper(before) && i + 1 < name.Length && char.IsLower(name[i + 1]))
            || (char.IsDigit(at) && char.IsLetter(before))
            || (at == ' ' && before != ' ');
    }
}
