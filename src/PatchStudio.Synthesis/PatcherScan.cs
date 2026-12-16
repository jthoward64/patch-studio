// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Immutable;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace PatchStudio.Synthesis;

/// <summary>Whether a built patcher can write to disk itself, past the data folder it is handed: its own assemblies, and those it ships that the host
/// does not supply, are searched for the file system calls that write, move or delete files, for processes started and for native code called.</summary>
public static class PatcherScan
{
    private const string Marker = "writes-to-disk";

    private static readonly string[] FileWrites =
    [
        "WriteAllText", "WriteAllLines", "WriteAllBytes", "WriteAllTextAsync", "WriteAllLinesAsync", "WriteAllBytesAsync", "AppendAllText", "AppendAllLines",
        "AppendAllTextAsync", "AppendAllLinesAsync", "AppendAllBytes", "AppendAllBytesAsync", "AppendText", "Create", "CreateText", "Open", "OpenWrite",
        "OpenHandle", "Delete", "Move", "Copy", "Replace", "CreateSymbolicLink", "SetAttributes", "SetLastWriteTime", "SetLastWriteTimeUtc", "SetCreationTime",
        "SetCreationTimeUtc", "SetLastAccessTime", "SetLastAccessTimeUtc", "SetUnixFileMode", "Encrypt", "Decrypt",
    ];

    private static readonly string[] InfoWrites =
    [
        "Delete", "set_LastWriteTime", "set_LastWriteTimeUtc", "set_CreationTime", "set_CreationTimeUtc", "set_LastAccessTime", "set_LastAccessTimeUtc",
        "set_Attributes", "set_UnixFileMode", "CreateAsSymbolicLink",
    ];

    private static readonly string[] FileInfoWrites =
        ["Create", "CreateText", "AppendText", "Open", "OpenWrite", "MoveTo", "CopyTo", "Replace", "set_IsReadOnly", "Encrypt", "Decrypt", .. InfoWrites];

    private static readonly string[] DirectoryWrites =
    [
        "Delete", "Move", "CreateDirectory", "CreateSymbolicLink", "CreateTempSubdirectory", "SetLastWriteTime", "SetLastWriteTimeUtc", "SetCreationTime",
        "SetCreationTimeUtc", "SetLastAccessTime", "SetLastAccessTimeUtc",
    ];

    private static readonly string[] DirectoryInfoWrites = ["Create", "CreateSubdirectory", "MoveTo", .. InfoWrites];

    // by type's full name, the members that write
    private static readonly Dictionary<string, HashSet<string>> Writing = new(StringComparer.Ordinal)
    {
        ["System.IO.File"] = [.. FileWrites],
        ["System.IO.FileInfo"] = [.. FileInfoWrites],
        ["System.IO.FileSystemInfo"] = [.. InfoWrites],
        ["System.IO.Directory"] = [.. DirectoryWrites],
        ["System.IO.DirectoryInfo"] = [.. DirectoryInfoWrites],
        ["System.IO.Path"] = ["GetTempFileName"],
        ["System.IO.Compression.ZipFile"] = ["ExtractToDirectory", "CreateFromDirectory", "Open"],
        ["System.IO.Compression.ZipFileExtensions"] = ["ExtractToDirectory", "ExtractToFile"],
        ["System.Formats.Tar.TarFile"] = ["ExtractToDirectory", "ExtractToDirectoryAsync", "CreateFromDirectory", "CreateFromDirectoryAsync"],
        ["System.Formats.Tar.TarEntry"] = ["ExtractToFile", "ExtractToFileAsync"],
        ["System.IO.Abstractions.IFile"] = [.. FileWrites],
        ["System.IO.Abstractions.IFileInfo"] = [.. FileInfoWrites],
        ["System.IO.Abstractions.IFileSystemInfo"] = [.. InfoWrites],
        ["System.IO.Abstractions.IDirectory"] = [.. DirectoryWrites],
        ["System.IO.Abstractions.IDirectoryInfo"] = [.. DirectoryInfoWrites],
        ["System.IO.Abstractions.IFileStreamFactory"] = ["New", "Create"],
        ["System.Diagnostics.Process"] = ["Start"],
        ["Noggog.FilePath"] = ["Delete"],
        ["Noggog.DirectoryPath"] = ["Create", "Delete", "DeleteEntireFolder"],
        ["Noggog.DirectoryInfoExt"] = ["TryDeleteEntireFolder", "DeleteEntireFolder", "DeleteContainedFiles", "DeepCopy"],
        ["Noggog.IFileSystemExt"] = ["TryDeleteEntireFolder", "DeleteEntireFolder", "DeepCopy"],
    };

    // types whose constructors open a file when handed a path first
    private static readonly HashSet<string> PathStreams = ["System.IO.FileStream", "System.IO.StreamWriter"];

    // what a Mutagen plugin writer is handed to write to a file rather than a stream
    private static readonly HashSet<string> Paths = ["System.String", "Noggog.FilePath", "Mutagen.Bethesda.Plugins.ModPath"];

