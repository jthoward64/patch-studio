// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists;
using PatchStudio.Core.Voice;

namespace PatchStudio.LipSync;

/// <summary>A voice file lip data can be made for.</summary>
/// <param name="Gap">The file.</param>
/// <param name="Layout">What its lip data is to hold.</param>
/// <param name="IsOwn">Whether a layer of the project makes it.</param>
internal sealed record LipLine(LipGap Gap, LipLayout Layout, bool IsOwn = false)
{
    /// <summary>What the keys of the parts built for them start with.</summary>
    public const string Prefix = "lip:";

    /// <summary>The key of the part built for it.</summary>
    public string Key => Prefix + Gap.File.Path;

    /// <summary>The name of the mod the file is in; <c>Data</c> for the game's own, wherever a mod manager keeps them.</summary>
    public string Mod => IsGame ? "Data" : Gap.File.Installed.Layer.Name;

    /// <summary>Whether it is the game's own.</summary>
    public bool IsGame => Gap.File.Installed.Layer.Kind == DataLayerKind.Game;
}
