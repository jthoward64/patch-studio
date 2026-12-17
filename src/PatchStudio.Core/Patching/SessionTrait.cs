// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Core.Patching;

/// <param name="QualifiedName">The Trait's name, qualified by its patcher.</param>
/// <param name="Patcher">The patcher offering it.</param>
/// <param name="Trait">The Trait.</param>
public sealed record SessionTrait(string QualifiedName, PatcherManifest Patcher, ITrait Trait)
{
    /// <summary>The Trait's group, or its patcher's name when it names none.</summary>
    public string Group => Trait.Info.Group ?? Patcher.Name;

    /// <summary>The full name of <see cref="Group"/>.</summary>
    public string GroupName => Trait.Info.GroupName ?? Group;

    /// <summary>This Trait set to a value; itself where it takes none, or not that one.</summary>
    /// <param name="value">The value; null for none.</param>
    public SessionTrait With(TraitValue? value) => value is not null && SetTo(value) is { } set ? this with { Trait = set } : this;

    /// <summary>Whether this Trait can be set to a value.</summary>
    /// <param name="value">The value.</param>
    public bool Takes(TraitValue value) => SetTo(value) is not null;

    private ITrait? SetTo(TraitValue value) => Trait is IValueTrait valued ? Untrusted.Try(() => valued.SetTo(value)) : null;
}

/// <param name="QualifiedName">The Recipe's name, qualified by its patcher.</param>
/// <param name="Patcher">The patcher offering it.</param>
/// <param name="Recipe">The Recipe.</param>
public sealed record SessionRecipe(string QualifiedName, PatcherManifest Patcher, IRecipe Recipe);

/// <param name="Patcher">The patcher whose session failed to open.</param>
/// <param name="Error">Why.</param>
public sealed record SessionFailure(PatcherManifest Patcher, Problem Error);
