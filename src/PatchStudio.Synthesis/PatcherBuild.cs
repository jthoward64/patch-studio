// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;

namespace PatchStudio.Synthesis;

/// <summary>Builds a Synthesis patcher's project against the host's Mutagen and Synthesis, in a copy of its source so the source stays as it was.</summary>
public static class PatcherBuild
{
    /// <summary>The Mutagen version the host runs, which patchers are built against.</summary>
    public static string MutagenVersion => Version(typeof(Mutagen.Bethesda.Plugins.ModKey));

    /// <summary>The Synthesis version the host runs, which patchers are built against.</summary>
    public static string SynthesisVersion => Version(typeof(Mutagen.Bethesda.Synthesis.IPatcherState));

    /// <summary>The .NET SDK on the path, which builds patchers; null when there is none, so Synthesis is off.</summary>
    public static string? Sdk() =>
        (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator)
            .Select(d => Path.Combine(d, OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet"))
            .FirstOrDefault(File.Exists);

    /// <summary>Builds the project, or takes the build already made from the same source and versions.</summary>
    /// <param name="source">The patcher's source folder, such as a git checkout.</param>
    /// <param name="project">The project file, relative to the source folder.</param>
    /// <param name="cache">The folder builds are kept in.</param>
    /// <param name="cancel">Stops the build.</param>
    /// <returns>The built assembly's path.</returns>
    /// <exception cref="PatcherBuildException">The SDK is missing or the build failed, with what it printed.</exception>
    public static string Build(string source, string project, string cache, CancellationToken cancel = default)
    {
        var sdk = Sdk() ?? throw new PatcherBuildException("No .NET SDK is on the path", "");
        var work = Path.Combine(cache, Key(source, project));
        var output = Path.Combine(work, "out");
        var assembly = Path.Combine(output, AssemblyName(Path.Combine(source, project)) + ".dll");
        if (File.Exists(assembly))
        {
            return assembly;
        }
        var copy = Path.Combine(work, "src");
        if (Directory.Exists(work))
        {
            Directory.Delete(work, recursive: true);
        }
        Copy(source, copy);
        foreach (var file in Directory.EnumerateFiles(copy, "*.*proj", SearchOption.AllDirectories).Concat(Directory.EnumerateFiles(copy, "Directory.Packages.props", SearchOption.AllDirectories)))
        {
            var xml = XDocument.Load(file, LoadOptions.PreserveWhitespace);
            if (PatcherVersions.Swap(xml.Root!, MutagenVersion, SynthesisVersion) | PatcherFramework.Swap(xml.Root!))
            {
                xml.Save(file);
            }
        }
        var start = new ProcessStartInfo(sdk)
        {
            ArgumentList = { "build", Path.Combine(copy, project), "-c", "Release", "-o", output, "-nologo", "-p:TreatWarningsAsErrors=false", "-p:NuGetAudit=false" },
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WorkingDirectory = copy,
        };
        start.Environment["MSBUILDDISABLENODEREUSE"] = "1";
        start.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        start.Environment["DOTNET_NOLOGO"] = "1";
        start.Environment["DOTNET_GENERATE_ASPNET_CERTIFICATE"] = "false";
        using var build = Process.Start(start) ?? throw new PatcherBuildException("The .NET SDK did not start", "");
        using var stop = cancel.Register(() => build.Kill(entireProcessTree: true));
        var said = build.StandardOutput.ReadToEndAsync(CancellationToken.None);
        var failed = build.StandardError.ReadToEndAsync(CancellationToken.None);
        build.WaitForExit();
        cancel.ThrowIfCancellationRequested();
        return build.ExitCode == 0 && File.Exists(assembly)
            ? assembly
            : throw new PatcherBuildException($"Building {project} failed", said.Result + failed.Result);
    }

    /// <summary>The patcher's project in its source: the only project, else the only one referencing Synthesis.</summary>
    /// <exception cref="PatcherBuildException">None is found, or several are and none stands out.</exception>
    public static string FindProject(string source)
    {
        List<string> projects = [.. Files(source).Where(f => f.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))];
        if (projects is [var only])
        {
            return only;
        }
        List<string> patchers = [.. projects.Where(p => File.ReadAllText(Path.Combine(source, p)).Contains("Mutagen.Bethesda.Synthesis", StringComparison.Ordinal))];
        return patchers is [var patcher] ? patcher : throw new PatcherBuildException($"{Path.GetFileName(source)} holds {projects.Count} projects; name the patcher's", "");
    }

    /// <summary>The version a folder's patcher builds as: its files as they stand and the host's versions.</summary>
    public static string Version(string source, string project) => Key(source, project);

    // the source's files as they stand and the versions, so a change to either builds again
    private static string Key(string source, string project)
    {
        var text = new StringBuilder().Append(project).Append('|').Append(MutagenVersion).Append('|').Append(SynthesisVersion).Append('\n');
        foreach (var file in Files(source).Order(StringComparer.Ordinal))
        {
            var info = new FileInfo(Path.Combine(source, file));
            text.Append(file).Append('|').Append(info.Length).Append('|').Append(info.LastWriteTimeUtc.Ticks).Append('\n');
        }
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString())))[..24];
    }

    private static string AssemblyName(string project) =>
        XDocument.Load(project).Descendants().FirstOrDefault(e => e.Name.LocalName == "AssemblyName")?.Value is { Length: > 0 } named ? named : Path.GetFileNameWithoutExtension(project);

    // the source without build output or version control
    private static IEnumerable<string> Files(string source) =>
        Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(source, f))
            .Where(f => !f.Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj" or ".git" or ".vs"));

    private static void Copy(string source, string target)
    {
        foreach (var file in Files(source))
        {
            var to = Path.Combine(target, file);
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            File.Copy(Path.Combine(source, file), to);
        }
    }

    private static string Version(Type type) =>
        type.Assembly.GetName().Version is { } v ? $"{v.Major}.{v.Minor}.{v.Build}" : throw new InvalidOperationException($"{type.Assembly} has no version");
}

/// <summary>A patcher that could not be built.</summary>
public sealed class PatcherBuildException : Exception
{
    public PatcherBuildException()
    {
    }

    public PatcherBuildException(string message)
        : base(message)
    {
    }

    public PatcherBuildException(string message, Exception inner)
        : base(message, inner)
    {
    }

    /// <param name="message">What failed.</param>
    /// <param name="output">What the build printed.</param>
    public PatcherBuildException(string message, string output)
        : base(message) => Output = output;

    /// <summary>What the build printed.</summary>
    public string Output { get; } = "";
}
