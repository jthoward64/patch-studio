// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;

namespace PatchStudio.ViewModels.Settings;

/// <summary>A sex to pick from a list, by the name it is shown with.</summary>
internal sealed record SexChoice(MaleFemaleGender Sex, string Name);
