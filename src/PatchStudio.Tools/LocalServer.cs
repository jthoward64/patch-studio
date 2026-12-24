// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using System.Net.NetworkInformation;

namespace PatchStudio.Tools;

/// <summary>A program asked over a port of this computer.</summary>
internal sealed class LocalServer : IWindowsServer
{
    private static readonly TimeSpan Moment = TimeSpan.FromMilliseconds(200);

    // how long one try at an answer may take while it starts
    private static readonly TimeSpan Try = TimeSpan.FromSeconds(5);

    private readonly Process _process;
    private readonly HttpClient _http;

    private bool _stopped;

    private LocalServer(Process process, int port)
    {
        _process = process;
        _http = new() { BaseAddress = new UriBuilder(Uri.UriSchemeHttp, "127.0.0.1", port).Uri, Timeout = Timeout.InfiniteTimeSpan };
    }

    /// <summary>Whether a program of this computer listens on a port.</summary>
    public static bool Taken(int port) => IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Any(l => l.Port == port);

    /// <summary>Starts it, and waits until it answers.</summary>
    /// <exception cref="ToolFailedException">It does not start, or ends before it answers.</exception>
    /// <exception cref="OperationCanceledException">It was cancelled.</exception>
    public static LocalServer Start(ToolCommand command, int port, CancellationToken cancel)
    {
        cancel.ThrowIfCancellationRequested();
        var process = ToolProcess.Start(command);
        var log = new ToolLogEnd();
        _ = ToolProcess.Reading(process.StandardOutput, log.Add);
        _ = ToolProcess.Reading(process.StandardError, log.Add);
        var server = new LocalServer(process, port);
        try
        {
            while (server.Send(new(HttpMethod.Get, "/"), Try, cancel) is null)
            {
                if (cancel.WaitHandle.WaitOne(Moment))
                {
                    cancel.ThrowIfCancellationRequested();
                }
                if (process.HasExited)
                {
                    throw new ToolFailedException($"{Path.GetFileName(command.Program)} ended", log.Text);
                }
            }
            return server;
        }
        catch
        {
            server.Dispose();
            throw;
        }
    }

    /// <inheritdoc/>
    public string? Post(string path, string body) => Send(new(HttpMethod.Post, path) { Content = new StringContent(body) }, ServerScript.Patience);

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _stopped, true))
        {
            return;
        }
        ToolProcess.Stop(_process);
        _process.Dispose();
        _http.Dispose();
    }

    private string? Send(HttpRequestMessage request, TimeSpan patience, CancellationToken cancel = default)
    {
        try
        {
            using (request)
            {
                using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancel);
                limit.CancelAfter(patience);
                using var response = _http.Send(request, limit.Token);
                using var reading = new StreamReader(response.Content.ReadAsStream());
                return reading.ReadToEnd();
            }
        }
        catch (Exception e) when (e is HttpRequestException or IOException or OperationCanceledException or ObjectDisposedException)
        {
            return null;
        }
    }
}
