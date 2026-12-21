using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Media;

namespace APMultiTracker;

/// <summary>One location that hasn't been checked yet.</summary>
public sealed record CheckItem(long Id, string Name, string Region, string Status, bool Excluded, string? Hint, string? Key = null)
{
    /// <summary>The area the player is in right now, when this check is there (games whose client reports it).</summary>
    public string? HereArea { get; init; }
    public bool Here => HereArea != null;
    /// <summary>Region heading, with the player's current area first under its own heading.</summary>
    public string GroupKey => HereArea != null ? "📍 Current area: " + HereArea : Extra ? "🌿 " + Region : Region;
    /// <summary>Without region groups: the current area's checks under one heading, extra rows under theirs, the rest
    /// with none.</summary>
    public string HereGroup => HereArea != null ? "📍 Current area: " + HereArea : Extra ? "🌿 " + Region : "";
    /// <summary>The location's real name (Name may include an alias), for explain / logical path.</summary>
    public string LookupName => string.IsNullOrEmpty(Key) ? Name : Key;
    public bool IsHidden => Status == "ignored";
    public bool IsInLogic => Status == "in_logic";
    public bool IsGlitched => Status == "glitched";
    /// <summary>The tracker can't know this check's logic (e.g. Pokédex checks with randomized wild Pokémon): shown with
    /// a grey "?" and never counted as in logic.</summary>
    public bool IsUncertain => Status == "uncertain";
    /// <summary>Why the logic is unknown (uncertain checks), or what an extra row is.</summary>
    public string? Note { get; init; }
    /// <summary>Not an Archipelago location, e.g. a wild encounter (Pokémon Emerald), but listed and counted like a
    /// check; hiding it is how it's ticked off.</summary>
    public bool Extra { get; init; }
    /// <summary>A reachable entrance whose destination isn't known yet (entrance randomizers), like UT's unconnected lines.</summary>
    public bool IsEntrance => Status == "entrance";
    /// <summary>Where a new entrance leads, when a castle sign has already shown it ("" otherwise).</summary>
    public string EntranceNote => IsEntrance && Note != null ? "  " + Note : "";
    public bool HasHint => !string.IsNullOrEmpty(Hint);
    /// <summary>Sort order: by status, with excluded checks after the others of the same status (as UT groups them).</summary>
    public int Rank => Status switch { "in_logic" or "entrance" => 0, "glitched" => 2, "uncertain" => 3, "out_of_logic" => 4, _ => 6 } + (Excluded ? 1 : 0);
    /// <summary>Shown with an EXCLUDED tag (not when hidden: the Hidden list is just that).</summary>
    public bool ShowExcluded => Excluded && !IsHidden;

    public Brush DotBrush => Status switch
    {
        "in_logic" => Brushes2.InLogic,
        "entrance" => Brushes2.Entrance,
        "glitched" => Brushes2.Glitched,
        _ => Brushes2.OutLogic,
    };
    public Brush NameBrush => Excluded && Status is "in_logic" or "glitched" ? Brushes2.Sub : Status switch
    {
        "in_logic" => Brushes2.Text,
        "uncertain" => Brushes2.Sub,
        "entrance" => Brushes2.Entrance,   // like UT's unconnected lines
        "glitched" => Brushes2.GlitchedText,
        _ => Brushes2.Dim,
    };
    public string StatusTip => Status switch
    {
        "in_logic" when Excluded => "In logic (excluded)",
        "glitched" when Excluded => "Reachable with glitches / tricks (excluded)",
        "in_logic" => "In logic",
        "entrance" when Note != null => "An entrance you can reach but haven't been through yet. A castle sign has shown where it leads",
        "entrance" => "An entrance you can reach but haven't been through yet. Where it leads shows up once you've found it",
        "glitched" => "Reachable with glitches / tricks",
        "ignored" => "Hidden",
        "uncertain" => Note ?? "Logic unknown: the tracker can't tell whether this check is reachable",
        _ when Extra && Note != null => Note,
        _ => "Out of logic",
    };
}

/// <summary>An item received: how many, and <see cref="Last"/> = when the latest one arrived (higher is more recent).</summary>
public sealed record ItemCount(string Name, int Count, bool Progression, int Last = -1)
{
    /// <summary>Hover text: the full name (the list trims long ones) and how many.</summary>
    public string Tip => Count > 1 ? $"{Name} ×{Count}" : Name;
}

/// <summary>One of the game's items for "Where is my item?".</summary>
public sealed record HintItem(string Name, int Total, int Left, bool Hinted, bool Found)
{
    /// <summary>How many of it are still out there ("none left" once you've received them all).</summary>
    public string LeftText => Total <= 0 ? "" : Left > 0 ? $"×{Left}" : "none left";
    public string Tag => Hinted ? "HINTED" : Found ? "FOUND" : "";
    public bool HasTag => Tag.Length > 0;
}

/// <summary>A hint involving this slot: one of its items somewhere, or someone's item in its world.</summary>
public sealed record HintInfo(string Item, string Location, string Receiver, string Finder, string Entrance,
                              bool Found, int Status, bool Mine, bool InMyWorld, bool Progression)
{
    /// <summary>"at Location in Finder's world" / "at Location" (own world) for your items; "Receiver's item at Location" for others.</summary>
    public string Where => Mine
        ? (InMyWorld ? $"at {Location} (your world)" : $"at {Location} in {Finder}'s world")
        : $"for {Receiver}, at {Location}";
    public bool HasEntrance => Entrance.Length > 0;
    public string EntranceText => $"via {Entrance}";
    public double Fade => Found ? 0.45 : 1;
}

/// <summary>An event the logic has reached (UT's /event_inventory), and the event location it came from.</summary>
public sealed record EventItem(string Name, string Location)
{
    /// <summary>Most games name the event after its location; only show the location when it adds something.</summary>
    public bool ShowLocation => Location.Length > 0 && Location != Name;
}

internal static class Json
{
    /// <summary>A number from a JsonNode whether it was parsed (JsonElement) or built in code (int/long).</summary>
    public static long Long(JsonNode? n, long fallback = 0)
    {
        if (n is not JsonValue v) return fallback;
        if (v.TryGetValue(out long l)) return l;
        if (v.TryGetValue(out int i)) return i;
        if (v.TryGetValue(out double d)) return (long)d;
        return fallback;
    }
}

internal static class Brushes2
{
    private static SolidColorBrush F(uint rgb)
    {
        var b = new SolidColorBrush(Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb));
        b.Freeze();
        return b;
    }
    public static readonly Brush InLogic = F(0x4ADE80);
    public static readonly Brush Glitched = F(0xFBBF24);
    public static readonly Brush GlitchedText = F(0xFDE7B0);
    public static readonly Brush OutLogic = F(0x5A5A5A);
    public static readonly Brush Text = F(0xF2F2F2);
    public static readonly Brush Dim = F(0x8A8A8A);
    public static readonly Brush Accent = F(0x22C7E6);
    public static readonly Brush Danger = F(0xF87171);
    public static readonly Brush Sub = F(0x9A9A9A);
    public static readonly Brush Hint = F(0xC084FC);
    public static readonly Brush Entrance = F(0x89F336);   // UT's colour for unconnected entrances
}

/// <summary>One randomizer a game has on, and what you've discovered of it (one tab of the randomizers panel).</summary>
public sealed record RandoList(string Id, string Name, string From, string To, int Found, int Total, string Note, IReadOnlyList<RandoEntry> Rows);

