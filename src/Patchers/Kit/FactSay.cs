// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Facts;

namespace PatchStudio.Patchers.Kit;

/// <summary>Shorthands for writing which keywords say which facts about outfits.</summary>
public static class FactSay
{
    /// <summary>Worn by women: a woman's outfit, or one for both.</summary>
    public static FactIs Women { get; } = new("sex", "female", "both");

    /// <summary>Worn by men: a man's outfit, or one for both.</summary>
    public static FactIs Men { get; } = new("sex", "male", "both");

    /// <summary>See-through grades by the suffix Advanced Nudity Detection gives them.</summary>
    public static IReadOnlyList<(string Grade, string Suffix)> AndGrades { get; } = [("opaque", ""), ("low", "T_Low"), ("medium", "T"), ("high", "T_High")];

    public static FactIs Is(string fact, params string[] states) => new(fact, states);

    /// <returns>The keywords saying every fact given.</returns>
    public static FactKeywords Says(IReadOnlyList<string> traits, params FactIs[] when) => new(when, traits);

    /// <returns>The keyword saying every fact given.</returns>
    public static FactKeywords Says(string trait, params FactIs[] when) => new(when, [trait]);

    /// <returns>The keyword written for every fact given, never read as saying them, as one several facts each put on.</returns>
    public static FactKeywords Writes(string trait, params FactIs[] when) => new(when, [trait], WriteOnly: true);
}
