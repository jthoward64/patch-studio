// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.GameSetup.Archives;

namespace PatchStudio.Core.GameSetup;

/// <summary>Where a file's bytes come from: a loose file in a layer, or an entry in an archive.</summary>
public readonly union FileSource(DataFile, ArchivedFile) : IEquatable<FileSource>
{
    public bool Equals(FileSource other) => Equals(Value, other.Value);

    public override bool Equals(object? obj) => obj is FileSource other && Equals(other);

    public override int GetHashCode() => Value?.GetHashCode() ?? 0;

    public static bool operator ==(FileSource left, FileSource right) => left.Equals(right);

    public static bool operator !=(FileSource left, FileSource right) => !left.Equals(right);
}
