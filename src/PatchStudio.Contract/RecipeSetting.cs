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
