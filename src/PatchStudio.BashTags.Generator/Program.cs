// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.BashTags.Generator;

if (args.Length != 3)
{
    Console.Error.WriteLine("usage: <masterlist.yaml> <prelude.yaml> <out.tsv>");
    return 2;
}
try
{
    var table = MasterlistTags.Read(File.ReadAllText(args[0]), File.ReadAllText(args[1]));
    File.WriteAllText(args[2], string.Concat(table.Select(t => $"{t.Plugin}\t{t.Tag}\t{t.Condition}\n")));
    return 0;
}
catch (InvalidDataException e)
{
    Console.Error.WriteLine($"{args[0]}: {e.Message}");
    return 1;
}
