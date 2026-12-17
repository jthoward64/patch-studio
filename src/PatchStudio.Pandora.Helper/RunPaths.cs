// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Pandora.Core.Paths.Abstractions;

namespace PatchStudio.Pandora.Helper;

/// <param name="data">The game's data folder.</param>
/// <param name="output">The folder the files go to.</param>
/// <param name="shipped">The folder Pandora's own files are in.</param>
internal sealed class RunPaths(string data, string output, string shipped) : IEnginePathsFacade
{
    public DirectoryInfo GameDataFolder { get; } = new(data);

    public DirectoryInfo OutputFolder { get; } = new(output);

    public DirectoryInfo AssemblyFolder { get; } = new(shipped);

    public DirectoryInfo EngineFolder { get; } = new(Path.Combine(shipped, "Pandora_Engine"));

    public DirectoryInfo TemplateFolder { get; } = new(Path.Combine(shipped, "Pandora_Engine", "Skyrim", "Template"));

    public DirectoryInfo OutputEngineFolder { get; } = new(Path.Combine(output, "Pandora_Engine"));

    public DirectoryInfo OutputMeshesFolder { get; } = new(Path.Combine(output, "meshes"));

    public FileInfo OutputPreviousFile { get; } = new(Path.Combine(output, "Pandora_Engine", "PreviousOutput.txt"));

    public FileInfo ActiveModsFile { get; } = new(Path.Combine(output, "Pandora_Engine", "ActiveMods.json"));

    public FileInfo ConfigFile { get; } = new(Path.Combine(output, "Pandora_Engine", "settings.json"));
}