/// <summary>Label: From, as shown under the Group heading. To: what it turned out to be (empty = not found). Left: how many more there are. Fresh: the newest discovery.</summary>
public sealed record RandoEntry(string From, string Label, string Group, IReadOnlyList<string> To, int Left, string State, IReadOnlyList<string> Fresh);

/// <summary>Live state of one tracked slot, bound by the UI.</summary>
public sealed class SlotView : INotifyPropertyChanged
{
    public SlotRef Ref { get; }
    public int Index { get; set; }
    private int _columnRank;
    /// <summary>Position in the All games columns (the user's drag order, then room order); locked games still go last.</summary>
    public int ColumnRank { get => _columnRank; set { if (_columnRank != value) { _columnRank = value; Notify(nameof(ColumnRank)); } } }

    public SlotView(SlotRef slot)
    {
        Ref = slot;
        _game = slot.Game;
        OverviewView = new System.Windows.Data.ListCollectionView(Overview);
        OverviewView.GroupDescriptions.Add(new System.Windows.Data.PropertyGroupDescription(
            App.Config.OverviewGroupByRegion ? nameof(CheckItem.GroupKey) : nameof(CheckItem.HereGroup)));
    }

    private string _game;
    public string Game { get => _game; set { if (Set(ref _game, value)) { Notify(nameof(Title)); LoadArt(); } } }
    public string SlotName => Ref.Name;
    public string Title => string.IsNullOrEmpty(Game) ? Ref.Name : Game;

    private string _status = "offline";
    public string Status { get => _status; set { if (Set(ref _status, value)) NotifyStatus(); } }
    private string _message = "";
    public string Message { get => _message; set { if (Set(ref _message, value)) NotifyStatus(); } }
    private string _warning = "";
    public string Warning { get => _warning; set { if (Set(ref _warning, value)) Notify(nameof(HasWarning)); } }
    public bool HasWarning => Warning.Length > 0;

    /// <summary>The slot number on the server (0 until connected).</summary>
    public int SlotNumber { get; private set; }
    public int Checked { get; private set; }
    public int Total { get; private set; }
    public int InLogic { get; private set; }
    public int Glitched { get; private set; }
    public int Hinted { get; private set; }
    public int Hidden { get; private set; }
    /// <summary>Reachable entrances that don't lead anywhere known yet.</summary>
    public int Entrances { get; private set; }
    /// <summary>Things to do now: checks in logic plus new entrances to go through.</summary>
    public int ToDo => InLogic + Entrances;
    public string GoMode { get; private set; } = "no";
    /// <summary>The slot has reported its goal as complete (client status GOAL).</summary>
    public bool Goal { get; private set; }
    public bool ShowCount => !Goal && !Locked && !IsSlotLock;
    /// <summary>Where the player is right now ("" when the game doesn't report it or isn't running).</summary>
    public string AreaName { get; private set; } = "";
    /// <summary>"" = this game has no area support; else "ok", "label" (known, but no checks to list), "waiting",
    /// "unrecognised" or "unavailable".</summary>
    public string AreaState { get; private set; } = "";
    /// <summary>Why the area isn't shown (for the tooltip), when it isn't.</summary>
    public string AreaDetail { get; private set; } = "";
    public bool HasArea => AreaState == "ok" && AreaName.Length > 0;
    /// <summary>Show the area line: where you are, or (in grey) why it isn't known, for games that can report it.</summary>
    public bool ShowAreaLine => AreaState.Length > 0;
    /// <summary>Checks left in the current area.</summary>
    public int HereCount { get; private set; }
    /// <summary>Of those: in logic, and glitched (excluded checks don't count, as elsewhere).</summary>
    public int HereInLogic { get; private set; }
    public int HereGlitched { get; private set; }
    public string AreaText => AreaState switch
    {
        "" => "",
        _ when HasArea => $"📍 {AreaName}" + (HereCount > 0 ? $" · {HereCount} {(HereCount == 1 ? "check" : "checks")} here" : " · no checks here"),
        "label" => $"📍 Area: {AreaName}",   // known but not a place with checks, e.g. The Wind Waker's "At Sea"
        "unrecognised" => "📍 Area: not recognised",
        "unavailable" => "📍 Area: unavailable",
        _ => "📍 Area: not reported",
    };
    /// <summary>The area line's coloured parts: " · N in logic" (green) and " · N glitched" (yellow, when any).</summary>
    public string AreaInLogicText => HasArea && HereCount > 0 ? $" · {HereInLogic} in logic" : "";
    public string AreaGlitchedText => HasArea && HereGlitched > 0 ? $" · {HereGlitched} glitched" : "";
    public string AreaTip => HasArea ? AreaText + AreaInLogicText + AreaGlitchedText : AreaDetail;
    public Brush AreaBrush => HasArea ? Brushes2.Accent : Brushes2.Sub;

    /// <summary>Locked by a SlotLock player: nothing in this game counts as in logic until its unlock item arrives.</summary>
    public bool Locked { get; private set; }
    /// <summary>This slot is a SlotLock player (nothing to track; it shows which games it has unlocked).</summary>
    public bool IsSlotLock { get; private set; }
    public IReadOnlyList<string> SlotLockLocked { get; private set; } = Array.Empty<string>();
    public IReadOnlyList<string> SlotLockUnlocked { get; private set; } = Array.Empty<string>();
    private JsonObject? _lastSnapshot;
    internal JsonObject? Snapshot => _lastSnapshot;
    /// <summary>Showing the last session's data, from this time, until the room's live data arrives.</summary>
    public DateTime? LastSeen { get; private set; }

    internal void ShowLastSeen(JsonObject snapshot, bool locked, DateTime when)
    {
        Locked = locked;
        ApplySnapshot(snapshot);
        LastSeen = when;
        Status = "offline";
        Message = $"From your last session ({(when.Date == DateTime.Today ? when.ToString("t") : when.ToString("g"))})";
        NotifyAll();
    }

    /// <summary>No longer connected: what's here stays, as the last session.</summary>
    internal void GoOffline()
    {
        if (_lastSnapshot == null) Reset();
        else ShowLastSeen(APMultiTracker.LastSeen.WithoutArea(_lastSnapshot), Locked, LastSeen ?? DateTime.Now);
    }

    public IReadOnlyList<RandoList> Randomizers { get; private set; } = Array.Empty<RandoList>();
    private HashSet<string> _discovered = new(), _fresh = new();

    private void ApplyRandomizers(JsonArray? lists)
    {
        static string Str(JsonNode? n) => n?.GetValue<string>() ?? "";
        static IEnumerable<JsonObject> Objects(JsonNode? n) => (n as JsonArray)?.OfType<JsonObject>() ?? Enumerable.Empty<JsonObject>();
        var raw = Objects(lists).Select(l => (Id: Str(l["id"]), l, rows: Objects(l["rows"]).Select(r =>
            (From: Str(r["from"]), Label: Str(r["label"]), Group: Str(r["group"]), State: Str(r["state"]), Left: (int)Json.Long(r["left"]),
             To: ((r["to"] as JsonArray) ?? new JsonArray()).Select(Str).ToList())).ToList())).ToList();
        static string Key(string list, string group, string from, string to) => $"{list}\n{group}\n{from}\n{to}";
        var now = raw.SelectMany(x => x.rows.SelectMany(r => r.To.Select(to => Key(x.Id, r.Group, r.From, to)))).ToHashSet();
        // The newest discovery stays highlighted until the next one. What was found before connecting arrives all at
        // once (into an empty list), so that isn't new.
        var added = now.Where(k => !_discovered.Contains(k)).ToHashSet();
        if (_discovered.Count == 0) _fresh.Clear();
        else if (added.Count > 0) _fresh = added;
        _discovered = now;
        Randomizers = raw.Select(x => new RandoList(x.Id, Str(x.l["name"]), Str(x.l["from"]), Str(x.l["to"]),
            (int)Json.Long(x.l["found"]), (int)Json.Long(x.l["total"]), Str(x.l["note"]),
            x.rows.Select(r => new RandoEntry(r.From, r.Label.Length > 0 ? r.Label : r.From, r.Group, r.To, r.Left, r.State,
                r.To.Where(to => _fresh.Contains(Key(x.Id, r.Group, r.From, to))).ToList())).ToList())).ToList();
    }

