// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Edits;

/// <summary>An action of one framework that no other Change expresses yet: kept as written so its rule writes back, but not simulated.</summary>
/// <param name="Framework">The framework's writer ID, such as <c>robco</c>.</param>
/// <param name="Key">The action's key as the framework names it.</param>
/// <param name="Value">Its value as written.</param>
public sealed record FrameworkAction(string Framework, string Key, string Value) : Change;
