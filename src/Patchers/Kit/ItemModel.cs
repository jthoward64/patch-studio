// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Kit;

/// <summary>
/// What was learned from labelled food, misc items and reading matter: the kind of food, the kind of misc item, and
/// Skyrim's vendor keyword of a misc item. Names are read through a static table distilled from all-MiniLM-L6-v2.
/// </summary>
public sealed class ItemModel
{
    private const string Magic = "PSIM";

    private static readonly Lazy<ItemModel> Own = new(() => new ItemModel(ModelFile.Embedded(typeof(ItemModel).Assembly, "ItemModel.bin.gz", Magic)!));

    private ItemModel(ModelFile file)
    {
        Id = file.Id;
        var vocabulary = file.Header.GetProperty("vocab").EnumerateArray().Select(v => v.GetString()!).ToList();
        Pieces = new WordPieces(vocabulary, file.Header.GetProperty("unk").GetInt32());
        Names = new NameVectors(Pieces, (sbyte[])file.Arrays["table.q"], file.Floats("table.scale"));
        Food = new ItemClassifier(file, "food", Names);
        Misc = new ItemClassifier(file, "misc", Names);
        Vendor = new ItemClassifier(file, "vendor", Names);
    }

    /// <summary>The model the Kit ships, read once.</summary>
    public static ItemModel Shipped => Own.Value;

    /// <summary>Which model this is: a fingerprint of the file it was read from.</summary>
    public string Id { get; }

    /// <summary>The tokenizer the name table is indexed by.</summary>
    public WordPieces Pieces { get; }

    /// <summary>The name table.</summary>
    public NameVectors Names { get; }

    /// <summary>The kind of food: FIS's kinds, or NotFood.</summary>
    public ItemClassifier Food { get; }

    /// <summary>The kind of misc item.</summary>
    public ItemClassifier Misc { get; }

    /// <summary>Skyrim's vendor keyword of a misc item.</summary>
    public ItemClassifier Vendor { get; }

    /// <summary>Reads a model as <c>util/item-model/export.py</c> writes it, a <see cref="ModelFile"/> starting <c>PSIM</c>.</summary>
    /// <param name="model">The model, not compressed.</param>
    public static ItemModel Read(Stream model) => new(ModelFile.Read(model, Magic));
}
