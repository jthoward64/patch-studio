// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.DynDolod;

/// <summary>A message of TexGen or DynDOLOD that waits for an answer only the user can give.</summary>
/// <param name="Program">The program that asks.</param>
/// <param name="Text">What it says.</param>
/// <param name="Buttons">The answers it offers.</param>
public sealed record LodQuestion(string Program, string Text, IReadOnlyList<string> Buttons);