    /// <summary>Called when the room's SlotLock state changes; re-applies the last snapshot with or without the lock.</summary>
    public void SetLocked(bool locked)
    {
        if (locked == Locked) return;
        Locked = locked;
        Notify(nameof(Locked));
        if (_lastSnapshot != null)
        {
            var (seen, status, message) = (LastSeen, Status, Message);
            ApplySnapshot(_lastSnapshot);
            if (seen != null) { LastSeen = seen; Status = status; Message = message; }   // still the old data
        }
        else NotifyAll();
    }
    /// <summary>The room auto-releases on goal, so a goaled slot's remaining checks have been sent out.</summary>
    public bool AutoRelease { get; private set; }
    public bool Released => Goal && AutoRelease;
    public IReadOnlyList<CheckItem> Locations { get; private set; } = Array.Empty<CheckItem>();
    public IReadOnlyList<ItemCount> Items { get; private set; } = Array.Empty<ItemCount>();
    public IReadOnlyList<EventItem> Events { get; private set; } = Array.Empty<EventItem>();
    public int HintPoints { get; private set; }
    /// <summary>Points one hint costs this slot (0 = hints are free in this room).</summary>
    public int HintCost { get; private set; }
    public IReadOnlyList<HintInfo> Hints { get; private set; } = Array.Empty<HintInfo>();
    /// <summary>"Where is my item?" choices, fetched when the Hints panel needs them.</summary>
    public IReadOnlyList<HintItem>? HintItems { get; set; }
    /// <summary>Items we're pretending to have (UT's /manually_collect): the logic counts them as received.</summary>
    public IReadOnlyList<string> ManualItems { get; private set; } = Array.Empty<string>();
    public bool HasManual => ManualItems.Count > 0;
    /// <summary>The game's item names, fetched once for the "Pretend you have…" suggestions.</summary>
    public IReadOnlyList<string>? ItemNames { get; set; }
    public IReadOnlyList<string> Errors { get; private set; } = Array.Empty<string>();
    public bool HasData { get; private set; }

    /// <summary>In-logic (then glitched) checks for the all-games overview, kept in place between updates.</summary>
    public ObservableCollection<CheckItem> Overview { get; } = new();
    /// <summary>The overview list as shown: optionally grouped by region.</summary>
    public System.Windows.Data.ListCollectionView OverviewView { get; }

    /// <summary>Re-sort and (un)group the overview after the "Group by region" setting changes.</summary>
    public void ApplyOverviewGrouping()
    {
        using (OverviewView.DeferRefresh())
        {
            OverviewView.GroupDescriptions.Clear();
            OverviewView.GroupDescriptions.Add(new System.Windows.Data.PropertyGroupDescription(
                App.Config.OverviewGroupByRegion ? nameof(CheckItem.GroupKey) : nameof(CheckItem.HereGroup)));
        }
        ListSync.Sync(Overview, SortOverview(Locations));
    }

    private static List<CheckItem> SortOverview(IEnumerable<CheckItem> locs)
    {
        // Uncertain checks (logic unknown) stay visible: they may or may not be reachable
        var shown = locs.Where(l => (l.Status is "in_logic" or "entrance" or "uncertain" || (l.IsGlitched && App.Config.OverviewShowGlitched))
                                    && !(l.Excluded && App.Config.HideExcluded));
        return (App.Config.OverviewGroupByRegion
                ? shown.OrderBy(l => l.Here ? 0 : 1).ThenBy(l => l.GroupKey, NaturalComparer.Instance).ThenBy(l => l.Rank).ThenBy(l => l.Name, NaturalComparer.Instance)
                : shown.OrderBy(l => l.Here ? 0 : 1).ThenBy(l => l.Extra && !l.Here ? 1 : 0).ThenBy(l => l.HasHint ? 0 : 1).ThenBy(l => l.Rank).ThenBy(l => l.Name, NaturalComparer.Instance))
            .ToList();
    }

    public bool IsTracking => Status == "tracking";
    private bool _online;
    /// <summary>In the room, even if its logic couldn't be built.</summary>
    public bool IsOnline => Status is "tracking" or "generating" || (IsError && _online);
    public bool IsBusy => Status is "connecting" or "generating" or "reconnecting";
    public bool IsError => Status == "error";
    public double Progress => Total > 0 ? (double)Checked / Total : 0;
    public string CheckedText => Total > 0 ? $"{Checked}/{Total}" : "–";
    public string PercentText => Total > 0 ? $"{Progress * 100:0}%" : "";
    /// <summary>"BK": nothing in logic and the goal isn't reachable either (so not goaled and not in go mode).</summary>
    public bool IsBK => HasData && ToDo == 0 && !Goal && GoMode != "yes" && !Locked && !IsSlotLock;
    public string InLogicText => IsBK ? "BK" : Locked || IsSlotLock ? "" : HasData ? ToDo.ToString() : "–";
    public Brush InLogicBrush => IsBK ? Brushes2.Danger : Brushes2.InLogic;
    public string InLogicTip => Locked ? $"Locked by SlotLock until “Unlock {SlotName}” arrives"
                              : IsBK ? "BK: nothing in logic right now" : Goal ? "Goal complete"
                              : Entrances > 0 ? $"{InLogic} {(InLogic == 1 ? "check" : "checks")} in logic + {Entrances} new {(Entrances == 1 ? "entrance" : "entrances")}"
                              : "Checks in logic";
    public string ToDoTip => HasManual ? InLogicTip + $" (pretending to have {ManualItems.Count} {(ManualItems.Count == 1 ? "item" : "items")})" : InLogicTip;
    public bool IsDone => HasData && Total > 0 && Checked >= Total;
    public bool IsGoMode => GoMode == "yes";
    /// <summary>Show the go mode pill: the goal can be reached now (in logic, or with glitches), like UT's "Go mode"
    /// header. Once the goal is done the same pill says GOALED.</summary>
    public bool HasGoMode => HasData && (Goal || Locked || IsSlotLock || GoMode is "yes" or "glitched");
    public bool IsGoGlitched => !Goal && !Locked && !IsSlotLock && GoMode == "glitched";
    /// <summary>The pill is grey (not green) for LOCKED and for a SlotLock player's summary.</summary>
    public bool IsGreyPill => (Locked || IsSlotLock) && !Goal;
    public string GoModeText => Goal ? "GOALED" : Locked ? "LOCKED" : IsSlotLock ? SlotLockSummary
                              : GoMode switch { "yes" => "GO MODE", "glitched" => "GO MODE (GLITCHED)", _ => "" };
    public string GoModeShort => Goal ? "GOALED" : Locked ? "LOCKED" : IsSlotLock ? SlotLockSummary : "GO MODE";
    public string SlotLockSummary => $"{SlotLockUnlocked.Count}/{SlotLockUnlocked.Count + SlotLockLocked.Count} UNLOCKED";
    public string GoModeTip => Locked && !Goal ? $"Locked by SlotLock: none of this game's checks are in logic until “Unlock {SlotName}” arrives"
                             : IsSlotLock ? (SlotLockLocked.Count == 0 ? "Every game it locks is unlocked"
                                             : "Still locked: " + string.Join(", ", SlotLockLocked))
                             : Released ? "Goal complete. This room releases on goal, so the remaining checks were sent out"
                             : Goal ? "Goal complete. This room doesn't release on goal: the remaining checks stay until the host releases them"
                             : GoMode == "glitched" ? "Your goal can be reached, but only with glitches"
                             : "Everything needed to finish this game is in logic";

