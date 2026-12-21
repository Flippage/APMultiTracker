using System;
using System.Collections.Generic;

namespace APMultiTracker;

public sealed class AppConfig
{
    /// <summary>Archipelago install folder (contains ArchipelagoLauncher.exe). Empty = auto-detect.</summary>
    public string ArchipelagoDir { get; set; } = "";
    public int EnginePort { get; set; } = 38291;

    public List<Multiworld> Multiworlds { get; set; } = new();
    public string? ActiveMultiworldId { get; set; }

    /// <summary>Multiworlds kept connected in the background (reconnected on startup).</summary>
    public List<string> ConnectedMultiworldIds { get; set; } = new();

    /// <summary>Per multiworld: the focused slot (SlotRef.Id). Missing = the all-games overview.</summary>
    public Dictionary<string, string> FocusByWorld { get; set; } = new();

    // ---- feed view
    public bool FeedOnlyMine { get; set; }
    public string FeedFilter { get; set; } = "All";
    /// <summary>Show the feed docked in the Tracker, on the "Right" or at the "Bottom".</summary>
    public bool ShowFeedInTracker { get; set; }
    public string FeedDock { get; set; } = "Right";
    public double FeedDockWidth { get; set; } = 400;
    /// <summary>Width of the focused game's Items / Hints column, dragged by its left edge (0 = default).</summary>
    public double SidePanelWidth { get; set; }
    public double FeedDockHeight { get; set; } = 250;

    /// <summary>Archipelago game name → box art URL picked by the user.</summary>
    public Dictionary<string, string> ArtOverrides { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    // ---- check list view
    public CheckFilter Filter { get; set; } = CheckFilter.InLogic;
    public bool GroupByRegion { get; set; } = true;
    public bool ShowRegionNames { get; set; } = true;
    public bool OverviewGroupByRegion { get; set; }
    /// <summary>All games: also list checks reachable with glitches.</summary>
    public bool OverviewShowGlitched { get; set; } = true;
    /// <summary>Leave excluded checks out of the lists (like UT's hide_excluded_locations).</summary>
    public bool HideExcluded { get; set; }
    /// <summary>GO MODE notification (Windows toast, or an in-app banner when the app is in front).</summary>
    public bool GoModeNotify { get; set; } = true;
    public bool GoModeSound { get; set; } = true;
    /// <summary>GO MODE jingle volume, 0–100 %.</summary>
    public int GoModeVolume { get; set; } = 80;
    /// <summary>A sound file to play instead of the built-in fanfare (empty = built-in).</summary>
    public string GoModeSoundPath { get; set; } = "";
    public double ExplainHeight { get; set; } = 200;
    /// <summary>Per slot (SlotRef.Id): region groups collapsed in the check list.</summary>
    public Dictionary<string, List<string>> CollapsedRegions { get; set; } = new();

    // ---- updates
    public bool AutoDownloadUpdates { get; set; } = true;
    public bool InstallUpdatesOnLaunch { get; set; }
    public PendingUpdate? PendingUpdate { get; set; }

    // ---- remembered between runs
    public double WindowLeft { get; set; }
    public double WindowTop { get; set; }
    public double WindowWidth { get; set; }
    public double WindowHeight { get; set; }
    public bool WindowMaximized { get; set; }
    public string LastPage { get; set; } = "Tracker";
    public bool ShowItems { get; set; }
    /// <summary>The Hints panel (hint points, buy a hint, hint lists).</summary>
    public bool ShowHints { get; set; }
    public bool ShowFoundHints { get; set; }
    /// <summary>The Items panel's tab: received items, or events (UT's /event_inventory).</summary>
    public bool ShowEvents { get; set; }
    /// <summary>Items received: newest first instead of A-Z (older setting; ItemsSort replaces it).</summary>
    public bool ItemsLatestFirst { get; set; }
    /// <summary>Items received: "az" (progression first, then A-Z), "prog_latest" (progression first, each newest
    /// first) or "latest" (newest first). Empty = from ItemsLatestFirst.</summary>
    public string ItemsSort { get; set; } = "";
    public bool ShowExplain { get; set; }

    // ---- randomizers panel
    public bool ShowRandomizers { get; set; }
    /// <summary>In its own window instead of docked on the Tracker's right.</summary>
    public bool RandomizersDetached { get; set; }
    public bool RandomizersOnTop { get; set; }
    public double RandomizerDockWidth { get; set; } = 350;
    /// <summary>The detached window's place (width 0 = never opened).</summary>
    public double RandomizersLeft { get; set; }
    public double RandomizersTop { get; set; }
    public double RandomizersWidth { get; set; }
    public double RandomizersHeight { get; set; }
    /// <summary>The tab last picked; a game without it shows its first.</summary>
    public string RandomizerTab { get; set; } = "entrances";
    /// <summary>Listed by what was found ("Hazy Maze Cave is at...") instead of by where.</summary>
    public bool RandomizerPivot { get; set; }
    public bool RandomizerShowMissing { get; set; }
    /// <summary>List the entrances you can reach but haven't been through yet (where they lead stays hidden).</summary>
    public bool RandomizerShowNew { get; set; } = true;
    /// <summary>A-Z under each heading, instead of the order the game's apworld lists them in.</summary>
    public bool RandomizerAlphabetical { get; set; }

    // ---- app
    public bool StartWithWindows { get; set; }
    public bool AlwaysOnTop { get; set; }
}

public enum CheckFilter { InLogic, Reachable, All, Hinted, Hidden, Entrances }

/// <summary>A saved room: where to connect and which slots to track.</summary>
public sealed class Multiworld
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "";
    /// <summary>host:port, e.g. archipelago.gg:38281</summary>
    public string Server { get; set; } = "";
    public string Password { get; set; } = "";
    /// <summary>The room's page (https://archipelago.gg/room/…), if known: lets the app follow the room to a new port.</summary>
    public string RoomLink { get; set; } = "";
    /// <summary>Folder with the players' YAMLs (only needed by games that can't rebuild without one).</summary>
    public string YamlFolder { get; set; } = "";
    public List<SlotRef> Slots { get; set; } = new();
    /// <summary>Every player has reached their goal: no longer connected by itself.</summary>
    public bool Finished { get; set; }
    /// <summary>All games column order the user dragged into place (slot ids, left to right). Slots not listed go last.</summary>
    public List<string> ColumnOrder { get; set; } = new();
}

public sealed class SlotRef
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "";
    /// <summary>Learned from the server once connected, so art and names show before connecting.</summary>
    public string Game { get; set; } = "";
}

/// <summary>An update that's been downloaded and verified, waiting to be installed.</summary>
public sealed class PendingUpdate
{
    public string Version { get; set; } = "";
    public string ExePath { get; set; } = "";
    /// <summary>Of the file at ExePath, checked again just before installing.</summary>
    public string Sha256 { get; set; } = "";
}

/// <summary>A game found by the box art search. Detail: "Steam" or the console.</summary>
public sealed class CategoryRef
{
    public string Name { get; set; } = "";
    public string Detail { get; set; } = "";
    public string BoxArtUrl { get; set; } = "";
}

public sealed record RoomPlayer(int Slot, string Name, string Game);
