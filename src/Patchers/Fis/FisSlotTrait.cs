// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Fis;

/// <summary>Puts a FIS tag in the first or second of the two tag slots FallUI reads at the start of an item's name.</summary>
internal sealed class FisSlotTrait : ITrait
{
    private readonly FisConfig _config;

    /// <param name="keyword">The tag.</param>
    /// <param name="second">Whether it fills the second slot, drawn as a small icon over the first's.</param>
    /// <param name="category">The taggroup it is listed under first, translated.</param>
    /// <param name="config">FIS as installed.</param>
    public FisSlotTrait(string keyword, bool second, string? category, FisConfig config)
    {
        (Keyword, Second, _config) = (keyword, second, config);
        var text = $"[{keyword}]";
        Info = second
            ? new(NameOf(keyword, true), $"{text} second", $"Names the item \"[...] {text} ...\" so FallUI draws {keyword} small over its first tag's icon.", category ?? "FIS",
                "second", FisIcons.For(keyword, config), "FIS")
            : new(keyword, text, $"Names the item \"{text} ...\" so FallUI files and draws it as {keyword}.", category ?? "FIS", "first", FisIcons.For(keyword, config), "FIS");
    }

    public string Keyword { get; }

    public bool Second { get; }

    public TraitInfo Info { get; }

    /// <summary>The Trait name for a tag in a slot.</summary>
    public static string NameOf(string keyword, bool second) => second ? keyword + "#2" : keyword;

    public bool AppliesTo(IRecordContext record) => ItemTypes.Inventory.Contains(record.RecordType) && record.Name is not null;

    public bool IsPresent(IRecordContext record) =>
        record.Name is { } name && _config.Parse(name) is var parsed && (Second ? parsed.Second : parsed.First) == Keyword;

    public IEnumerable<Edit> Expand(IRecordContext record) =>
        FisNaming.Write(record, _config, Second ? null : this, Second ? this : null).Select(e => e.Edit);
}
