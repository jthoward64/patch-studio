// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using ReactiveUI.Reactive;
using PatchStudio.Core.Settings;

namespace PatchStudio.ViewModels.CustomPrograms;

/// <summary>A program of the user's being set up.</summary>
internal sealed class ProgramRow(CustomProgram program) : ReactiveObject
{
    public string Name
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = program.Name;

    public string Path
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            if (Name.Length == 0)
            {
                Name = System.IO.Path.GetFileNameWithoutExtension(value);
            }
        }
    } = program.Path;

    public string Arguments
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = program.Arguments;

    public bool WaitForDone
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = program.WaitForDone;

    public CustomProgram Program => new(Name.Trim(), Path.Trim(), Arguments.Trim(), WaitForDone);
}
