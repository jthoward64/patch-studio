// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Patching;

public sealed record HistoryMark(IReadOnlyList<LayerStep> Done, IReadOnlyList<LayerStep> Undone);