    public string StatusText => Status switch
    {
        "tracking" => Locked ? "Locked by SlotLock" : IsSlotLock ? SlotLockSummary : Released ? "Goaled" : IsDone ? "All checks done" : $"{InLogic} in logic",
        "connecting" => "Connecting…",
        "generating" => "Building logic…",
        "reconnecting" => "Reconnecting…",
        "error" => "Error",
        "offline" => LastSeen != null ? "Last session" : "Not connected",
        _ => Status,
    };

    public string StatusDetail => !string.IsNullOrEmpty(Message) ? Message : StatusText;

    public Brush StatusBrush => Status switch
    {
        "tracking" => Brushes2.InLogic,
        "error" => Brushes2.Danger,
        "offline" => Brushes2.OutLogic,
        _ => Brushes2.Glitched,
    };

    private string? _artUrl;
    public string? ArtUrl { get => _artUrl; private set => Set(ref _artUrl, value); }

    public async void LoadArt()
    {
        if (string.IsNullOrEmpty(Game)) { ArtUrl = null; return; }
        ArtUrl = BoxArt.Known(Game);
        if (ArtUrl == null) ArtUrl = await BoxArt.ResolveAsync(Game);
    }

    public void ApplyStatus(JsonObject m)
    {
        string game = m["game"]?.GetValue<string>() ?? "";
        if (game.Length > 0) Game = game;
        _online = m["online"]?.GetValue<bool>() ?? false;
        Status = m["status"]?.GetValue<string>() ?? Status;
        Message = m["message"]?.GetValue<string>() ?? "";
    }

    public void ApplySnapshot(JsonObject m)
    {
        _lastSnapshot = m;
        LastSeen = null;
        ApplyStatus(m);
        if (m["slotlock"] is JsonObject lockInfo)
        {
            IsSlotLock = true;
            SlotLockLocked = (lockInfo["locked"] as JsonArray)?.Select(n => n?.GetValue<string>() ?? "").Where(n => n.Length > 0).ToList() ?? new List<string>();
            SlotLockUnlocked = (lockInfo["unlocked"] as JsonArray)?.Select(n => n?.GetValue<string>() ?? "").Where(n => n.Length > 0).ToList() ?? new List<string>();
        }
        SlotNumber = (int)Json.Long(m["slot"]);
        Checked = (int)Json.Long(m["checked"]);
        Total = (int)Json.Long(m["total"]);
        InLogic = (int)Json.Long(m["in_logic"]);
        Glitched = (int)Json.Long(m["glitched"]);
        Hinted = (int)Json.Long(m["hinted"]);
        Hidden = (int)Json.Long(m["ignored"]);
        GoMode = m["go_mode"]?.GetValue<string>() ?? "no";
        Goal = m["goal"]?.GetValue<bool>() ?? false;
        HintPoints = (int)Json.Long(m["hint_points"]);
        HintCost = (int)Json.Long(m["hint_cost"]);
        Hints = (m["hints"] as JsonArray)?.OfType<JsonObject>().Select(o => new HintInfo(
                    o["item"]?.GetValue<string>() ?? "?", o["location"]?.GetValue<string>() ?? "?",
                    o["receiver"]?.GetValue<string>() ?? "", o["finder"]?.GetValue<string>() ?? "",
                    o["entrance"]?.GetValue<string>() ?? "", o["found"]?.GetValue<bool>() ?? false,
                    (int)Json.Long(o["status"]), o["mine"]?.GetValue<bool>() ?? false,
                    o["in_my_world"]?.GetValue<bool>() ?? false, o["prog"]?.GetValue<bool>() ?? false))
                .OrderBy(h => h.Found).ThenBy(h => h.Item, NaturalComparer.Instance).ToList()
                ?? new List<HintInfo>();
        ApplyRandomizers(m["randomizers"] as JsonArray);
        ManualItems = (m["manual_items"] as JsonArray)?.Select(n => n?.GetValue<string>() ?? "").Where(n => n.Length > 0).ToList()
                      ?? new List<string>();
        AutoRelease = m["auto_release"]?.GetValue<bool>() ?? false;
        Warning = m["warning"]?.GetValue<string>() ?? "";
        // Where the player is right now (games whose client reports it), and which checks are there
        var area = m["area"] as JsonObject;
        AreaName = area?["name"]?.GetValue<string>() ?? "";
        AreaState = area == null ? "" : area["state"]?.GetValue<string>() ?? (AreaName.Length > 0 ? "ok" : "waiting");
        AreaDetail = area?["detail"]?.GetValue<string>() ?? "";
        var here = (area?["locations"] as JsonArray)?.Select(n => Json.Long(n)).ToHashSet() ?? new HashSet<long>();

        string uncertainNote = m["uncertain_note"]?.GetValue<string>() ?? "";
        var locs = new List<CheckItem>();
        if (m["locations"] is JsonArray arr)
            foreach (var n in arr)
            {
                if (n is not JsonObject o) continue;
                locs.Add(new CheckItem(
                    Json.Long(o["id"]),
                    o["name"]?.GetValue<string>() ?? "?",
                    o["region"]?.GetValue<string>() ?? "",
                    o["status"]?.GetValue<string>() ?? "out_of_logic",
                    o["excluded"]?.GetValue<bool>() ?? false,
                    o["hint"]?.GetValue<string>(),
                    o["key"]?.GetValue<string>())
                {
                    Extra = o["extra"]?.GetValue<bool>() ?? false,
                    Note = o["note"]?.GetValue<string>() ?? (uncertainNote.Length > 0 ? uncertainNote : null),
                });
            }
        if (Released)
        {
            // Goaled in a room that auto-releases: whatever is left was sent to the other games.
            locs.Clear();
            Checked = Total;
            InLogic = Glitched = Hinted = Hidden = 0;
            Entrances = 0;
        }
        if (m["entrances"] is JsonArray ents)
            foreach (var n in ents)
                if (n is JsonObject o && o["name"]?.GetValue<string>() is string name)
                {
                    string region = o["region"]?.GetValue<string>() ?? "";
                    string leadsTo = o["leads_to"]?.GetValue<string>() ?? "";
                    // Negative ids keep them apart from locations; explain / path look at the room the entrance is in.
                    locs.Add(new CheckItem(-1 - (name.GetHashCode() & 0x3FFFFFFF), name, region, "entrance", false, null, region)
                    {
                        Note = leadsTo.Length > 0 ? "leads to " + leadsTo : null,
                    });
                }
        if (Locked)
        {
            // Locked by SlotLock: nothing is reachable yet, whatever the game's own logic says.
            locs = locs.Where(l => !l.IsEntrance)
                       .Select(l => l.IsInLogic || l.IsGlitched || l.IsUncertain ? l with { Status = "out_of_logic" } : l).ToList();
            GoMode = "no";
        }
        if (!HasArea) here.Clear();
        if (here.Count > 0) locs = locs.Select(l => here.Contains(l.Id) ? l with { HereArea = AreaName } : l).ToList();
        HereCount = locs.Count(l => l.Here && !l.IsHidden && !l.IsEntrance);
        HereInLogic = locs.Count(l => l.Here && l.IsInLogic && !l.Excluded);
        HereGlitched = locs.Count(l => l.Here && l.IsGlitched && !l.Excluded);
        Entrances = locs.Count(l => l.IsEntrance);
        // Excluded checks are ones you've chosen not to care about: they don't count toward in logic / glitched.
        InLogic = locs.Count(l => l.IsInLogic && !l.Excluded);
        Glitched = locs.Count(l => l.IsGlitched && !l.Excluded);
        Locations = locs;

        var items = new List<ItemCount>();
        if (m["items"] is JsonArray its)
            foreach (var n in its)
                if (n is JsonObject o)
                    items.Add(new ItemCount(o["name"]?.GetValue<string>() ?? "?", (int)Json.Long(o["count"], 1), o["prog"]?.GetValue<bool>() ?? false,
                                            (int)Json.Long(o["last"], -1)));
        Items = items.OrderByDescending(i => i.Progression).ThenBy(i => i.Name, NaturalComparer.Instance).ToList();
        Events = (m["events"] as JsonArray)?.OfType<JsonObject>()
                     .Select(o => new EventItem(o["name"]?.GetValue<string>() ?? "?", o["location"]?.GetValue<string>() ?? ""))
                     .OrderBy(e => e.Name, NaturalComparer.Instance).ToList()
                 ?? new List<EventItem>();

        Errors = (m["errors"] as JsonArray)?.Select(e => e?.GetValue<string>() ?? "").Where(e => e.Length > 0).ToList()
                 ?? new List<string>();
        HasData = true;

        ListSync.Sync(Overview, SortOverview(locs));
        NotifyAll();
    }

