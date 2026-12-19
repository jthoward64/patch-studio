// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Projects;

namespace PatchStudio.Contract;

/// <summary>What a program run outside PatchStudio last ran with, from the output it left in an enabled mod, beside what it would read now.</summary>
/// <param name="Tool">The program.</param>
/// <param name="Mod">The mod holding its output.</param>
/// <param name="RanWith">The codes of the inputs it ran with, on or off.</param>
/// <param name="Installed">The inputs installed now.</param>
public sealed record OutsideRun(ToolKind Tool, string Mod, IReadOnlyList<string> RanWith, IReadOnlyList<RunInput> Installed);

/// <summary>An input a program reads, such as one of Pandora's behavior patches.</summary>
/// <param name="Code">How the program knows it.</param>
/// <param name="Name">What it is called.</param>
/// <param name="Mod">The mod installing it; null when not known.</param>
public sealed record RunInput(string Code, string Name, string? Mod);
