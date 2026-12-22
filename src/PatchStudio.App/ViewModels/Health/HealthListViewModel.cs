// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;
using System.Globalization;
using System.Reactive;
using System.Reactive.Linq;
using PatchStudio.Contract.Health;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Health;

/// <summary>The Health Checks window's list: each check, its findings by kind, and which one is selected.</summary>
/// <remarks>Checks stand worst first as the window opens and keep that order until it opens again, and lines are kept, so a check that finishes moves nothing else.</remarks>
internal sealed class HealthListViewModel : ReactiveObject
{
    private readonly Func<string, string?> _layerName;
    private readonly Func<string, CheckProgress> _progressOf;
    private readonly HealthToggle _setAside = new(null, Strings.HealthShowAcknowledged, Strings.HealthShowAcknowledgedTip);
    private Dictionary<ItemKey, HealthItem> _lines = [];
    private List<string> _order = [];
    private HealthReading? _reading;
    private bool _resetting;

    /// <param name="layerName">A layer's name, by its ID; null when it is gone.</param>
    /// <param name="progressOf">Whether a check runs or waits to, by its qualified name.</param>
    public HealthListViewModel(Func<string, string?> layerName, Func<string, CheckProgress> progressOf)
    {
        (_layerName, _progressOf) = (layerName, progressOf);
        Toggles =
        [
            new(HealthLevel.Problem, Strings.HealthShowProblems), new(HealthLevel.Warning, Strings.HealthShowWarnings), new(HealthLevel.Info, Strings.HealthShowInformation), _setAside,
        ];
        ShowAll = ReactiveCommand.Create(() => { Layer = null; });
        Observable.Merge([
                this.WhenAnyValue(l => l.Search).Select(_ => Unit.Default), this.WhenAnyValue(l => l.Layer).Select(_ => Unit.Default),
                .. Toggles.Select(t => t.WhenAnyValue(x => x.IsOn).Select(_ => Unit.Default))])
            .Where(_ => !_resetting)
            .Subscribe(_ => List());
    }

    public ObservableCollection<HealthItem> Items { get; } = [];

    public HealthItem? Selected
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public string Search
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    /// <summary>The levels to list, then the findings set aside.</summary>
    public IReadOnlyList<HealthToggle> Toggles { get; }

