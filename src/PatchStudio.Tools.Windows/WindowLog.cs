// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using System.Linq;

namespace PatchStudio.Tools.Windows;

/// <summary>The log a program writes into the memo of its main window, xEdit's and the programs built on it, read as it grows.</summary>
internal sealed class WindowLog
{
    private IntPtr _memo;
    private int _read;

    /// <summary>The lines added since the last time; all of them again once the program empties it.</summary>
    /// <param name="windows">The program's windows.</param>
    public List<string> Written(IEnumerable<IntPtr> windows)
    {
        var memo = windows.Where(w => Native.Class(w) == "TfrmMain").SelectMany(Native.Controls).FirstOrDefault(c => Native.Class(c) == "TMemo");
        if (memo != IntPtr.Zero && memo != _memo)
        {
            _memo = memo;
            _read = 0;
        }
        List<string> written = [];
        if (memo == IntPtr.Zero || Native.Lines(memo) is not { } count)
        {
            return written;
        }
        // each line ends in a line break, so the last is the empty one after it
        var ended = count - 1;
        if (ended < _read)
        {
            _read = 0;
        }
        while (_read < ended && Native.Line(memo, _read) is { } line)
        {
            written.Add(line);
            _read++;
        }
        return written;
    }
}