    public void Reset()
    {
        Status = "offline";
        Message = "";
        HasData = false;
        _lastSnapshot = null;
        LastSeen = null;
        Locations = Array.Empty<CheckItem>();
        Items = Array.Empty<ItemCount>();
        Events = Array.Empty<EventItem>();
        Overview.Clear();
        NotifyAll();
    }

    private void NotifyStatus()
    {
        Notify(nameof(StatusText)); Notify(nameof(StatusDetail)); Notify(nameof(StatusBrush));
        Notify(nameof(IsTracking)); Notify(nameof(IsBusy)); Notify(nameof(IsError));
    }

    private void NotifyAll() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));

    public event PropertyChangedEventHandler? PropertyChanged;
    private void Notify(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    private bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        Notify(name!);
        return true;
    }
}

/// <summary>One coloured piece of a feed message.</summary>
public sealed record FeedSegment(string Text, string Color);

/// <summary>A server message (item sent, hint, chat, join…), like a line in the Text Client.</summary>
public sealed record FeedMessage(string Kind, DateTime Time, IReadOnlyList<FeedSegment> Segments, IReadOnlyList<int> Players)
{
    /// <summary>The same for the same thing happening, so it's only listed once (null: nothing to recognise it by).</summary>
    public string? Key { get; init; }
    /// <summary>Happened while the tracker wasn't connected: some time between MissedFrom (null: the start) and Time.</summary>
    public bool Missed { get; init; }
    public DateTime? MissedFrom { get; init; }

    public string Text => string.Concat(Segments.Select(s => s.Text));
    public string TimeText => Missed ? "~" : Time.ToString("HH:mm");
    public string TimeTip => !Missed ? Time.ToString("F") : MissedFrom is { } from ? $"Some time between {from:g} and {Time:g}" : $"Some time before {Time:g}";
    public bool IsItem => Kind is "ItemSend" or "ItemCheat";
    public bool IsHint => Kind == "Hint";
    public bool IsChat => Kind is "Chat" or "ServerChat";
}

/// <summary>A multiworld the engine is connected to (or the last session of one that isn't): its slots and its message feed.</summary>
public sealed class LiveWorld
{
    public Multiworld World { get; }
    public List<SlotView> Slots { get; } = new();
    public FeedLog Log { get; }
    public IReadOnlyList<FeedMessage> Feed => Log.Messages;
    /// <summary>When the first of its slots connected to the room; null while none is.</summary>
    public DateTime? ConnectedAt { get; set; }
    /// <summary>What was missed before ConnectedAt has been added to the feed (or can't be).</summary>
    public bool CaughtUp { get; set; }
    public LiveWorld(Multiworld world, Action<LiveWorld> feedLoaded)
    {
        World = world;
        Log = new FeedLog(world.Id, () => feedLoaded(this));
    }

    /// <summary>Each SlotLock player's still-locked slot names (a room can have more than one SlotLock player).</summary>
    public Dictionary<string, HashSet<string>> Locks { get; } = new();
    public bool IsLocked(string slotName) => Locks.Values.Any(l => l.Contains(slotName));

    /// <summary>The room says every player has reached their goal.</summary>
    public bool AllGoaled { get; set; }
    public bool Finishing { get; set; }

    public int InLogic => Slots.Sum(s => s.ToDo);
    public bool HasData => Slots.Any(s => s.HasData);
}

/// <summary>
/// Keeps every connected multiworld tracking in the background and exposes the active one (shown in the UI).
/// Switching multiworlds is instant because nothing is torn down.
/// </summary>
public sealed class TrackerStore
{
    private readonly EngineHost _engine;
    private readonly Dictionary<string, LiveWorld> _live = new();

    /// <summary>The active multiworld's slots (what the Tracker page and sidebar show).</summary>
    public ObservableCollection<SlotView> Slots { get; } = new();
    public Multiworld? Active { get; private set; }
    public LiveWorld? ActiveLive => Active == null ? null : _live.GetValueOrDefault(Active.Id) ?? _viewed;
    /// <summary>The active multiworld when it isn't connected: shown as it was in its last session.</summary>
    private LiveWorld? _viewed;
    public bool IsViewing => Active != null && !IsConnected(Active);
    public IReadOnlyCollection<LiveWorld> Live => _live.Values;
    public bool IsConnected(Multiworld mw) => _live.ContainsKey(mw.Id);

    /// <summary>Slot data changed. The argument is the slot, or null when the whole list changed.</summary>
    public event Action<SlotView?>? Changed;
    public event Action? FocusChanged;
    /// <summary>A multiworld was connected, disconnected or activated.</summary>
    public event Action? WorldsChanged;
    /// <summary>A feed message arrived for the given multiworld.</summary>
    public event Action<LiveWorld, FeedMessage>? FeedAdded;
    /// <summary>The saved feed was loaded, or what was missed was added to it.</summary>
    public event Action<LiveWorld>? FeedMerged;
    private readonly System.Windows.Threading.DispatcherTimer _feedSave = new() { Interval = TimeSpan.FromSeconds(3) };

    public TrackerStore(EngineHost engine)
    {
        _engine = engine;
        engine.Client.Message += OnMessage;
        engine.Connected += () => _ = TrackAllAsync();
        _feedSave.Tick += (_, _) => { foreach (var w in _live.Values) w.Log.Flush(); };
        _feedSave.Start();
        BoxArt.Changed += game =>
        {
            foreach (var w in _live.Values)
                foreach (var s in w.Slots)
                    if (string.Equals(s.Game, game, StringComparison.OrdinalIgnoreCase)) s.LoadArt();
        };
    }

