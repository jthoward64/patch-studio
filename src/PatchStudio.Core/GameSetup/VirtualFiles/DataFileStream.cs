// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Abstractions;

namespace PatchStudio.Core.GameSetup.VirtualFiles;

/// <summary>A virtual data folder file, opened for reading.</summary>
/// <param name="stream">The file's contents; owned and disposed with this stream.</param>
/// <param name="path">The file's path in the virtual data folder.</param>
internal sealed class DataFileStream(Stream stream, string path) : FileSystemStream(stream, path, isAsync: false);
