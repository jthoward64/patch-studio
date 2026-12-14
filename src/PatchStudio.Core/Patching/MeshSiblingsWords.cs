// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Core.Patching;

/// <summary>What the app calls the host's Copy From Mesh Siblings Recipe and what it says.</summary>
/// <param name="Patcher">The host patcher's name.</param>
/// <param name="Type">The run type.</param>
/// <param name="Recipe">The Recipe's name.</param>
/// <param name="Fact">A fact's name, by its ID.</param>
/// <param name="Shared">Why a Trait is suggested, given how many records with the same meshes have it.</param>
/// <param name="Disagree">A reason, given the facts the records with the same meshes say differently.</param>
public sealed record MeshSiblingsWords(
    string Patcher, RecipeType Type, string Recipe, Func<string, string> Fact, Func<int, string> Shared, Func<string, IReadOnlyList<string>, string> Disagree);
