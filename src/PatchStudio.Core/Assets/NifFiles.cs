// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using NiflySharp;

namespace PatchStudio.Core.Assets;

/// <summary>Reads meshes, a malformed one failing the same way however the library fails on it.</summary>
public static class NifFiles
{
    /// <param name="nif">The mesh.</param>
    /// <exception cref="InvalidDataException">The mesh does not parse.</exception>
    public static NifFile Load(Stream nif)
    {
        var file = new NifFile();
        int result;
        try
        {
            result = file.Load(nif, new NifFileLoadOptions());
        }
        // what the library throws reading a file whose blocks do not hold together
        catch (Exception e) when (e is NullReferenceException or IndexOutOfRangeException or ArgumentException or InvalidCastException or EndOfStreamException)
        {
            throw new ProblemException(new UnreadableFile(null, FileKind.Nif, FileFault.DoesNotParse), e);
        }
        return result == 0 ? file : throw new ProblemException(new UnreadableFile(null, FileKind.Nif, FileFault.DoesNotParse));
    }
}
