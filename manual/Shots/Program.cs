// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using PatchStudio.Manual.Shots;

if (args is ["--patchers", var pages])
{
    PatcherPages.Write(pages);
    return 0;
}
if (args is not [var folder, .. var names])
{
    await Console.Error.WriteLineAsync("usage: PatchStudio.Manual.Shots FOLDER [SHOT...]").ConfigureAwait(false);
    return 2;
}
var unknown = names.Except(Shot.All.Select(s => s.Name)).ToList();
if (unknown.Count > 0)
{
    await Console.Error.WriteLineAsync($"no such shot: {string.Join(", ", unknown)}; there are {string.Join(", ", Shot.All.Select(s => s.Name))}").ConfigureAwait(false);
    return 2;
}
Directory.CreateDirectory(folder);
var exit = 0;
// symbols the UI font lacks otherwise come from whichever fonts happen to be loaded already
var symbols = new FontManagerOptions { FontFallbacks = [new() { FontFamily = "Noto Sans CJK SC" }, new() { FontFamily = "FreeSans" }] };
// without the desktop lifetime, the app opens no window of its own over the user's modlists
PatchStudio.Program.BuildAvaloniaApp().With(symbols).Start(
    (app, _) =>
    {
        // a popup with a surface of its own is not in a picture of the window
        app.Styles.Add(new Style(s => s.OfType<Popup>()) { Setters = { new Setter(Popup.ShouldUseOverlayLayerProperty, true) } });
        // a blinking caret never lets the window settle
        app.Styles.Add(new Style(s => s.OfType<TextBox>()) { Setters = { new Setter(TextBox.CaretBlinkIntervalProperty, TimeSpan.Zero) } });
        using var done = new CancellationTokenSource();
        Dispatcher.UIThread.Post(async () =>
        {
            exit = await Run(folder, names).ConfigureAwait(true);
            await done.CancelAsync().ConfigureAwait(true);
        });
        app.Run(done.Token);
    },
    args);
return exit;

static async Task<int> Run(string folder, string[] names)
{
    var failed = 0;
    foreach (var shot in Shot.All.Where(s => names.Length == 0 || names.Contains(s.Name)))
    {
        try
        {
            using var stage = await Stage.Open(() => shot.Sample(shot.Mods)).ConfigureAwait(true);
            await shot.Arrange(stage).ConfigureAwait(true);
            await stage.Save(Path.Combine(folder, shot.Name + ".webp")).ConfigureAwait(true);
            await Console.Out.WriteLineAsync(shot.Name).ConfigureAwait(true);
        }
#pragma warning disable CA1031 // one shot failing leaves the others to be taken
        catch (Exception e)
#pragma warning restore CA1031
        {
            failed = 1;
            await Console.Error.WriteLineAsync($"{shot.Name}: {e}").ConfigureAwait(true);
        }
    }
    return failed;
}
