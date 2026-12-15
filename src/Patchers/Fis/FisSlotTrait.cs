// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Fis;

/// <summary>Puts a FIS tag in the first or second of the two tag slots FallUI reads at the start of an item's name.</summary>
internal sealed class FisSlotTrait : ITrait
{
    private readonly FisConfig _config;
    private readonly FisInstanceNames _names;
    private readonly string _slotKeyword;

    /// <param name="keyword">The tag.</param>
    /// <param name="second">Whether it fills the second slot, drawn as a small icon over the first's.</param>
    /// <param name="category">The taggroup it is listed under first, translated.</param>
    /// <param name="config">FIS as installed.</param>
    /// <param name="names">Reads the tags a naming rule gives.</param>
    public FisSlotTrait(string keyword, bool second, string? category, FisConfig config, FisInstanceNames names)
    {
        (Keyword, Second, _config, _names, _slotKeyword) = (keyword, second, config, names, FisKeywords.For(keyword, second));
        var text = $"[{keyword}]";
        Info = second
            ? new(NameOf(keyword, true), Strings.FormatSecondName(text), Strings.FormatSecondDescription(text, keyword), category ?? "FIS",
                "second", FisIcons.For(keyword, config), "FIS")
            : new(keyword, text, Strings.FormatFirstDescription(text, keyword), category ?? "FIS", "first", FisIcons.For(keyword, config), "FIS");
    }

    public string Keyword { get; }

    public bool Second { get; }

    public TraitInfo Info { get; }

    /// <summary>The Trait name for a tag in a slot.</summary>
    public static string NameOf(string keyword, bool second) => second ? keyword + "#2" : keyword;

    /// <summary>Items with a name, and leveled lists with a name of their own, which the items they hand out take.</summary>
    public bool AppliesTo(IRecordContext record) => FisRecordTypes.Tagged.Contains(record.RecordType) && record.Name is not null;

    public IReadOnlySet<string>? RecordTypes => FisRecordTypes.Tagged;

    /// <summary>Whether the item shows the tag in the slot: by its name, or for an item with a naming rule, by the slot's keyword or the rule's words.</summary>
    public bool IsPresent(IRecordContext record)
    {
        if (_names.Named(record))
        {
            return record.HasKeyword(_slotKeyword) || (!_names.HasSlotKeyword(record, Second) && _names.Visible(record) is { } visible && Shows(visible));
        }
        return record.Name is { } name && Shows(name);
    }

    public IEnumerable<Edit> Expand(IRecordContext record) =>
        FisNaming.Write(record, _config, _names, Second ? null : this, Second ? this : null).Select(e => e.Edit);

    private bool Shows(string name) => _config.Parse(name) is var parsed && (Second ? parsed.Second : parsed.First) == Keyword;
}
