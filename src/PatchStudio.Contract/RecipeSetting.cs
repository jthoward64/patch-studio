// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract;

/// <summary>A setting the user picks for a run of a Recipe type, read back through <see cref="RecipeAsk.Value{T}(RecipeSetting{T})"/>.</summary>
/// <remarks>Settings of one type sharing an <paramref name="Id"/> are shown once, as the first declares it, and every Recipe reads the one value.</remarks>
/// <param name="Id">Unique within the type.</param>
/// <param name="Label">What the user sees.</param>
/// <param name="Description">What it changes; null for none.</param>
public abstract record RecipeSetting(string Id, string Label, string? Description);

/// <summary>A setting with a value of <typeparamref name="T"/>.</summary>
/// <param name="Id">Unique within the type.</param>
/// <param name="Label">What the user sees.</param>
/// <param name="Default">Its value until the user changes it, and whenever a Recipe is asked outside a run.</param>
/// <param name="Description">What it changes; null for none.</param>
public abstract record RecipeSetting<T>(string Id, string Label, T Default, string? Description) : RecipeSetting(Id, Label, Description)
    where T : notnull;

/// <summary>On or off.</summary>
/// <param name="Id">Unique within the type.</param>
/// <param name="Label">What the user sees.</param>
/// <param name="Default">Its value until the user changes it.</param>
/// <param name="Description">What it changes; null for none.</param>
public sealed record ToggleSetting(string Id, string Label, bool Default, string? Description = null) : RecipeSetting<bool>(Id, Label, Default, Description);

/// <summary>One of several choices, by <see cref="SettingChoice.Id"/>.</summary>
/// <param name="Id">Unique within the type.</param>
/// <param name="Label">What the user sees.</param>
/// <param name="Choices">The choices, in the order shown.</param>
/// <param name="Default">The id of the choice taken until the user changes it.</param>
/// <param name="Description">What it changes; null for none.</param>
public sealed record ChoiceSetting(string Id, string Label, IReadOnlyList<SettingChoice> Choices, string Default, string? Description = null)
    : RecipeSetting<string>(Id, Label, Default, Description);

/// <param name="Id">What <see cref="RecipeAsk.Value{T}(RecipeSetting{T})"/> gives when it is chosen.</param>
/// <param name="Label">What the user sees.</param>
public sealed record SettingChoice(string Id, string Label);

/// <summary>A number within bounds.</summary>
/// <param name="Id">Unique within the type.</param>
/// <param name="Label">What the user sees.</param>
/// <param name="Default">Its value until the user changes it.</param>
/// <param name="Minimum">The least it may be.</param>
/// <param name="Maximum">The most it may be.</param>
/// <param name="Description">What it changes; null for none.</param>
public sealed record NumberSetting(string Id, string Label, double Default, double Minimum, double Maximum, string? Description = null)
    : RecipeSetting<double>(Id, Label, Default, Description);

/// <summary>A line of text, such as a prefix for the editor IDs of records a run makes.</summary>
/// <param name="Id">Unique within the type.</param>
/// <param name="Label">What the user sees.</param>
/// <param name="Default">Its value until the user changes it.</param>
/// <param name="Description">What it changes; null for none.</param>
public sealed record TextSetting(string Id, string Label, string Default, string? Description = null) : RecipeSetting<string>(Id, Label, Default, Description);

/// <summary>An ordered table of rows the user edits, adds to and removes from, such as rules applied in order.</summary>
/// <param name="Id">Unique within the type.</param>
/// <param name="Label">What the user sees.</param>
/// <param name="Columns">What each row's cells take, in the order shown.</param>
/// <param name="Default">The rows until the user changes them.</param>
/// <param name="Description">What it changes; null for none.</param>
public sealed record TableSetting(string Id, string Label, IReadOnlyList<TableColumn> Columns, IReadOnlyList<TableRow> Default, string? Description = null)
    : RecipeSetting<IReadOnlyList<TableRow>>(Id, Label, Default, Description);

/// <summary>A row of a <see cref="TableSetting"/>: a cell per column, as text.</summary>
/// <param name="Cells">A <see cref="TextColumn"/>'s text, a <see cref="ChoiceColumn"/>'s choice id, a <see cref="ToggleColumn"/>'s <c>true</c> or <c>false</c>.</param>
public sealed record TableRow(IReadOnlyList<string> Cells)
{
    /// <inheritdoc/>
    public bool Equals(TableRow? other) => other is not null && Cells.SequenceEqual(other.Cells, StringComparer.Ordinal);

    /// <inheritdoc/>
    public override int GetHashCode() => Cells.Aggregate(0, (hash, cell) => HashCode.Combine(hash, StringComparer.Ordinal.GetHashCode(cell)));
}

/// <summary>What a <see cref="TableSetting"/>'s column takes.</summary>
/// <param name="Label">The column's header.</param>
/// <param name="Description">What it means; null for none.</param>
public abstract record TableColumn(string Label, string? Description);

/// <summary>Any text, such as a name or a number the Recipe reads.</summary>
/// <param name="Label">The column's header.</param>
/// <param name="Description">What it means; null for none.</param>
public sealed record TextColumn(string Label, string? Description = null) : TableColumn(Label, Description);

/// <summary>One of several choices, by <see cref="SettingChoice.Id"/>.</summary>
/// <param name="Label">The column's header.</param>
/// <param name="Choices">The choices, in the order shown.</param>
/// <param name="Description">What it means; null for none.</param>
public sealed record ChoiceColumn(string Label, IReadOnlyList<SettingChoice> Choices, string? Description = null) : TableColumn(Label, Description);

/// <summary>On or off.</summary>
/// <param name="Label">The column's header.</param>
/// <param name="Description">What it means; null for none.</param>
public sealed record ToggleColumn(string Label, string? Description = null) : TableColumn(Label, Description);
