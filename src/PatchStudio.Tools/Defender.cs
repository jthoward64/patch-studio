// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace PatchStudio.Tools;

/// <summary>Microsoft Defender, asked through a PowerShell no window shows.</summary>
public static class Defender
{
    // the system's answer when the user declines to run a program as administrator
    private const int Declined = 1223;

    internal const string ScansScript = "$s = Get-MpComputerStatus; if ($s.RealTimeProtectionEnabled -and $s.AMRunningMode -eq 'Normal') { exit 0 }; exit 1";

    private static string PowerShell => Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe");

    /// <summary>Whether it scans files as they are opened; false where it is missing, off, or stands aside for another antivirus.</summary>
    public static bool Scans()
    {
        if (!OperatingSystem.IsWindows())
        {
            return false;
        }
        try
        {
            return ToolProcess.Run(new ToolCommand(PowerShell, Arguments(ScansScript), Environment.SystemDirectory)).Exit == 0;
        }
        catch (ToolFailedException)
        {
            return false;
        }
    }

    /// <summary>Has it leave alone the files a program opens, asking the user through the system's prompt to run as administrator.</summary>
    /// <returns>Whether the program is excluded now; false when the user declined.</returns>
    /// <exception cref="Win32Exception">PowerShell could not be started.</exception>
    public static async Task<bool> ExcludeAsync(string program)
    {
        var start = new ProcessStartInfo(PowerShell, string.Join(' ', Arguments(ExcludeScript(program))))
        {
            UseShellExecute = true,
            Verb = "runas",
            WindowStyle = ProcessWindowStyle.Hidden,
            WorkingDirectory = Environment.SystemDirectory,
        };
        try
        {
            using var excluding = Process.Start(start)!;
            await excluding.WaitForExitAsync().ConfigureAwait(false);
            return excluding.ExitCode == 0;
        }
        catch (Win32Exception declined) when (declined.NativeErrorCode == Declined)
        {
            return false;
        }
    }

    /// <summary>Adds the exclusion and exits 0 only once Defender lists it.</summary>
    internal static string ExcludeScript(string program) =>
        $"$p = '{program.Replace("'", "''", StringComparison.Ordinal)}'; Add-MpPreference -ExclusionProcess $p; if ((Get-MpPreference).ExclusionProcess -contains $p) {{ exit 0 }}; exit 1";

    internal static IReadOnlyList<string> Arguments(string script) =>
        ["-NoProfile", "-NonInteractive", "-EncodedCommand", Convert.ToBase64String(Encoding.Unicode.GetBytes(script))];
}