    /// <summary>On startup: reconnect the multiworlds that were connected last time (but not finished ones) and show the
    /// active one. The engine is started separately, if there's anything to connect.</summary>
    public void Restore()
    {
        foreach (var id in App.Config.ConnectedMultiworldIds.ToList())
            if (App.Config.Multiworlds.FirstOrDefault(m => m.Id == id) is { Finished: false } mw) Connect(mw, starting: true);
        SaveConnected();
        View(App.Config.Multiworlds.FirstOrDefault(m => m.Id == App.Config.ActiveMultiworldId));
    }

    public SlotView? Find(string? id)
    {
        if (id == null) return null;
        foreach (var w in _live.Values)
            foreach (var s in w.Slots)
                if (s.Ref.Id == id) return s;
        return null;
    }

    // ------------------------------------------------------------------ focus (per multiworld)

    /// <summary>The game shown on its own, or null for the all-games overview.</summary>
    public SlotView? Focused =>
        Active != null && App.Config.FocusByWorld.TryGetValue(Active.Id, out var id) ? Slots.FirstOrDefault(s => s.Ref.Id == id) : null;

    public void SetFocus(SlotView? slot)
    {
        if (Active == null || Focused == slot) return;
        if (slot == null) App.Config.FocusByWorld.Remove(Active.Id);
        else App.Config.FocusByWorld[Active.Id] = slot.Ref.Id;
        App.SaveConfig();
        FocusChanged?.Invoke();
    }

    /// <summary>Step through overview → game 1 → game 2 … (wrapping).</summary>
    /// <summary>Games in the order the cards and columns show them: unlocked first, then the user's drag order.</summary>
    public List<SlotView> DisplayOrder => Slots.OrderBy(s => s.Locked).ThenBy(s => s.ColumnRank).ToList();

    public void CycleFocus(int delta)
    {
        var order = DisplayOrder;
        int n = order.Count + 1;
        int cur = Focused == null ? 0 : order.IndexOf(Focused) + 1;
        int next = ((cur + delta) % n + n) % n;
        SetFocus(next == 0 ? null : order[next - 1]);
    }

    // ------------------------------------------------------------------ multiworlds

    /// <summary>Show this multiworld (connecting it first if needed). Others stay connected.</summary>
    public void Activate(Multiworld? mw)
    {
        if (mw != null && !_live.ContainsKey(mw.Id)) Connect(mw);
        Show(mw);
    }

    /// <summary>Show this multiworld without connecting it: live if it's connected, else its last session.</summary>
    public void View(Multiworld? mw)
    {
        if (mw != null && !_live.ContainsKey(mw.Id))
        {
            _viewed = NewWorld(mw);
            BuildSlots(_viewed);
            APMultiTracker.LastSeen.Restore(_viewed);
        }
        Show(mw);
    }

    private void Show(Multiworld? mw)
    {
        if (mw == null || _live.ContainsKey(mw.Id)) _viewed = null;
        Active = mw;
        App.Config.ActiveMultiworldId = mw?.Id;
        App.SaveConfig();
        Slots.Clear();
        if (ActiveLive is { } shown) foreach (var s in shown.Slots) Slots.Add(s);
        Changed?.Invoke(null);
        FocusChanged?.Invoke();
        WorldsChanged?.Invoke();
    }

    private LiveWorld NewWorld(Multiworld mw) => new(mw, w => FeedMerged?.Invoke(w));

    /// <summary>Saves every feed, and that nothing after now is in it.</summary>
    public void CloseFeeds()
    {
        foreach (var live in _live.Values) SetOffline(live);
    }

    private static void SetOffline(LiveWorld live)
    {
        if (live.ConnectedAt == null) { live.Log.Flush(); return; }
        live.ConnectedAt = null;
        live.CaughtUp = false;
        live.Log.Stop(DateTime.Now);
    }

    private void UpdateOnline(LiveWorld live)
    {
        if (!live.Slots.Any(s => s.IsOnline)) { if (live.ConnectedAt != null) SetOffline(live); }
        else if (live.ConnectedAt == null)
        {
            live.ConnectedAt = DateTime.Now;
            _ = CatchUpAsync(live, live.ConnectedAt.Value);
        }
    }

    /// <summary>Adds what happened in the room since its feed was last live.</summary>
    private async System.Threading.Tasks.Task CatchUpAsync(LiveWorld live, DateTime connected)
    {
        bool Current() => live.ConnectedAt == connected && _live.GetValueOrDefault(live.World.Id) == live;
        try
        {
            await live.Log.Loaded;
            var from = live.Log.Until;
            for (int i = 0; i < 60 && Current() && !live.Slots.All(s => s.IsError || (s.IsTracking && s.LastSeen == null)); i++)
                await System.Threading.Tasks.Task.Delay(250);   // each slot knows about its own items
            if (!Current()) return;
            await AddMissedAsync(live, from, connected, Current);
            if (!Current()) return;
            live.CaughtUp = true;
            _ = FinishWhenReadyAsync(live);
            if (live.World.RoomLink.Length == 0) return;
            // The website is a minute or two behind the room
            await System.Threading.Tasks.Task.Delay(TimeSpan.FromMinutes(2.5));
            if (Current()) await AddMissedAsync(live, from, connected, Current);
        }
        catch (Exception ex)
        {
            Log.Error("feed", $"{live.World.Name}: couldn't add what was missed", ex);
            if (Current()) { live.CaughtUp = true; _ = FinishWhenReadyAsync(live); }
        }
    }

    private async System.Threading.Tasks.Task AddMissedAsync(LiveWorld live, DateTime? from, DateTime until, Func<bool> current)
    {
        if (!_engine.Client.IsConnected) return;
        string room = live.World.Id;
        var website = live.World.RoomLink.Length == 0 ? null : await RoomLink.GetEventsAsync(live.World.RoomLink, live.Slots.Select(s => s.SlotName));
        var own = await _engine.Client.RequestAsync(new JsonObject { ["cmd"] = "room_events", ["room"] = room }, TimeSpan.FromSeconds(60));
        if (own?["seed"]?.GetValue<string>() is not { Length: > 0 } seed) return;

        // The website knows about every player, the room itself is up to date about this multiworld's slots
        List<JsonNode> Missing(string list, IEnumerable<JsonNode>? known, Func<JsonNode, string> key) =>
            (known ?? Enumerable.Empty<JsonNode>()).Concat((own[list] as JsonArray ?? new JsonArray()).OfType<JsonNode>())
            .DistinctBy(key).Where(n => !live.Log.Has(key(n))).ToList();
        var hints = Missing("hints", null, h => $"h/{seed}/{h[1]}/{h[2]}");   // others' hints aren't announced to you either
        var items = Missing("items", website?.Items, i => $"i/{seed}/{i[3]}/{i[2]}");
        var goals = Missing("goals", website?.Goals.Select(g => (JsonNode)g), g => $"g/{seed}/{g}");

        var missed = new List<FeedMessage>();
        foreach (var (list, nodes) in new[] { ("hints", hints), ("items", items), ("goals", goals) })
            foreach (var part in nodes.Chunk(2000))
            {
                var reply = await _engine.Client.RequestAsync(new JsonObject
                {
                    ["cmd"] = "render_events", ["room"] = room, [list] = new JsonArray(part.Select(n => n.DeepClone()).ToArray()),
                }, TimeSpan.FromSeconds(60));
                foreach (var m in (reply?["messages"] as JsonArray ?? new JsonArray()).OfType<JsonObject>())
                    missed.Add(ParseFeed(m, until) with { Missed = true, MissedFrom = from });
            }
        if (!current()) return;
        int added = live.Log.Merge(missed);
        Log.Info("feed", $"{live.World.Name}: added {added} missed events ({(website == null ? "tracked slots only" : "every player")})");
        if (added > 0) FeedMerged?.Invoke(live);
    }

