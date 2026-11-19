// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using System.Text;

namespace PatchStudio.Core.Logging;

/// <summary>Writes to the attached debugger's output, the IDE's debug console; nothing when none is attached.</summary>
public sealed class DebuggerWriter : TextWriter
{
    public override Encoding Encoding => Encoding.UTF8;

    public override void Write(char value) => Write(value.ToString());

    public override void Write(string? value)
    {
        if (value is not null && Debugger.IsAttached)
        {
            Debugger.Log(0, null, value);
        }
    }
}
