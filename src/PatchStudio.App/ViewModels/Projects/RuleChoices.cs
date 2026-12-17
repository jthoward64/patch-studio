// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Mutagen.Bethesda;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Traits;

namespace PatchStudio.ViewModels.Projects;

/// <summary>What a rule over a record type can test and give, each item with what it is listed as.</summary>
/// <param name="Used">The keywords records of the type carry, by editor ID.</param>
/// <param name="Slots">The biped slots with their names; null for a type without slots.</param>
/// <param name="Plugins">The load order's plugins, by file name.</param>
/// <param name="Fields">The number fields records of the type carry.</param>
/// <param name="Keywords">Every keyword of the load order, by editor ID.</param>
/// <param name="Traits">Every Trait, by qualified name, ordered by label.</param>
/// <param name="TraitTips">Spells out the short group names in the Traits' labels.</param>
internal sealed record RuleChoices(
    IReadOnlyList<(string Item, string Label)> Used,
    IReadOnlyList<(int Item, string Label)>? Slots,
    IReadOnlyList<(string Item, string Label)> Plugins,
    IReadOnlyList<RecordField> Fields,
    IReadOnlyList<(string Item, string Label)> Keywords,
    IReadOnlyList<(string Item, string Label)> Traits,
    GroupTips TraitTips)
{
    /// <summary>Reads them from the session, which takes a while on a large load order.</summary>
    public static RuleChoices Of(ProjectSession session, string recordType)
    {
        var (fields, slots) = session.TestsOn(recordType);
        var game = session.Modlist.Release.ToCategory();
        return new RuleChoices(
            Labelled(session.KeywordsUsedOn(recordType)),
            slots ? [.. Core.Records.BipedSlots.All.Select(s => (s, $"{s.ToString(CultureInfo.CurrentCulture)} {SlotNames.Of(game, s)}"))] : null,
            Labelled(session.Modlist.LoadOrder.Select(p => p.FileName.String)),
            fields,
            Labelled(session.Modlist.Keywords.Select(session.Modlist.KeywordEditorId).OfType<string>().Order(StringComparer.OrdinalIgnoreCase)),
            [.. session.Patchers.Traits.Where(t => t.Trait is not Contract.IValueTrait).Select(t => (t.QualifiedName, Punctuation.Qualified(t.Trait.Info.DisplayName, t.Group)))
                .OrderBy(t => t.Item2, StringComparer.CurrentCultureIgnoreCase)],
            new GroupTips(session.Patchers.Traits));
    }

    private static List<(string, string)> Labelled(IEnumerable<string> items) => [.. items.Select(i => (i, i))];
}
