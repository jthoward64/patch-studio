// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.ViewModels.Traits;

internal sealed record ObjectModFunctionChoice(ObjectModFunction Function, string Label);
