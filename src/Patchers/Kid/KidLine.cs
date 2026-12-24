// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Patchers.Kid;

/// <summary>A distributed keyword: a loaded one, or one KID creates from an unknown editor ID.</summary>
internal sealed record KidKeyword(FormKey? Form, string? EditorId)
{
    public KeywordRef Ref => Form is { } form ? new KeywordForm(form) : new RuntimeKeyword(EditorId!);
}

/// <summary>A distribution line read into a rule, with what KID's ordering and the layer's index need from it.</summary>
/// <param name="Rule">The rule: the record type, chance, traits and filters, adding the keyword.</param>
/// <param name="Keyword">The keyword it adds.</param>
/// <param name="RecordType">The record type it distributes to.</param>
/// <param name="Required">Index keys one of which a record must have to match; null when the line must be tried on every record.</param>
/// <param name="References">The keywords its filters name, which KID distributes first.</param>
/// <param name="Partials">Its partial strings, lowercased, each of which KID also orders after one keyword whose editor ID holds it.</param>
/// <param name="Needles">When <paramref name="Required"/> is null, partial strings one of which a record's editor ID, name or keyword editor IDs must hold to match; null when the line must be tried on every record.</param>
/// <param name="SeesEffects">Whether its filters look through to the effect a record carries.</param>
internal sealed record KidLine(
    Rule Rule, KidKeyword Keyword, string RecordType, IReadOnlyList<KidKey>? Required, IReadOnlySet<KidKeyword> References, IReadOnlyList<string> Partials,
    IReadOnlyList<string>? Needles, bool SeesEffects);
