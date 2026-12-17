// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Synthesis.Settings;

/// <summary>Reads and writes a patcher's settings as Synthesis does, from within the patcher's own load context.</summary>
public interface ISettingsReader
{
    /// <summary>The settings object the JSON holds; a new one for none.</summary>
    /// <exception cref="SettingsFormatException">The JSON does not read as the type.</exception>
    object Read(Type type, string? json);

    /// <summary>The settings object as indented JSON.</summary>
    string Write(object settings);

    /// <summary>What settings of the type take.</summary>
    SettingType Describe(Type type);
}

/// <summary>Text that does not read as a patcher's settings.</summary>
public sealed class SettingsFormatException : Exception
{
    public SettingsFormatException()
    {
    }

    public SettingsFormatException(string message)
        : base(message)
    {
    }

    public SettingsFormatException(string message, Exception inner)
        : base(message, inner)
    {
    }
}
