// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.SkyPatcher.Folders;

/// <summary>One folder of SkyPatcher's: the records it patches and how a line of it reads.</summary>
internal abstract class SkyPatcherFolder : RuleFolder<SkyPatcherLineReader>;
