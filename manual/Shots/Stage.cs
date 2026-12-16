// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using System.Reactive.Linq;
using Avalonia.Media.Imaging;
using Avalonia.Rendering.Composition;
using Avalonia.Styling;
using PatchStudio.Core.Patchers;
using PatchStudio.ViewModels;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views;

namespace PatchStudio.Manual.Shots;

/// <summary>The app's main window with a new project open over the sample modlist, its settings in a folder of their own.</summary>
internal sealed class Stage : IDisposable
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan Between = TimeSpan.FromMilliseconds(250);

    // equal frames in a row before a window counts as finished drawing
    private const int Settled = 4;

    private readonly SampleModlist _modlist = new();
    private readonly MainWindow _window;

    private Stage()
    {
        var modlist = _modlist.Write();
        var data = new UserData(_modlist.Settings("modlists.xml"), _modlist.Settings("settings.xml"), _modlist.Settings("gui.xml"), () => [modlist]);
        var main = new MainWindowViewModel(PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers")), data);
        _window = new MainWindow { ViewModel = main, Width = 1400, Height = 900, RequestedThemeVariant = ThemeVariant.Dark };
    }

    public ProjectViewModel Project => _window.ViewModel!.Project!;

    public static async Task<Stage> Open()
    {
        var stage = new Stage();
        try
        {
            await stage.OpenProject().ConfigureAwait(true);
            return stage;
        }
        catch
        {
            stage.Dispose();
            throw;
        }
    }

    private async Task OpenProject()
    {
        _window.Show();
        await Until(() => _window.IsLoaded, "the window").ConfigureAwait(true);
        var main = _window.ViewModel!;
        // over the window's own dialogs, as the handler registered last answers first
        main.ChooseModlist.RegisterHandler(context => context.SetOutput(context.Input.Choices.Single().Modlist));
        main.AskToSave.RegisterHandler(context => context.SetOutput(false));
        main.NewProject.Execute().Subscribe();
        await Until(() => main.Project is { Session: not null, Records.Kinds.Count: > 0 }, "the project").ConfigureAwait(true);
        var records = Project.Records!;
        records.Kind ??= records.Kinds.Single(k => k.Name == "Armor");
        await Until(() => records is { Status: null, ListSettled: true, Rows.Count: > 0 }, "the records").ConfigureAwait(true);
    }

    /// <summary>Selects a record by name, as a click in the list does.</summary>
    public async Task Select(string name)
    {
        var records = Project.Records!;
        var row = records.Rows.Single(r => r.Name == name);
        records.SelectedRows = [row];
        records.Selected = row;
        await Until(() => Project.Traits?.Summary is not null, $"the Traits of {name}").ConfigureAwait(true);
    }

    /// <summary>Brings a panel to the front, as the View menu does.</summary>
    public void ShowPanel(string id) => Project.ShowPanel.Execute(id).Subscribe();

    public static async Task Until(Func<bool> condition, string what)
    {
        var waited = Stopwatch.StartNew();
        while (!condition())
        {
            if (waited.Elapsed > Patience)
            {
                throw new TimeoutException($"waited {Patience.TotalSeconds} seconds for {what}");
            }
            await Task.Delay(20).ConfigureAwait(true);
        }
    }

    /// <summary>Saves the window once it has stopped changing.</summary>
    public async Task Save(string path)
    {
        byte[] last = [];
        var (same, waited) = (1, Stopwatch.StartNew());
        while (same < Settled)
        {
            await Task.Delay(Between).ConfigureAwait(true);
            var frame = await Frame().ConfigureAwait(true);
            same = frame.AsSpan().SequenceEqual(last) ? same + 1 : 1;
            last = frame;
            if (waited.Elapsed > Patience)
            {
                throw new TimeoutException($"the window was still changing after {Patience.TotalSeconds} seconds");
            }
        }
        await File.WriteAllBytesAsync(path, last).ConfigureAwait(true);
    }

    // the compositor's own picture, which unlike a render target holds what OpenGL controls drew
    private async Task<byte[]> Frame()
    {
        var visual = ElementComposition.GetElementVisual(_window)!;
        using var shot = await visual.Compositor.CreateCompositionVisualSnapshot(visual, 1).ConfigureAwait(true);
        using var png = new MemoryStream();
        shot.Save(png, PngBitmapEncoderOptions.Default);
        return png.ToArray();
    }

    public void Dispose()
    {
        _window.Close();
        _modlist.Dispose();
    }
}
