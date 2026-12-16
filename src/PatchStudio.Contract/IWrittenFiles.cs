// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text;

namespace PatchStudio.Contract;

/// <summary>Where a writer puts the files it writes; the host decides whether and where they reach the disk.</summary>
public interface IWrittenFiles
{
    /// <summary>Holds the content at the path, in place of any written there before.</summary>
    /// <param name="path">Relative to the data folder, such as <c>SKSE/Plugins/Foo.ini</c>; it may not lead out of it.</param>
    /// <param name="content">The file's bytes.</param>
    void Write(string path, byte[] content);
}

/// <summary>Text written as <see cref="File"/> writes it: UTF-8 without a byte order mark.</summary>
public static class WrittenText
{
    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false);

    /// <summary>Writes each line followed by <see cref="Environment.NewLine"/>, as <see cref="File.WriteAllLines(string, IEnumerable{string})"/> does.</summary>
    /// <param name="files">Where the file goes.</param>
    /// <param name="path">As <see cref="IWrittenFiles.Write"/> takes it.</param>
    /// <param name="lines">The lines.</param>
    public static void WriteLines(this IWrittenFiles files, string path, IEnumerable<string> lines)
    {
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(lines);
        var text = new StringBuilder();
        foreach (var line in lines)
        {
            text.Append(line).Append(Environment.NewLine);
        }
        files.Write(path, Utf8.GetBytes(text.ToString()));
    }

    /// <summary>Writes the text as it is, as <see cref="File.WriteAllText(string, string)"/> does.</summary>
    /// <param name="files">Where the file goes.</param>
    /// <param name="path">As <see cref="IWrittenFiles.Write"/> takes it.</param>
    /// <param name="text">The file's text.</param>
    public static void WriteText(this IWrittenFiles files, string path, string text)
    {
        ArgumentNullException.ThrowIfNull(files);
        files.Write(path, Utf8.GetBytes(text));
    }
}
