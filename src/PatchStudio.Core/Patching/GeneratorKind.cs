// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Patching;

/// <summary>What made a generated layer.</summary>
public enum GeneratorKind
{
    Recipes,
    Synthesis,
    Tool,
    Import,
}