    /// <summary>The layer whose findings alone are listed, by its ID; null to list every finding.</summary>
    public string? Layer
    {
        get;
        private set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(LayerText));
        }
    }

    /// <summary>Says which layer's findings are listed; null when all are.</summary>
    public string? LayerText => Layer is { } layer ? Formats.Format(Formats.HealthOnlyLayer, _layerName(layer) ?? layer) : null;

    /// <summary>Lists the findings about any layer or none again.</summary>
    public ReactiveCommand<Unit, Unit> ShowAll { get; }

    /// <summary>Whether the window is open.</summary>
    public bool IsOpen { get; private set; }

    /// <summary>Whether the filters leave nothing to list.</summary>
    public bool NoneListed => _reading is { Checks.Count: > 0 } && Items.Count == 0;

    /// <summary>Lists everything the user has not set aside, the worst first, as the window opens; one open already only turns to the layer.</summary>
    /// <param name="layer">The layer whose findings alone to list, by its ID; null for every finding.</param>
    public void Open(string? layer)
    {
        if (IsOpen && layer is null)
        {
            return;
        }
        _resetting = true;
        (Search, Layer) = ("", layer);
        foreach (var toggle in Toggles.Where(_ => !IsOpen))
        {
            toggle.IsOn = toggle.Level is not null;
        }
        _resetting = false;
        if (!IsOpen)
        {
            _order = [];
            Selected = null;
        }
        IsOpen = true;
        List();
    }

    public void Close() => IsOpen = false;

    /// <param name="reading">The project's health as read; null with no session.</param>
    public void Show(HealthReading? reading)
    {
        _reading = reading;
        List();
    }

    /// <summary>Shows on the checks' lines which one runs and which wait.</summary>
    public void ShowProgress()
    {
        foreach (var check in _lines.Values.OfType<CheckItem>())
        {
            check.Progress = _progressOf(check.Row.Name);
        }
    }

    private void List()
    {
        var checks = _reading?.Checks ?? [];
        if (!IsOpen)
        {
            _order = [];
        }
        _order = [.. _order.Union(checks.Select(c => c.Name))];
        var filter = new HealthFilter(
            Search.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries), Layer,
            Toggles.Where(t => t.IsOn).Select(t => t.Level).OfType<HealthLevel>().ToHashSet(), _setAside.IsOn);
        var lines = new Dictionary<ItemKey, HealthItem>();
        List<HealthItem> items = [];
        List<FindingRowViewModel> found = [];
        foreach (var check in checks.OrderBy(c => _order.IndexOf(c.Name)))
        {
            var finds = check.Findings.Where(f => filter.Finds(check, f)).ToList();
            found.AddRange(finds);
            var listed = finds.Where(filter.Lists).ToList();
            if (listed.Count > 0 || filter.ListsAlone(check))
            {
                items.AddRange(Lines(check, listed, lines));
            }
        }
        var unused = Layer is null && Search.Length == 0 ? _reading?.Unused ?? [] : [];
        if (_setAside.IsOn && unused.Count > 0)
        {
            items.Add(Line(new(null), lines, () => new UnusedHeadingItem()));
            items.AddRange(unused.Select((u, i) => UnusedLine(u, i, lines)));
        }
        foreach (var toggle in Toggles)
        {
            toggle.Count = toggle.Level is { } level ? found.Count(f => !f.IsAcknowledged && f.Finding.Level == level) : found.Count(f => f.IsAcknowledged) + unused.Count;
        }
        var selected = NextSelected(items);
        _lines = lines;
        ShowProgress();
        CollectionSync.To(Items, items);
        Selected = selected;
        this.RaisePropertyChanged(nameof(NoneListed));
        this.RaisePropertyChanged(nameof(LayerText));
    }

    private IEnumerable<HealthItem> Lines(CheckRowViewModel check, List<FindingRowViewModel> listed, Dictionary<ItemKey, HealthItem> lines)
    {
        var kinds = check.Findings.Select(f => f.Finding.Code).Distinct().Count() > 1;
        var head = Line(new(check.Name), lines, () => new CheckItem(check));
        (head.Row, head.Open) = (check, kinds ? [] : [.. listed.Where(f => !f.IsAcknowledged)]);
        yield return head;
        foreach (var kind in listed.GroupBy(f => f.Finding.Code, StringComparer.Ordinal))
        {
            if (kinds)
            {
                var heading = Line(new(check.Name, kind.Key), lines, () => new KindItem(check, kind.Key, kind.First().Kind ?? Strings.HealthKindOther));
                (heading.Row, heading.Count, heading.Open) = (check, kind.Count(), [.. kind.Where(f => !f.IsAcknowledged)]);
                yield return heading;
            }
            foreach (var finding in kind)
            {
                var line = Line(new(check.Name, kind.Key, finding.Key), lines, () => new FindingItem(finding, check.Title));
                (line.Row, line.IsUnderKind) = (finding, kinds);
                yield return line;
            }
        }
    }

    private UnusedItem UnusedLine(UnusedRowViewModel row, int at, Dictionary<ItemKey, HealthItem> lines)
    {
        var line = Line(new(null, at.ToString(CultureInfo.InvariantCulture)), lines, () => new UnusedItem(row));
        line.Row = row;
        return line;
    }

    private T Line<T>(ItemKey key, Dictionary<ItemKey, HealthItem> lines, Func<T> make)
        where T : HealthItem
    {
        var line = _lines.GetValueOrDefault(key) as T ?? make();
        lines.Add(key, line);
        return line;
    }

    // the selected line while it stays, else the closest one after it, then before it, of its check, then of any
    private HealthItem? NextSelected(List<HealthItem> items)
    {
        if (Selected is not { } selected || Items.IndexOf(selected) is not (>= 0 and var at))
        {
            return items.FirstOrDefault();
        }
        var stays = items.ToHashSet();
        List<HealthItem> near = [.. Items.Skip(at).Concat(Items.Take(at).Reverse()).Where(stays.Contains)];
        return stays.Contains(selected) ? selected
            : near.FirstOrDefault(i => i is FindingItem && i.Check == selected.Check) ?? near.FirstOrDefault(i => i.Check == selected.Check) ?? near.FirstOrDefault() ?? items.FirstOrDefault();
    }

    private readonly record struct ItemKey(string? Check, string? Code = null, string? Finding = null);
}