    /// <summary>Start tracking a multiworld in the background.</summary>
    public void Connect(Multiworld mw, bool starting = false)
    {
        if (_live.ContainsKey(mw.Id)) return;
        LiveWorld live;
        if (_viewed?.World.Id == mw.Id) live = _viewed;
        else
        {
            live = NewWorld(mw);
            BuildSlots(live);
            APMultiTracker.LastSeen.Restore(live);
        }
        _live[mw.Id] = live;
        if (!starting)
        {
            SaveConnected();
            _engine.StartIfStopped();
        }
        WorldsChanged?.Invoke();
        _ = TrackWorldAsync(live);
    }

    /// <summary>Stop tracking a multiworld. If it was showing, its last session stays on screen (unless it's being deleted).</summary>
    public void Disconnect(Multiworld mw, bool deleting = false)
    {
        if (!_live.Remove(mw.Id, out var live))
        {
            if (deleting) FeedLog.Delete(mw.Id);
            if (deleting && Active?.Id == mw.Id) Show(null);
            return;
        }
        SetOffline(live);
        if (deleting) FeedLog.Delete(mw.Id);
        else APMultiTracker.LastSeen.Save(new[] { live });
        SaveConnected();
        foreach (var s in live.Slots) _ = _engine.Client.UntrackAsync(s.Ref.Id);
        _ = _engine.Client.ClearFeedAsync(mw.Id);
        if (Active?.Id != mw.Id) { WorldsChanged?.Invoke(); return; }
        if (!deleting)
        {
            foreach (var s in live.Slots) s.GoOffline();
            live.Locks.Clear();
            live.AllGoaled = false;
            _viewed = live;
        }
        Show(deleting ? null : mw);
    }

    /// <summary>Once every player in the room has reached their goal and every game here shows how it ended, there's
    /// nothing left to track: save that and leave the room. Connecting it again keeps it connected until the app closes.</summary>
    private async System.Threading.Tasks.Task FinishWhenReadyAsync(LiveWorld live)
    {
        bool Ready() => live.AllGoaled && (live.CaughtUp || !_engine.Client.IsConnected) && !live.World.Finished && _live.GetValueOrDefault(live.World.Id) == live
                        && live.Slots.All(s => s.IsError || (s.IsTracking && s.HasData && s.LastSeen == null));
        if (live.Finishing || !Ready()) return;
        live.Finishing = true;
        await System.Threading.Tasks.Task.Delay(FinishDelay);   // the last goal may still release items
        live.Finishing = false;
        if (!Ready()) return;
        Log.Info("tracker", $"{live.World.Name}: everyone has reached their goal, disconnecting");
        Notice(live.World, "Everyone has reached their goal, so this multiworld was disconnected.");
        live.World.Finished = true;
        Disconnect(live.World);
    }
    internal static TimeSpan FinishDelay = TimeSpan.FromSeconds(5);

    /// <summary>Re-apply after a multiworld was edited (server, slots, folder…), keeping slots that didn't change.</summary>
    public void Reload(Multiworld mw)
    {
        if (!_live.TryGetValue(mw.Id, out var live))
        {
            if (Active?.Id == mw.Id) View(mw);
            return;
        }
        var old = live.Slots.ToList();
        BuildSlots(live, old);
        foreach (var o in old)
            if (!live.Slots.Contains(o)) _ = _engine.Client.UntrackAsync(o.Ref.Id);
        if (Active?.Id == mw.Id) Activate(mw);
        _ = TrackWorldAsync(live);
    }

    private static void BuildSlots(LiveWorld live, List<SlotView>? reuse = null)
    {
        live.Slots.Clear();
        int i = 0;
        foreach (var r in live.World.Slots.Where(s => !string.IsNullOrWhiteSpace(s.Name)))
        {
            var v = reuse?.FirstOrDefault(o => o.Ref.Id == r.Id && o.Ref.Name == r.Name);
            if (v == null) { v = new SlotView(r); v.LoadArt(); }
            v.Index = i++;
            live.Slots.Add(v);
        }
    }

    private void SaveConnected()
    {
        App.Config.ConnectedMultiworldIds = _live.Keys.ToList();
        App.SaveConfig();
    }

    private async System.Threading.Tasks.Task TrackAllAsync()
    {
        foreach (var live in _live.Values.ToList()) await TrackWorldAsync(live);
    }

    private async System.Threading.Tasks.Task TrackWorldAsync(LiveWorld live)
    {
        if (!_engine.Client.IsConnected) return;
        foreach (var s in live.Slots.ToList())
        {
            if (s.Status == "offline") s.Status = "connecting";
            await _engine.Client.TrackAsync(s.Ref.Id, live.World, s.Ref);
        }
    }

    // ------------------------------------------------------------------ engine commands

    public System.Threading.Tasks.Task RefreshAsync(SlotView? slot)
    {
        if (slot != null) return _engine.Client.RefreshAsync(slot.Ref.Id);
        return System.Threading.Tasks.Task.WhenAll(Slots.Select(s => _engine.Client.RefreshAsync(s.Ref.Id)));
    }

    public async System.Threading.Tasks.Task<IReadOnlyList<HintItem>> HintItemsAsync(SlotView slot, bool refresh = false)
    {
        if (!refresh && slot.HintItems is { Count: > 0 } cached) return cached;
        return slot.HintItems = await _engine.Client.HintItemsAsync(slot.Ref.Id);
    }

    public System.Threading.Tasks.Task<(IReadOnlyList<IReadOnlyList<FeedSegment>> Lines, string? Error)> BuyHintAsync(
        SlotView slot, string kind, string name) => _engine.Client.BuyHintAsync(slot.Ref.Id, kind, name);

    public System.Threading.Tasks.Task<string?> SetManualAsync(SlotView slot, IEnumerable<string> items) =>
        _engine.Client.SetManualAsync(slot.Ref.Id, items);

    public async System.Threading.Tasks.Task<IReadOnlyList<string>> ItemNamesAsync(SlotView slot) =>
        slot.ItemNames is { Count: > 0 } cached ? cached : slot.ItemNames = await _engine.Client.ItemNamesAsync(slot.Ref.Id);

    public System.Threading.Tasks.Task SetHiddenAsync(SlotView slot, IEnumerable<long> ids, bool hidden) =>
        _engine.Client.SetIgnoredAsync(slot.Ref.Id, ids.ToArray(), hidden);

    // ------------------------------------------------------------------ SlotLock

    internal void ApplyLocks(JsonObject m)
    {
        string? room = m["room"]?.GetValue<string>();
        string slotlock = m["slotlock"]?.GetValue<string>() ?? "";
        if (room == null || !_live.TryGetValue(room, out var live)) return;
        bool firstReport = !live.Locks.ContainsKey(slotlock);
        live.Locks[slotlock] = new HashSet<string>(
            (m["locked"] as JsonArray)?.Select(n => n?.GetValue<string>() ?? "").Where(n => n.Length > 0) ?? Enumerable.Empty<string>(),
            StringComparer.OrdinalIgnoreCase);   // the slot name typed into the app may differ in case
        foreach (var slot in live.Slots)
        {
            bool was = slot.Locked;
            slot.SetLocked(live.IsLocked(slot.SlotName));
            if (was && !slot.Locked && !firstReport)
                AddFeed(room, new JsonObject
                {
                    ["kind"] = "Text",
                    ["time"] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0,
                    ["segments"] = new JsonArray(
                        new JsonObject { ["text"] = $"{slot.SlotName} ({slot.Title}) is " },
                        new JsonObject { ["text"] = "UNLOCKED", ["color"] = "green" },
                        new JsonObject { ["text"] = "!" }),
                    ["players"] = new JsonArray(),
                });
        }
        Changed?.Invoke(null);
    }

