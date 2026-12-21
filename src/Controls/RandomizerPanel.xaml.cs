using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace APMultiTracker;

/// <summary>One line of the panel's table. State: "header", or the engine's row state (see randomizers.py).
/// Swapped: the entrance (always the bold side) is on the right.</summary>
public sealed record RandoRow(string Left, string Right, string More, string State, bool Fresh, bool Swapped = false)
{
    public string? Tip => State switch
    {
        "sign" => "A sign has shown where this leads, but you haven't been through it yet",
        "open" => "You can get here now. Where it leads stays hidden until you go through it",
        _ => null,
    };
}

public partial class RandomizerPanel : UserControl
{
    private readonly ObservableCollection<RandoRow> _rows = new();
    private SlotView? _slot;
    private bool _syncing;

    /// <summary>This copy of the panel is the one in its own window.</summary>
    public bool Detached { get; set; }
    /// <summary>The user docked, detached, closed or pinned the panel (the new state is already in the config).</summary>
    public event Action? LayoutRequested;

    public RandomizerPanel()
    {
        InitializeComponent();
        List.ItemsSource = _rows;
        Loaded += (_, _) =>
        {
            PinBtn.Visibility = Detached ? Visibility.Visible : Visibility.Collapsed;
            CloseBtn.Visibility = Detached ? Visibility.Collapsed : Visibility.Visible;   // the window has its own
            PopBtn.Tag = Geometry.Parse(Detached ? "M3,5 L21,5 L21,19 L3,19 Z M14,5 L14,19"
                                                 : "M10,5 L4,5 L4,20 L19,20 L19,14 M14,4 L20,4 L20,10 M20,4 L11,13");
            PopBtn.ToolTip = Detached ? "Dock it beside the tracker" : "Open in its own window";
            UpdatePin();
        };
        IsVisibleChanged += (_, e) => { if ((bool)e.NewValue) Refresh(); };
        App.Tracker.FocusChanged += Refresh;
        App.Tracker.Changed += OnTrackerChanged;
    }

    /// <summary>Stop listening: a detached window's panel isn't reused once the window closes.</summary>
    public void Detach()
    {
        App.Tracker.FocusChanged -= Refresh;
        App.Tracker.Changed -= OnTrackerChanged;
    }

    private void OnTrackerChanged(SlotView? slot)
    {
        if (slot == null || slot == _slot || _slot == null) Refresh();
    }

    /// <summary>Follows the focused game. On All games it stays on the last one (a second screen shouldn't go blank).</summary>
    private SlotView? PickSlot()
    {
        var slots = App.Tracker.Slots;
        if (App.Tracker.Focused is { } focused) return focused;
        if (_slot != null && slots.Contains(_slot)) return _slot;
        return slots.FirstOrDefault(s => s.Randomizers.Count > 0) ?? slots.FirstOrDefault();
    }

    public void Refresh()
    {
        if (!IsVisible) return;
        _slot = PickSlot();
        GameText.Text = _slot?.Title ?? "Randomizers";
        SlotText.Text = _slot?.SlotName ?? "";
        var lists = _slot?.Randomizers ?? Array.Empty<RandoList>();
        var current = lists.FirstOrDefault(l => l.Id == App.Config.RandomizerTab) ?? lists.FirstOrDefault();

        _syncing = true;
        // Rebuilt only when the tabs themselves change, so keyboard focus survives an update
        if (!Tabs.Children.OfType<RadioButton>().Select(t => (string)t.Tag).SequenceEqual(lists.Select(l => l.Id)))
        {
            Tabs.Children.Clear();
            foreach (var l in lists)
            {
                var tab = new RadioButton { Style = (Style)FindResource("FilterPill"), Tag = l.Id, Margin = new Thickness(0, 0, 0, 4) };
                tab.Checked += Tab_Checked;
                Tabs.Children.Add(tab);
            }
        }
        foreach (var (tab, l) in Tabs.Children.OfType<RadioButton>().Zip(lists))
        {
            tab.Content = l.Total > 0 ? $"{l.Name}  {l.Found}/{l.Total}" : l.Name;
            tab.IsChecked = l == current;
        }
        MissingToggle.IsChecked = App.Config.RandomizerShowMissing;
        NewToggle.IsChecked = App.Config.RandomizerShowNew;
        int open = current?.Rows.Count(r => r.State == "open") ?? 0;
        NewToggle.Content = open > 0 ? $"New ({open})" : "New";
        _syncing = false;

        bool table = current is { Note.Length: 0 };
        bool pivot = App.Config.RandomizerPivot;
        Tools.Visibility = Titles.Visibility = List.Visibility = table ? Visibility.Visible : Visibility.Collapsed;
        MissingToggle.Visibility = pivot ? Visibility.Collapsed : Visibility.Visible;   // unknowns have no answer to look up
        // Only entrances can be reachable but not yet found
        NewToggle.Visibility = !pivot && (current?.Id == "entrances" || open > 0) ? Visibility.Visible : Visibility.Collapsed;
        ((FrameworkElement)NewToggle.Parent).Visibility = pivot ? Visibility.Collapsed : Visibility.Visible;
        string left = (pivot ? current?.To : current?.From) ?? "", right = (pivot ? current?.From : current?.To) ?? "";
        bool az = App.Config.RandomizerAlphabetical;
        LeftTitle.Content = pivot ? left : $"{left} · {(az ? "A–Z" : "Game order")}";
        LeftTitle.IsHitTestVisible = LeftTitle.Focusable = !pivot;   // answers have no game order, so they're always A-Z
        LeftTitle.ToolTip = az ? "Sorted A–Z. Click for the game's own order" : "In the game's own order. Click to sort A–Z";
        RightTitle.Content = right + "  ⇄";
        RightTitle.ToolTip = "Swap the columns, to look things up the other way round";

        string search = Search.Text.Trim();
        var rows = table ? Build(current!, pivot, App.Config.RandomizerShowMissing, App.Config.RandomizerShowNew, az, search) : new List<RandoRow>();
        if (!rows.SequenceEqual(_rows)) ListSync.Sync(_rows, rows);
        Empty.Text = rows.Count > 0 ? ""
            : current is { Note.Length: > 0 } ? current.Note
            : current != null && search.Length > 0 ? "No matches."
            : current != null ? "Nothing discovered yet. It fills in by itself as you play."
            : _slot == null ? "Add a multiworld to see its randomizers."
            : _slot.IsBusy ? "Building logic…"
            : !_slot.HasData ? "This game isn't being tracked yet."
            : "This game has no randomizers the tracker can follow.";
    }

