// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Import;

/// <summary>An entry of File > Import: something the project can take Edits or rules in from.</summary>
/// <param name="Label">The menu entry.</param>
/// <param name="Open">Opens its import dialog.</param>
internal sealed record ImportSource(string Label, ReactiveCommand<Unit, Unit> Open);
