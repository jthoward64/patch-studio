// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.VirtualFolder;
using PatchStudio.VirtualFolder.Helper;

using var input = Console.OpenStandardInput();
using var output = Console.OpenStandardOutput();
using var from = Messages.Reader(input);
using var to = Messages.Writer(output);
var (folder, copies, files) = Messages.ReadMount(from);
var overlay = new Overlay(files, copies);
using var slow = new SlowRequests(Console.Error.WriteLine);
try
{
    using var mount = Serving.Start(folder, overlay, copies, slow);
    to.Write((byte)Answer.Ready);
    to.Flush();
    Answered(from, to, overlay);
    return 0;
}
catch (MountException failed)
{
    to.Write((byte)(failed.NotInstalled ? Answer.Missing : Answer.Failed));
    to.Write(failed.Message);
    return 1;
}

// until the app closes its end, or is gone
static void Answered(BinaryReader from, BinaryWriter to, Overlay overlay)
{
    try
    {
        while (true)
        {
            if (from.ReadByte() == Messages.AskReads)
            {
                Messages.WriteReads(to, overlay.Reads());
            }
            else
            {
                Messages.WriteChanges(to, overlay.Changes());
            }
        }
    }
    catch (IOException)
    {
    }
}
