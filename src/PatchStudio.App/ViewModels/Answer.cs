// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.ViewModels;

/// <summary>How one request ended: with its result, or with the problem it failed with.</summary>
internal readonly record struct Answer<TRequest, TResult>(TRequest Request, TResult? Result, Problem? Error);
