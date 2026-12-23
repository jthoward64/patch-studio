// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Projects;

/// <summary>What an xVASynth layer makes of lines that many voice types can say.</summary>
public enum SharedLines
{
    /// <summary>Nothing; they stay silent.</summary>
    None,

    /// <summary>One woman's voice and one man's, each copied to every voice type of that sex.</summary>
    TwoVoices,

    /// <summary>Each voice type's own voice.</summary>
    EachVoice,
}