    // ------------------------------------------------------------------ engine messages

    private void OnMessage(JsonObject m)
    {
        string type = m["type"]?.GetValue<string>() ?? "";
        if (type == "error") { Log.Warn("engine", m["message"]?.GetValue<string>() ?? ""); return; }
        if (type == "feed") { AddFeed(m["room"]?.GetValue<string>(), m); return; }
        if (type == "locks") { ApplyLocks(m); return; }
        if (type == "room_done") { ApplyRoomDone(m); return; }
        if (type == "feed_backlog")
        {
            string? room = m["room"]?.GetValue<string>();
            if (room != null && _live.TryGetValue(room, out var lw) && m["messages"] is JsonArray arr)
            {
                var last = lw.Feed.LastOrDefault(f => !f.Missed)?.Time ?? DateTime.MinValue;
                foreach (var item in arr.OfType<JsonObject>().Where(i => ParseFeed(i).Time > last).ToList()) AddFeed(room, item);
            }
            return;
        }

        var slot = Find(m["id"]?.GetValue<string>());
        if (slot == null)
        {
            // Left over from a multiworld that's no longer connected.
            if (type is "slot" or "status" && m["id"]?.GetValue<string>() is string stale && _engine.Client.IsConnected)
                _ = _engine.Client.UntrackAsync(stale);
            return;
        }
        if (type == "slot")
        {
            // Say so (feed, notification) when a game goes into real go mode: not when it already was at startup,
            // and not when it's only thanks to pretend items.
            bool hadData = slot.HasData && slot.LastSeen == null, wasGo = slot.GoMode == "yes";
            slot.ApplySnapshot(m);
            if (hadData && !wasGo && slot.GoMode == "yes" && !slot.HasManual && !slot.Goal
                && _live.Values.FirstOrDefault(l => l.Slots.Contains(slot)) is { } live)
            {
                Notifier.GoMode(slot, live);
                AddFeed(live.World.Id, new JsonObject
                {
                    ["kind"] = "Text",
                    ["time"] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0,
                    ["segments"] = new JsonArray(
                        new JsonObject { ["text"] = $"{slot.SlotName} ({slot.Title}) has entered " },
                        new JsonObject { ["text"] = "GO MODE", ["color"] = "green" },
                        new JsonObject { ["text"] = "!" }),
                    ["players"] = new JsonArray(),
                });
            }
        }
        else if (type == "status") slot.ApplyStatus(m);
        else if (type == "removed") slot.Reset();
        else return;

        if (slot.Game.Length > 0 && slot.Ref.Game != slot.Game)
        {
            slot.Ref.Game = slot.Game;   // remembered for next time (art + names before connecting)
            App.SaveConfig();
        }
        Changed?.Invoke(slot);
        if (_live.Values.FirstOrDefault(l => l.Slots.Contains(slot)) is { } world) UpdateOnline(world);
        if (_live.Values.FirstOrDefault(l => l.AllGoaled && l.Slots.Contains(slot)) is { } done) _ = FinishWhenReadyAsync(done);
    }

    internal void ApplyRoomDone(JsonObject m)
    {
        if (m["room"]?.GetValue<string>() is not string room || !_live.TryGetValue(room, out var live)) return;
        live.AllGoaled = m["done"]?.GetValue<bool>() ?? false;
        if (live.AllGoaled) _ = FinishWhenReadyAsync(live);
        else if (live.World.Finished)   // another game at the same address
        {
            live.World.Finished = false;
            App.SaveConfig();
        }
    }

    internal void AddFeed(string? room, JsonObject m)
    {
        if (room == null || !_live.TryGetValue(room, out var live)) return;
        var msg = ParseFeed(m);
        if (!live.Log.Add(msg, out bool replaced)) return;
        if (replaced) FeedMerged?.Invoke(live);
        else FeedAdded?.Invoke(live, msg);
    }

    private static FeedMessage ParseFeed(JsonObject m, DateTime? time = null)
    {
        var segs = (m["segments"] as JsonArray ?? new JsonArray()).OfType<JsonObject>()
            .Select(x => new FeedSegment(x["text"]?.GetValue<string>() ?? "", x["color"]?.GetValue<string>() ?? ""))
            .ToList();
        var players = (m["players"] as JsonArray ?? new JsonArray()).Select(x => (int)Json.Long(x)).ToList();
        double t = m["time"] is JsonValue tv && tv.TryGetValue(out double d) ? d : DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        return new FeedMessage(m["kind"]?.GetValue<string>() ?? "Text",
            time ?? DateTimeOffset.FromUnixTimeMilliseconds((long)(t * 1000)).LocalDateTime, segs, players) { Key = m["key"]?.GetValue<string>() };
    }

    public void RaiseChanged(SlotView? slot) => Changed?.Invoke(slot);

    /// <summary>A message from the app itself in a multiworld's feed (e.g. "the room moved").</summary>
    public void Notice(Multiworld mw, string text) => AddFeed(mw.Id, new JsonObject
    {
        ["kind"] = "Text",
        ["time"] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0,
        ["segments"] = new JsonArray(new JsonObject { ["text"] = text, ["color"] = "blue" }),
        ["players"] = new JsonArray(),
    });

    /// <summary>Re-sorts every game's lists after a display setting changed (e.g. Hide excluded checks).</summary>
    public void RefreshViews()
    {
        foreach (var w in _live.Values)
            foreach (var s in w.Slots)
                s.ApplyOverviewGrouping();
        Changed?.Invoke(null);
    }

    /// <summary>When the engine goes away, every slot is offline until it's back.</summary>
    public void MarkAllOffline()
    {
        foreach (var w in _live.Values)
            foreach (var s in w.Slots)
                if (s.Status != "offline") { s.Status = "offline"; s.Message = ""; }
        foreach (var w in _live.Values) UpdateOnline(w);
        Changed?.Invoke(null);
    }
}

/// <summary>Patches an ObservableCollection into the target order with the fewest changes, so lists keep their scroll.</summary>
public static class ListSync
{
    public static void Sync<T>(ObservableCollection<T> target, IList<T> source)
    {
        var wanted = new HashSet<T>(source);
        for (int i = target.Count - 1; i >= 0; i--)
            if (!wanted.Contains(target[i])) target.RemoveAt(i);
        for (int i = 0; i < source.Count; i++)
        {
            if (i < target.Count && EqualityComparer<T>.Default.Equals(target[i], source[i])) continue;
            int at = -1;
            for (int j = i + 1; j < target.Count; j++)
                if (EqualityComparer<T>.Default.Equals(target[j], source[i])) { at = j; break; }
            if (at >= 0) target.Move(at, i);
            else target.Insert(i, source[i]);
        }
        while (target.Count > source.Count) target.RemoveAt(target.Count - 1);
    }
}

/// <summary>"Check 2" before "Check 10", like Explorer.</summary>
public sealed class NaturalComparer : IComparer<string>
{
    public static readonly NaturalComparer Instance = new();
    [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)]
    private static extern int StrCmpLogicalW(string a, string b);
    public int Compare(string? x, string? y) => StrCmpLogicalW(x ?? "", y ?? "");
}
