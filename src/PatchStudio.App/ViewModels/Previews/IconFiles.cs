// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Assets.Swf;
using PatchStudio.Svg;

namespace PatchStudio.ViewModels.Previews;

/// <summary>Reads icon files from the data folder; each gives null when it lacks the file.</summary>
/// <param name="Movie">A SWF.</param>
/// <param name="Svg">An SVG, drawn.</param>
internal sealed record IconFiles(Func<string, Task<SwfMovie?>> Movie, Func<string, Task<SvgPicture?>> Svg);
