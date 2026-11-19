// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Kid;

/// <summary>What a KID reference names (FormData.cpp:6-17).</summary>
internal abstract record KidReference
{
    /// <summary><c>ID~Plugin</c>; null form when it names nothing loaded.</summary>
    public sealed record Form(FormKey? Key) : KidReference;

    /// <summary><c>0xID</c>, a runtime form ID, which depends on load order indexes.</summary>
    public sealed record RuntimeId(string Text) : KidReference
    {
        /// <summary>The form, when the ID's load order index is one of the game's own masters; null past them.</summary>
        public FormKey? Resolve(IModlistContext modlist) => Hex(Text) is { } id ? FormRefs.Runtime(id, modlist) : null;
    }

    /// <summary>An editor ID, or a plugin name when it ends in a lower-case plugin extension.</summary>
    public sealed record Name(string Text) : KidReference
    {
        public bool IsPlugin => Text.EndsWith(".esm", StringComparison.Ordinal) || Text.EndsWith(".esp", StringComparison.Ordinal) || Text.EndsWith(".esl", StringComparison.Ordinal);
    }

    /// <returns>The reference; null when its form ID has no hex digit, which throws in KID and skips the line.</returns>
    public static KidReference? Parse(string text, IModlistContext modlist)
    {
        if (text.Count(c => c == '~') == 1)
        {
            var tilde = text.IndexOf('~', StringComparison.Ordinal);
            return Hex(text[..tilde]) is { } id ? new Form(FormRefs.Local(text[(tilde + 1)..], id, modlist)) : null;
        }
        return FormRefs.IsRuntimeIdText(text) ? new RuntimeId(text) : new Name(text);
    }

    // CLibUtil string::to_num<RE::FormID>(text, true) is std::stoul(text, nullptr, 16); a throw skips the line
    private static uint? Hex(string text) => CNumbers.Stoul(text, 16) is { Value: { } value } ? (uint)value : null;
}
