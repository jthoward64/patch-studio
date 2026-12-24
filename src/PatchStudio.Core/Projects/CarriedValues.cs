// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Noggog.StructuredStrings;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Patching;

namespace PatchStudio.Core.Projects;

/// <summary>Names the values of the fields a layer carries by a hash of the records it stores them in.</summary>
internal static class CarriedValues
{
    /// <summary>The layer, each field its rules carry naming its value as <see cref="RulesLayer.Carried"/> now stores it.</summary>
    public static RulesLayer Named(RulesLayer layer)
    {
        if (layer.Carried.Count == 0)
        {
            return layer;
        }
        var stored = layer.Carried.DistinctBy(r => r.FormKey).ToDictionary(r => r.FormKey);
        return layer with { Rules = [.. layer.Rules.Select(r => Named(r, stored))] };
    }

    private static Rule Named(Rule rule, Dictionary<FormKey, IMajorRecordGetter> stored)
    {
        if (!rule.Changes.Any(c => c is CarryField) || FormSets.Named(rule.Filter)?.Forms is not { } forms)
        {
            return rule;
        }
        var value = InputFingerprints.Hash(string.Join('\n', forms.Select(f => stored.GetValueOrDefault(f)).OfType<IMajorRecordGetter>().Select(Print)));
        return rule with { Changes = [.. rule.Changes.Select(c => c is CarryField carry ? carry with { Value = value } : c)] };
    }

    // every field of the record as text, its numbers printed the same in every culture
    private static string Print(IMajorRecordGetter record)
    {
        IPrintable printed = record;
        var text = new StructuredStringBuilder();
        var culture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            printed.Print(text);
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
        return text.ToString();
    }
}
