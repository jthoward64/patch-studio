// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.IO.Abstractions;
using System.IO.Compression;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.InteropServices;
using PatchStudio.Synthesis;
using Shouldly;

namespace PatchStudio.Core.Tests.Synthesis;

/// <summary>What a patcher's assemblies are searched for to tell whether it can write to disk itself.</summary>
public sealed class PatcherScanTests
{
    public static TheoryData<string> Writing() =>
    [
        "System.IO.File.WriteAllText", "System.IO.File.SetCreationTimeUtc", "System.IO.File.SetUnixFileMode", "System.IO.FileSystemInfo.set_LastWriteTime",
        "System.IO.FileSystemInfo.set_Attributes", "System.IO.FileInfo.set_IsReadOnly", "System.IO.Directory.SetLastWriteTime", "System.IO.Directory.CreateSymbolicLink",
        "System.IO.Directory.CreateTempSubdirectory", "System.IO.Path.GetTempFileName", "System.IO.Compression.ZipFile.ExtractToDirectory",
        "System.IO.Compression.ZipFileExtensions.ExtractToFile", "System.IO.Abstractions.IFile.WriteAllText", "System.IO.Abstractions.IDirectory.Delete",
        "System.Diagnostics.Process.Start", "Noggog.DirectoryPath.DeleteEntireFolder", "Noggog.IFileSystemExt.DeleteEntireFolder", "Mutagen.Bethesda.Skyrim.SkyrimModBinaryTranslationMixIn.WriteToBinary",
    ];

    public static TheoryData<string> Reading() =>
    [
        "System.IO.File.ReadAllText", "System.IO.File.Exists", "System.IO.Directory.EnumerateFiles", "System.IO.FileInfo.get_Length", "System.IO.Path.Combine",
        "System.IO.Compression.ZipFile.OpenRead", "System.IO.Abstractions.IFile.ReadAllText", "System.Diagnostics.Process.GetCurrentProcess",
        "Mutagen.Bethesda.Skyrim.SkyrimModBinaryTranslationMixIn.WriteToBinary(Stream)",
    ];

    [Theory]
    [MemberData(nameof(Writing))]
    public void ACallThatWritesFilesOrStartsAProcessMarksThePatcher(string member)
    {
        using var tree = new TempTree();

        PatcherScan.Writes(Probe(tree, "Probe", il => Call(il, Member(member)))).ShouldBeTrue();
    }

    [Theory]
    [MemberData(nameof(Reading))]
    public void ACallThatOnlyReadsLeavesThePatcherUnmarked(string member)
    {
        using var tree = new TempTree();

        PatcherScan.Writes(Probe(tree, "Probe", il => Call(il, Member(member)))).ShouldBeFalse();
    }

    [Fact]
    public void NativeCodeCalledMarksThePatcherAndAStreamOpenedFromAPathDoesWhereOneFromAHandleDoesNot()
    {
        using var tree = new TempTree();

        PatcherScan.Writes(Probe(tree, "Native", il => { }, native: true)).ShouldBeTrue();
        PatcherScan.Writes(Probe(tree, "Path", il => Call(il, typeof(FileStream).GetConstructor([typeof(string), typeof(FileMode)])!))).ShouldBeTrue();
        PatcherScan.Writes(Probe(tree, "Handle", il => Call(il, typeof(FileStream).GetConstructor([typeof(Microsoft.Win32.SafeHandles.SafeFileHandle), typeof(FileAccess)])!)))
            .ShouldBeFalse();
    }

    [Fact]
    public void ABuildIsScannedAgainOnceTheFilesItShipsChange()
    {
        using var tree = new TempTree();
        var built = tree.Path("builds/key/bin/Patcher.dll");
        Directory.CreateDirectory(Path.GetDirectoryName(built)!);
        File.Copy(Probe(tree, "Clean", il => Call(il, Member("System.IO.File.ReadAllText"))), built);

        PatcherScan.WritesToDisk(built, _ => false).ShouldBeFalse();
        PatcherScan.WritesToDisk(built, _ => false).ShouldBeFalse();
        File.Copy(Probe(tree, "Dirty", il => Call(il, Member("System.IO.File.Delete"))), built, overwrite: true);
        File.SetLastWriteTimeUtc(built, DateTime.UtcNow.AddMinutes(1));

        PatcherScan.WritesToDisk(built, _ => false).ShouldBeTrue();
        File.ReadAllText(tree.Path("builds/key/writes-to-disk")).ShouldStartWith("true\n");
    }

    // a method by its type's full name and its name, the first of that name, or with (Stream) the one taking a stream second
    private static MethodInfo Member(string name)
    {
        var stream = name.EndsWith("(Stream)", StringComparison.Ordinal);
        name = stream ? name[..^"(Stream)".Length] : name;
        var dot = name.LastIndexOf('.', StringComparison.Ordinal);
        var (typeName, member) = (name[..dot], name[(dot + 1)..]);
        Type[] anchors = [typeof(File), typeof(ZipFile), typeof(ZipFileExtensions), typeof(IFileSystem), typeof(System.Diagnostics.Process), typeof(Noggog.DirectoryPath), typeof(Mutagen.Bethesda.Skyrim.SkyrimMod)];
        var type = anchors.Select(a => a.Assembly.GetType(typeName)).FirstOrDefault(t => t is not null) ?? Type.GetType(typeName) ?? throw new InvalidOperationException(typeName);
        return type.GetMethods().Where(m => m.Name == member)
            .First(m => !member.StartsWith("WriteToBinary", StringComparison.Ordinal) || m.GetParameters()[1].ParameterType == (stream ? typeof(Stream) : typeof(Noggog.FilePath)));
    }

    private static void Call(ILGenerator il, MethodBase method)
    {
        if (method is ConstructorInfo constructor)
        {
            foreach (var parameter in constructor.GetParameters())
            {
                il.Emit(parameter.ParameterType.IsValueType ? OpCodes.Ldc_I4_0 : OpCodes.Ldnull);
            }
            il.Emit(OpCodes.Newobj, constructor);
        }
        else
        {
            il.Emit(OpCodes.Ldftn, (MethodInfo)method);
        }
        il.Emit(OpCodes.Pop);
    }

    // an assembly holding one method with the body, and a native import when asked
    private static string Probe(TempTree tree, string name, Action<ILGenerator> body, bool native = false)
    {
        var builder = new PersistedAssemblyBuilder(new AssemblyName(name), typeof(object).Assembly);
        var type = builder.DefineDynamicModule(name).DefineType($"{name}.Calls", TypeAttributes.Public | TypeAttributes.Abstract | TypeAttributes.Sealed);
        var il = type.DefineMethod("Run", MethodAttributes.Public | MethodAttributes.Static, typeof(void), Type.EmptyTypes).GetILGenerator();
        body(il);
        il.Emit(OpCodes.Ret);
        if (native)
        {
            type.DefinePInvokeMethod(
                "getpid", "libc", MethodAttributes.Public | MethodAttributes.Static | MethodAttributes.PinvokeImpl, CallingConventions.Standard, typeof(int), Type.EmptyTypes,
                CallingConvention.Cdecl, CharSet.Ansi);
        }
        type.CreateType();
        var path = tree.Path($"{name}.dll");
        builder.Save(path);
        return path;
    }
}