    /// <summary>Whether the patcher built into the folder writes to disk itself, worked out once per build of the files it ships and kept beside it.</summary>
    /// <param name="built">The built assembly's path, in its build's output folder.</param>
    /// <param name="host">Whether an assembly of the name is the host's own, which the patcher does not ship.</param>
    public static bool WritesToDisk(string built, Func<string, bool> host)
    {
        ArgumentNullException.ThrowIfNull(built);
        ArgumentNullException.ThrowIfNull(host);
        var output = Path.GetDirectoryName(built)!;
        var kept = Path.Combine(Path.GetDirectoryName(output)!, Marker);
        List<string> shipped = [.. Directory.EnumerateFiles(output, "*.dll").Where(f => !host(Path.GetFileNameWithoutExtension(f))).Order(StringComparer.Ordinal)];
        var stamp = string.Join('|', shipped.Select(f => new FileInfo(f)).Select(f => $"{f.Name}:{f.Length}:{f.LastWriteTimeUtc.Ticks}"));
        if (File.Exists(kept) && File.ReadAllText(kept).Split('\n', 2) is [var answer, var seen] && seen == stamp)
        {
            return answer == "true";
        }
        var writes = shipped.Any(Writes);
        File.WriteAllText(kept, $"{(writes ? "true" : "false")}\n{stamp}");
        return writes;
    }

    /// <summary>Whether the assembly refers to a call that writes files or starts a process, or calls native code; one that does not read as an
    /// assembly writes nothing.</summary>
    public static bool Writes(string assembly)
    {
        using var stream = File.OpenRead(assembly);
        using var pe = new PEReader(stream);
        if (!pe.HasMetadata)
        {
            return false;
        }
        var reader = pe.GetMetadataReader();
        if (reader.MethodDefinitions.Any(m => (reader.GetMethodDefinition(m).Attributes & MethodAttributes.PinvokeImpl) != 0))
        {
            return true;
        }
        foreach (var handle in reader.MemberReferences)
        {
            var member = reader.GetMemberReference(handle);
            if (member.Parent.Kind != HandleKind.TypeReference || member.GetKind() != MemberReferenceKind.Method)
            {
                continue;
            }
            var type = TypeNames.Of(reader, (TypeReferenceHandle)member.Parent);
            var name = reader.GetString(member.Name);
            if (Writing.TryGetValue(type, out var members) ? members.Contains(name) : Writes(member, type, name))
            {
                return true;
            }
        }
        return false;
    }

    private static bool Writes(MemberReference member, string type, string name) =>
        (PathStreams.Contains(type) && name == ".ctor" && member.DecodeMethodSignature(TypeNames.Instance, null).ParameterTypes is [var first, ..] && first == "System.String")
        || (type.StartsWith("Mutagen.Bethesda.", StringComparison.Ordinal) && name.StartsWith("WriteToBinary", StringComparison.Ordinal)
            && member.DecodeMethodSignature(TypeNames.Instance, null).ParameterTypes.Any(Paths.Contains));

    // types by their full names, enough to tell a path from a stream
    private sealed class TypeNames : ISignatureTypeProvider<string, object?>
    {
        public static readonly TypeNames Instance = new();

        public static string Of(MetadataReader reader, TypeReferenceHandle handle)
        {
            var type = reader.GetTypeReference(handle);
            var name = reader.GetString(type.Name);
            return reader.GetString(type.Namespace) is { Length: > 0 } space ? $"{space}.{name}" : name;
        }

        public string GetPrimitiveType(PrimitiveTypeCode typeCode) => typeCode == PrimitiveTypeCode.String ? "System.String" : typeCode.ToString();

        public string GetTypeFromReference(MetadataReader reader, TypeReferenceHandle handle, byte rawTypeKind) => Of(reader, handle);

        public string GetTypeFromDefinition(MetadataReader reader, TypeDefinitionHandle handle, byte rawTypeKind)
        {
            var type = reader.GetTypeDefinition(handle);
            return $"{reader.GetString(type.Namespace)}.{reader.GetString(type.Name)}";
        }

        public string GetTypeFromSpecification(MetadataReader reader, object? genericContext, TypeSpecificationHandle handle, byte rawTypeKind) => "";

        public string GetSZArrayType(string elementType) => elementType + "[]";

        public string GetArrayType(string elementType, ArrayShape shape) => elementType + "[,]";

        public string GetByReferenceType(string elementType) => elementType + "&";

        public string GetPointerType(string elementType) => elementType + "*";

        public string GetPinnedType(string elementType) => elementType;

        public string GetGenericInstantiation(string genericType, ImmutableArray<string> typeArguments) => genericType;

        public string GetGenericMethodParameter(object? genericContext, int index) => "";

        public string GetGenericTypeParameter(object? genericContext, int index) => "";

        public string GetFunctionPointerType(MethodSignature<string> signature) => "";

        public string GetModifiedType(string modifier, string unmodifiedType, bool isRequired) => unmodifiedType;
    }
}
