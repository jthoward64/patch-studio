// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace PatchStudio.Synthesis;

/// <summary>Whether a built patcher can write to disk itself, past the data folder it is handed: its own assemblies, and those it ships that the host
/// does not supply, are searched for the file system calls that write, move or delete files.</summary>
public static class PatcherScan
{
    private const string Marker = "writes-to-disk";

    // by type in System.IO, the members that write; a path's FileStream or StreamWriter is told apart by its constructor taking a string first
    private static readonly Dictionary<string, HashSet<string>> Writing = new(StringComparer.Ordinal)
    {
        ["File"] =
        [
            "WriteAllText", "WriteAllLines", "WriteAllBytes", "WriteAllTextAsync", "WriteAllLinesAsync", "WriteAllBytesAsync", "AppendAllText", "AppendAllLines",
            "AppendAllTextAsync", "AppendAllLinesAsync", "AppendAllBytes", "AppendAllBytesAsync", "AppendText", "Create", "CreateText", "Open", "OpenWrite",
            "OpenHandle", "Delete", "Move", "Copy", "Replace", "CreateSymbolicLink", "SetAttributes", "SetLastWriteTime", "SetLastWriteTimeUtc",
        ],
        ["FileInfo"] = ["Create", "CreateText", "AppendText", "Open", "OpenWrite", "Delete", "MoveTo", "CopyTo", "Replace"],
        ["FileSystemInfo"] = ["Delete"],
        ["Directory"] = ["Delete", "Move", "CreateDirectory"],
        ["DirectoryInfo"] = ["Create", "CreateSubdirectory", "Delete", "MoveTo"],
    };

    private static readonly HashSet<string> PathStreams = ["FileStream", "StreamWriter"];

    /// <summary>Whether the patcher built into the folder writes to disk itself, worked out once per build and kept beside it.</summary>
    /// <param name="built">The built assembly's path, in its build's output folder.</param>
    /// <param name="host">Whether an assembly of the name is the host's own, which the patcher does not ship.</param>
    public static bool WritesToDisk(string built, Func<string, bool> host)
    {
        ArgumentNullException.ThrowIfNull(built);
        ArgumentNullException.ThrowIfNull(host);
        var output = Path.GetDirectoryName(built)!;
        var kept = Path.Combine(Path.GetDirectoryName(output)!, Marker);
        if (File.Exists(kept))
        {
            return File.ReadAllText(kept).Trim() == "true";
        }
        var writes = Directory.EnumerateFiles(output, "*.dll").Where(f => !host(Path.GetFileNameWithoutExtension(f))).Any(Writes);
        File.WriteAllText(kept, writes ? "true" : "false");
        return writes;
    }

    /// <summary>Whether the assembly refers to a file system call that writes; one that does not read as an assembly writes nothing.</summary>
    public static bool Writes(string assembly)
    {
        using var stream = File.OpenRead(assembly);
        using var pe = new PEReader(stream);
        if (!pe.HasMetadata)
        {
            return false;
        }
        var reader = pe.GetMetadataReader();
        foreach (var handle in reader.MemberReferences)
        {
            var member = reader.GetMemberReference(handle);
            if (member.Parent.Kind != HandleKind.TypeReference)
            {
                continue;
            }
            var type = reader.GetTypeReference((TypeReferenceHandle)member.Parent);
            if (!reader.StringComparer.Equals(type.Namespace, "System.IO"))
            {
                continue;
            }
            var (typeName, name) = (reader.GetString(type.Name), reader.GetString(member.Name));
            if (Writing.TryGetValue(typeName, out var members) ? members.Contains(name) : PathStreams.Contains(typeName) && name == ".ctor" && TakesPathFirst(reader, member))
            {
                return true;
            }
        }
        return false;
    }

    // a method signature: its calling convention, its parameter count, its return type, then its first parameter
    private static bool TakesPathFirst(MetadataReader reader, MemberReference member)
    {
        var blob = reader.GetBlobReader(member.Signature);
        var header = blob.ReadSignatureHeader();
        if (header.IsGeneric)
        {
            blob.ReadCompressedInteger();
        }
        return blob.ReadCompressedInteger() > 0 && blob.ReadSignatureTypeCode() == SignatureTypeCode.Void && blob.ReadSignatureTypeCode() == SignatureTypeCode.String;
    }
}