    private static List<RandoRow> Build(RandoList list, bool pivot, bool missing, bool showNew, bool az, string search)
    {
        bool Match(params string[] texts) =>
            search.Length == 0 || texts.Any(t => t.Contains(search, StringComparison.CurrentCultureIgnoreCase));
        var rows = new List<RandoRow>();
        if (pivot)
        {
            // "Where do I find Hazy Maze Cave?": one line per answer, with everywhere it is
            foreach (var g in list.Rows.SelectMany(e => e.To.Select(to => (to, e))).GroupBy(p => p.to)
                                       .OrderBy(g => g.Key, NaturalComparer.Instance))
            {
                string where = string.Join(", ", g.Select(p => list.Id == "entrances" || p.e.Group.Length == 0
                                                                   ? p.e.From : $"{p.e.From} ({p.e.Group})")
                                                  .Distinct().OrderBy(n => n, NaturalComparer.Instance));
                if (Match(g.Key, where))
                    rows.Add(new RandoRow(g.Key, where, "", g.All(p => p.e.State == "sign") ? "sign" : "found",
                                          g.Any(p => p.e.Fresh.Contains(p.to)), Swapped: true));
            }
            return rows;
        }
        foreach (var group in list.Rows.GroupBy(e => e.Group))
        {
            // The engine sends them in the order the apworld defines them, e.g. SM64's levels in level order
            var shown = (az ? group.OrderBy(e => e.Label, NaturalComparer.Instance) : group.AsEnumerable())
                .Where(e => (e.To.Count > 0 || missing || (showNew && e.State == "open")) && Match(e.From, e.Group, string.Join(", ", e.To)))
                .Select(e => new RandoRow(e.Label,
                    e.To.Count > 0 ? string.Join(", ", e.To) : e.State == "open" ? "???" : "?",
                    e.To.Count > 0 && e.Left > 0 ? $"  +{e.Left} more" : "", e.State, e.Fresh.Count > 0)).ToList();
            if (shown.Count == 0) continue;
            if (group.Key.Length > 0) rows.Add(new RandoRow(group.Key, "", "", "header", false));
            rows.AddRange(shown);
        }
        return rows;
    }

    private void Tab_Checked(object sender, RoutedEventArgs e)
    {
        if (_syncing) return;
        App.Config.RandomizerTab = (string)((RadioButton)sender).Tag;
        App.SaveConfig();
        _rows.Clear();   // start the other list at its top
        Refresh();
    }

    private void Toggles_Changed(object sender, RoutedEventArgs e)
    {
        if (_syncing) return;
        App.Config.RandomizerShowMissing = MissingToggle.IsChecked == true;
        App.Config.RandomizerShowNew = NewToggle.IsChecked == true;
        App.SaveConfig();
        Refresh();
    }

    private void Order_Click(object sender, RoutedEventArgs e)
    {
        App.Config.RandomizerAlphabetical = !App.Config.RandomizerAlphabetical;
        App.SaveConfig();
        _rows.Clear();
        Refresh();
    }

    private void Pivot_Click(object sender, RoutedEventArgs e)
    {
        App.Config.RandomizerPivot = !App.Config.RandomizerPivot;
        App.SaveConfig();
        _rows.Clear();
        Refresh();
    }

    private void Search_Changed(object sender, TextChangedEventArgs e)
    {
        SearchHint.Visibility = Search.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        Refresh();
    }

    private void Pop_Click(object sender, RoutedEventArgs e) => Request(() => App.Config.RandomizersDetached = !Detached);
    private void Close_Click(object sender, RoutedEventArgs e) => Request(() => App.Config.ShowRandomizers = false);
    private void Pin_Click(object sender, RoutedEventArgs e) => Request(() => App.Config.RandomizersOnTop = !App.Config.RandomizersOnTop);

    private void Request(Action change)
    {
        change();
        App.SaveConfig();
        UpdatePin();
        LayoutRequested?.Invoke();
    }

    private void UpdatePin()
    {
        bool on = App.Config.RandomizersOnTop;
        PinBtn.Foreground = (Brush)FindResource(on ? "AccentBrush" : "SubBrush");
        PinBtn.ToolTip = on ? "Always on top: on" : "Always on top: off";
    }

    /// <summary>Self-test.</summary>
    internal int RowCount => _rows.Count;
    internal IReadOnlyList<RandoRow> Rows => _rows;
    internal IEnumerable<string> Listed => _rows.Where(r => r.State != "header").Select(r => r.Left);
    internal int TabCount => Tabs.Children.Count;
}
