// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Linq;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Settings;

/// <summary>The settings dialog: its pages, each holding its changes until they are applied, and the page shown.</summary>
internal sealed class SettingsViewModel : ReactiveObject, IDisposable
{
    private readonly IDisposable _dirty;

    public SettingsViewModel(IReadOnlyList<ISettingsPage> pages)
    {
        (Pages, Selected) = (pages, pages[0]);
        var dirty = pages.Select(p => p.WhenAnyValue(x => x.IsDirty)).CombineLatest(all => all.Any(d => d));
        _dirty = dirty.Subscribe(d => IsDirty = d);
        Apply = ReactiveCommand.CreateFromTask(ApplyAllAsync, dirty);
        Ok = ReactiveCommand.CreateFromTask(ApplyAllAsync);
        RestoreDefaults = ReactiveCommand.Create(
            () => (Selected as IDefaultsPage)?.RestoreDefaults(),
            Observable.Switch(this.WhenAnyValue(m => m.Selected)
                .Select(page => page is IDefaultsPage defaults ? defaults.WhenAnyValue(d => d.IsDefault).Select(d => !d) : Observable.Return(false))));
    }

    public IReadOnlyList<ISettingsPage> Pages { get; }

    public ISettingsPage? Selected
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(HasDefaults));
        }
    }

    /// <summary>Whether the page shown has defaults to go back to.</summary>
    public bool HasDefaults => Selected is IDefaultsPage;

    /// <summary>Whether any page holds changes not yet applied.</summary>
    public bool IsDirty
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Why the last apply stopped short.</summary>
    public string? Error
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>True once every page's changes are kept.</summary>
    public ReactiveCommand<Unit, bool> Apply { get; }

    /// <summary>Applies the changes; true when the dialog can close.</summary>
    public ReactiveCommand<Unit, bool> Ok { get; }

    /// <summary>Puts the defaults in the page shown, to keep once applied.</summary>
    public ReactiveCommand<Unit, Unit> RestoreDefaults { get; }

    public ReactiveCommand<Unit, Unit> Cancel { get; } = ReactiveCommand.Create(() => { });

    /// <summary>Asks the user whether to apply changes; null to keep the dialog open, true to apply, false to discard.</summary>
    public Interaction<string, bool?> AskToApply { get; } = new();

    /// <summary>Asks the user whether to keep changes that delete something; the dialog stays open, with nothing kept, when not.</summary>
    public Interaction<Confirmation, bool> AskFirst { get; } = new();

    /// <summary>Applies or discards changes not yet applied as the user chooses.</summary>
    /// <returns>False when the dialog stays open.</returns>
    public async Task<bool> ResolveUnappliedAsync() =>
        !IsDirty || await AskToApply.Handle(Strings.SettingsUnapplied).ConfigureAwait(true) switch
        {
            null => false,
            true => await ApplyAllAsync().ConfigureAwait(true),
            false => true,
        };

    public void Dispose() => _dirty.Dispose();

    private async Task<bool> ApplyAllAsync()
    {
        foreach (var page in Pages.Where(p => p.IsDirty).ToList())
        {
            if (await page.AskFirstAsync().ConfigureAwait(true) is { } asked)
            {
                Selected = page;
                if (!await AskFirst.AskAsync(asked).ConfigureAwait(true))
                {
                    return false;
                }
            }
        }
        foreach (var page in Pages.Where(p => p.IsDirty))
        {
            if (page.Apply() is { } error)
            {
                Selected = page;
                Error = error;
                return false;
            }
        }
        Error = null;
        return true;
    }
}
