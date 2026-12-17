// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.BodySlide;

/// <summary>A part of an outfit that can be taken away.</summary>
/// <param name="Name">Its name.</param>
/// <param name="On">Whether it is taken away unless a preset or the user says otherwise.</param>
public sealed record Zap(string Name, bool On);
