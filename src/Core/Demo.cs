using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace APMultiTracker;

/// <summary>Sample data for --selftest (CI) and --screenshots (README). Never touches the user's settings.</summary>
public static class Demo
{
    private static readonly (string Id, string Slot, string Game, string[] Regions, string[] Checks, int Total, int Checked)[] Games =
    {
        ("d1", "FlippKnight", "Hollow Knight",
            new[] { "Dirtmouth", "Forgotten Crossroads", "Greenpath", "Fungal Wastes", "City of Tears" },
            new[] { "Sly_1", "Sly_2", "Sly_3", "Iselda_1", "Iselda_2", "Mask_Shard-Grub_Mother", "Vengeful_Spirit", "Grub-Crossroads_Acid",
                    "Geo_Rock-Crossroads_Above_Lever", "Mothwing_Cloak", "Whispering_Root-Greenpath", "Charm_Notch-Shrumal_Ogres",
                    "Grub-Fungal_Spore_Shroom", "Mantis_Claw", "Rancid_Egg-Crossroads_Tram", "Lifeblood_Cocoon-Greenpath" }, 203, 61),
        ("d2", "FlippLink", "Ocarina of Time",
            new[] { "Kokiri Forest", "Hyrule Field", "Kakariko Village", "Death Mountain Trail", "Lost Woods" },
            new[] { "KF Midos Top Left Chest", "KF Kokiri Sword Chest", "HF Ocarina of Time Item", "Kak Anju as Child",
                    "DMT Freestanding PoH", "LW Skull Kid", "LW Ocarina Memory Game", "Kak Windmill Freestanding PoH",
                    "HF Southeast Grotto Chest", "Kak Man on Roof" }, 412, 97),
        ("d3", "FlippFarmer", "Stardew Valley",
            new[] { "Town", "Farm", "Beach", "Mountain", "Community Center" },
            new[] { "Help Wanted: Item Delivery 1", "Help Wanted: Item Delivery 2", "Harvest Parsnip", "Copper Hoe Upgrade",
                    "Spring Crops Bundle", "Fish Shop: Bamboo Pole", "Level 2 Fishing", "Mine Level 10", "Purchase Large Pack" }, 472, 140),
        ("d4", "FlippTime", "Timespinner",
            new[] { "Lake desolation", "Tutorial", "Library", "Varndagroth tower left", "Military Fortress" },
            new[] { "Lake Desolation: Starter chest 2", "Lake Desolation: Starter chest 3", "Library: Basement",
                    "Library: Consolation", "Military Fortress: Bomber chest", "Varndagroth Tower (Left): Elevator chest" }, 180, 72),
    };

    /// <summary>Check shots of the randomizers panel from recorded engine snapshots (JSON files, separated by ';').</summary>
    private static readonly List<JsonObject> Recorded =
        (Environment.GetEnvironmentVariable("APMT_SHOT_RANDO") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries)
        .SelectMany(p => JsonNode.Parse(File.ReadAllText(p))!.AsArray().OfType<JsonObject>()).ToList();

    private static async Task RandomizerShotsAsync(MainWindow w, Func<Window, string, Task> shot)
    {
        var c = App.Config;
        var t = w.TrackerView;
        foreach (var m in Recorded) App.Tracker.Find(m["id"]!.GetValue<string>())!.ApplySnapshot(m);
        SlotView first = App.Tracker.Slots[0], last = App.Tracker.Slots.Last();
        async Task Show(string name, SlotView slot, string tab = "entrances", bool pivot = false, bool missing = false,
                        bool detached = false, bool feed = false, bool main = false)
        {
            c.ShowRandomizers = true; c.RandomizersDetached = detached; c.ShowFeedInTracker = feed;
            c.RandomizerTab = tab; c.RandomizerPivot = pivot; c.RandomizerShowMissing = missing;
            App.Tracker.SetFocus(slot);
            t.ApplyFeedDock();
            t.ApplyRandomizers();
            t.RandoPanel.Refresh();
            await shot(detached && !main ? t.RandoWindow! : w, name);
        }
        w.GoToTracker();
        App.Tracker.RaiseChanged(null);
        await Task.Delay(2500);   // box art
        await Show("docked", first);
        c.RandomizerAlphabetical = true;
        await Show("docked-az", first);
        c.RandomizerAlphabetical = false;
        await Show("docked-swapped", first, pivot: true);
        await Show("docked-missing", last, missing: true);
        await Show("docked-wild", last, "wild");
        await Show("docked-with-feed", first, feed: true);
        await Show("detached-main", first, detached: true, main: true);
        await Show("detached", first, detached: true);
        await Show("detached-wild", last, "wild", detached: true);
        await Show("detached-wild-swapped", last, "wild", pivot: true, detached: true);
        w.Width = 1100; w.Height = 760;
        await Show("small", first);
        w.Width = 1400; w.Height = 940;
        // Part-way through the game, the moment after walking through one more entrance
        JsonObject Partial(int found)
        {
            var m = Recorded[0].DeepClone().AsObject();
            int n = 0;
            foreach (var r in m["randomizers"]![0]!["rows"]!.AsArray())
                if (r!["state"]!.GetValue<string>() == "found" && n++ % 3 != 0 && n > found) { r["to"] = new JsonArray(); r["state"] = "unknown"; }
            m["randomizers"]![0]!["found"] = m["randomizers"]![0]!["rows"]!.AsArray().Count(r => r!["state"]!.GetValue<string>() == "found");
            return m;
        }
        first.ApplySnapshot(Partial(4));
        first.ApplySnapshot(Partial(5));
        await Show("docked-new-discovery", first);
    }

    public static AppConfig BuildConfig()
    {
        if (Recorded.Count > 0)
            return new AppConfig
            {
                Multiworlds =
                {
                    new Multiworld { Id = "demo", Name = "Randomizers preview", Server = "archipelago.gg:38281", Slots = Recorded.Select(m =>
                        new SlotRef { Id = m["id"]!.GetValue<string>(), Name = m["slot_name"]!.GetValue<string>(), Game = m["game"]!.GetValue<string>() }).ToList() },
                },
                ActiveMultiworldId = "demo", ConnectedMultiworldIds = { "demo" },
            };
        var mw = new Multiworld
        {
            Id = "demo",
            Name = "Friday Multiworld",
            Server = "archipelago.gg:38281",
            Slots = Games.Select(g => new SlotRef { Id = g.Id, Name = g.Slot, Game = g.Game }).ToList(),
        };
        return new AppConfig
        {
            Multiworlds =
            {
                mw,
                new Multiworld { Id = "demo2", Name = "Async with the crew", Server = "archipelago.gg:51234",
                    Slots = { new SlotRef { Name = "FlippMario", Game = "Super Mario 64" }, new SlotRef { Name = "FlippBanjo", Game = "Banjo-Tooie" } } },
            },
            ActiveMultiworldId = mw.Id,
            ConnectedMultiworldIds = { mw.Id, "demo2" },
            FocusByWorld = { [mw.Id] = "d1" },   // start on a game, like a real session (All games not laid out yet)
            HideExcluded = Environment.GetEnvironmentVariable("APMT_SHOT_HIDE_EXCL") == "1",   // check shot
            ShowItems = Environment.GetEnvironmentVariable("APMT_SHOT_EVENTS") is "1" or "items",   // check shots
            ShowEvents = Environment.GetEnvironmentVariable("APMT_SHOT_EVENTS") == "1",
            ShowHints = Environment.GetEnvironmentVariable("APMT_SHOT_HINTS") == "1",
            OverviewShowGlitched = Environment.GetEnvironmentVariable("APMT_SHOT_NO_GLITCHED") != "1",
        };
    }

    private static System.Windows.Controls.ScrollViewer? FindScroll(DependencyObject d)
    {
        if (d is System.Windows.Controls.ScrollViewer sv) return sv;
        for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(d); i++)
            if (FindScroll(System.Windows.Media.VisualTreeHelper.GetChild(d, i)) is { } found) return found;
        return null;
    }

    public static void Feed(TrackerStore store)
    {
        var rng = new Random(7);
        foreach (var g in Games)
        {
            var slot = store.Find(g.Id);
            if (slot == null) continue;
            var locs = new JsonArray();
            int n = 0;
            foreach (var name in g.Checks)
            {
                string status = n < g.Checks.Length * 0.6 ? "in_logic" : n % 3 == 0 ? "glitched" : "out_of_logic";
                if (g.Game == "Timespinner" && n < 2) status = "in_logic";
                // Check shot: Stardew Valley in BK (nothing in logic)
                if (g.Id == "d3" && status == "in_logic" && Environment.GetEnvironmentVariable("APMT_SHOT_BK") == "1") status = "out_of_logic";
                string? hint = n == 2 ? "Mantis Claw → FlippLink" : n == 5 && g.Id == "d2" ? "Progressive Hookshot" : null;
                locs.Add(new JsonObject
                {
                    ["id"] = 1000 + n, ["name"] = name, ["region"] = g.Regions[n % g.Regions.Length],
                    ["status"] = status, ["hint"] = hint,
                    // Check shot: a few excluded Hollow Knight checks
                    ["excluded"] = g.Id == "d1" && n is 3 or 7 or 11 && Environment.GetEnvironmentVariable("APMT_SHOT_EXCL") == "1",
                });
                n++;
            }
            for (int i = 0; i < 40; i++)
                locs.Add(new JsonObject
                {
                    ["id"] = 5000 + i, ["name"] = $"{g.Regions[i % g.Regions.Length]} Check {i + 1}",
                    ["region"] = g.Regions[i % g.Regions.Length], ["status"] = "out_of_logic", ["excluded"] = false, ["hint"] = null,
                });
            locs.Add(new JsonObject { ["id"] = 9000, ["name"] = "Hidden example", ["region"] = g.Regions[0], ["status"] = "ignored", ["excluded"] = false, ["hint"] = null });
            // A check whose logic can't be known (like Pokédex checks with randomized wild Pokémon)
            if (g.Id == "d3")
            {
                locs.Add(new JsonObject { ["id"] = 9100, ["name"] = "Pokedex - Example", ["region"] = g.Regions[0], ["status"] = "uncertain", ["excluded"] = false, ["hint"] = null });
                // A row that isn't a check (like Emerald's wild encounter spots)
                locs.Add(new JsonObject { ["id"] = -1000000000001L, ["name"] = "Route 101 · Grass & caves", ["region"] = "Wild encounters",
                                          ["status"] = "in_logic", ["excluded"] = false, ["hint"] = null, ["extra"] = true,
                                          ["note"] = "Wild Pokémon by grass & caves on Route 101." });
            }
            var items = new JsonArray();
            foreach (var it in new[] { "Progressive Sword", "Bombs", "Hookshot", "Bottle", "Rupees (50)", "Heart Container" })
                items.Add(new JsonObject { ["name"] = it, ["count"] = rng.Next(1, 4), ["prog"] = it.Length < 9 });
            int inLogic = locs.Count(l => l!["status"]!.GetValue<string>() == "in_logic");
            slot.ApplySnapshot(new JsonObject
            {
                ["type"] = "slot", ["id"] = g.Id, ["status"] = "tracking", ["message"] = "", ["game"] = g.Game, ["slot_name"] = g.Slot,
                ["slot"] = Array.IndexOf(Games, g) + 1,
                ["checked"] = g.Checked, ["total"] = g.Total, ["in_logic"] = inLogic,
                ["glitched"] = locs.Count(l => l!["status"]!.GetValue<string>() == "glitched"),
                ["hinted"] = locs.Count(l => l!["hint"] != null), ["ignored"] = 1,
                ["entrances"] = g.Id == "d2" && Environment.GetEnvironmentVariable("APMT_SHOT_ENT") == "1"
                    ? new JsonArray(new JsonObject { ["name"] = "Kokiri Forest -> Deku Tree", ["region"] = g.Regions[0] },
                                    new JsonObject { ["name"] = "Hyrule Field -> Lake Hylia", ["region"] = g.Regions[1], ["leads_to"] = "Water Temple" })
                    : new JsonArray(),
                ["randomizers"] = g.Id != "d2" ? new JsonArray() : new JsonArray(
                    new JsonObject { ["id"] = "entrances", ["name"] = "Entrances", ["from"] = "Entrance", ["to"] = "Leads to",
                                     ["found"] = 1, ["total"] = 5, ["note"] = "", ["rows"] = new JsonArray(
                        Rando("Deku Tree", g.Regions[0], "found", 0, "Water Temple"), Rando("Links House", g.Regions[0], "unknown", 0),
                        Rando("Lake Hylia", g.Regions[1], "sign", 0, "Kakariko Village"), Rando("Lon Lon Ranch", g.Regions[1], "open", 0),
                        Rando("Gerudo Valley", g.Regions[1], "unknown", 0)) },
                    new JsonObject { ["id"] = "demo", ["name"] = "Example", ["from"] = "Place", ["to"] = "Was", ["found"] = 2, ["total"] = 5,
                                     ["note"] = "", ["rows"] = new JsonArray(Rando("Grotto", "Field", "partial", 3, "Stalfos", "Wolfos")) }),
                ["events"] = g.Id == "d1"
                    ? new JsonArray(new JsonObject { ["name"] = "Defeated_False_Knight", ["location"] = "Defeated_False_Knight" },
                                    new JsonObject { ["name"] = "Can_Stag", ["location"] = "Dirtmouth_Stag_Event" },
                                    new JsonObject { ["name"] = "Opened_Black_Egg_Temple", ["location"] = "Opened_Black_Egg_Temple" })
                    : new JsonArray(),
                ["hint_points"] = 502, ["hint_cost"] = 35,
                ["hints"] = g.Id != "d1" ? new JsonArray() : new JsonArray(
                    new JsonObject { ["item"] = "Mantis Claw", ["location"] = "Kakariko Well - Bottom", ["receiver"] = "FlippKnight", ["finder"] = "Kiwi",
                                     ["found"] = false, ["status"] = 30, ["mine"] = true, ["in_my_world"] = false, ["prog"] = true },
                    new JsonObject { ["item"] = "Monarch Wings", ["location"] = "Greenpath - Hornet", ["receiver"] = "FlippKnight", ["finder"] = "FlippKnight",
                                     ["found"] = false, ["status"] = 30, ["mine"] = true, ["in_my_world"] = true, ["prog"] = true },
                    new JsonObject { ["item"] = "Progressive Hookshot", ["location"] = "Sly_3", ["receiver"] = "FlippLink", ["finder"] = "FlippKnight",
                                     ["found"] = false, ["status"] = 30, ["mine"] = false, ["in_my_world"] = true, ["prog"] = true },
                    new JsonObject { ["item"] = "Hammer", ["location"] = "Iselda_1", ["receiver"] = "Kiwi", ["finder"] = "FlippKnight",
                                     ["found"] = true, ["status"] = 40, ["mine"] = false, ["in_my_world"] = true, ["prog"] = true }),
                ["go_mode"] = g.Id == "d4" ? "yes" : "no", ["goal"] = g.Id == "d2" && Environment.GetEnvironmentVariable("APMT_SHOT_GOAL") is "1" or "manual",
                ["auto_release"] = Environment.GetEnvironmentVariable("APMT_SHOT_GOAL") != "manual", ["locations"] = locs, ["items"] = items,
                ["errors"] = new JsonArray(), ["warning"] = "",
                ["uncertain_note"] = g.Id == "d3" ? "Logic unknown: this demo check can't be judged." : "",
                // Current area (games whose client reports where the player is)
                ["area"] = g.Id == "d2" ? new JsonObject { ["state"] = "ok", ["name"] = g.Regions[0], ["locations"] = new JsonArray(1000, 1001, 5000) }
                         : g.Id == "d3" ? new JsonObject { ["state"] = "waiting", ["name"] = "", ["locations"] = new JsonArray(),
                                                           ["detail"] = $"{g.Game} reports where you are while its own client is connected to the room. Nothing has been reported yet." }
                         : null,
            });
        }
        store.SetFocus(null);
        store.RaiseChanged(null);
        FeedDemo(store);
    }

    private static JsonObject Rando(string from, string group, string state, int left, params string[] to) =>
        new() { ["from"] = from, ["group"] = group, ["state"] = state, ["left"] = left,
                ["to"] = new JsonArray(to.Select(t => (JsonNode)t).ToArray()) };

    private static JsonObject S(string text, string color = "") => new() { ["text"] = text, ["color"] = color };

    private static void FeedDemo(TrackerStore store)
    {
        var start = DateTimeOffset.Now.AddMinutes(-14).ToUnixTimeSeconds();
        int n = 0;
        void Add(string kind, int[] players, params JsonObject[] segs)
        {
            var arr = new JsonArray();
            foreach (var p in players) arr.Add(p);
            store.AddFeed("demo", new JsonObject
            {
                ["type"] = "feed", ["room"] = "demo", ["kind"] = kind, ["time"] = start + 70 * n++,
                ["segments"] = new JsonArray(segs), ["players"] = arr,
            });
        }
        Add("Join", new[] { 5 }, S("Kiwi (Team #1) playing A Link to the Past has joined. Client(0.6.7), ['AP']."));
        Add("ItemSend", new[] { 1, 2 }, S("FlippKnight", "player_self"), S(" sent "), S("Progressive Hookshot", "item_prog"), S(" to "), S("FlippLink", "player_self"), S(" ("), S("Sly_2", "location"), S(")"));
        Add("ItemSend", new[] { 5, 3 }, S("Kiwi", "player"), S(" sent "), S("Copper Pan", "item_useful"), S(" to "), S("FlippFarmer", "player_self"), S(" ("), S("Desert Palace - Big Chest", "location"), S(")"));
        Add("ItemSend", new[] { 4 }, S("FlippTime", "player_self"), S(" found their "), S("Security Keycard C", "item_prog"), S(" ("), S("Library: Backer room chest 5", "location"), S(")"));
        Add("Chat", new[] { 5 }, S("Kiwi: anyone have my hammer yet?"));
        Add("ItemSend", new[] { 2, 5 }, S("FlippLink", "player_self"), S(" sent "), S("Hammer", "item_prog"), S(" to "), S("Kiwi", "player"), S(" ("), S("KF Midos Top Left Chest", "location"), S(")"));
        Add("Chat", new[] { 1 }, S("FlippKnight: !hint Mantis Claw"));
        Add("Hint", new[] { 1, 5 }, S("[Hint]: "), S("FlippKnight", "player_self"), S("'s "), S("Mantis Claw", "item_prog"), S(" is at "), S("Kakariko Well - Bottom", "location"), S(" in "), S("Kiwi", "player"), S("'s World. "), S("(unspecified)"));
        Add("ItemSend", new[] { 5, 4 }, S("Kiwi", "player"), S(" sent "), S("Sand", "item"), S(" to "), S("FlippTime", "player_self"), S(" ("), S("Ice Palace - Map Chest", "location"), S(")"));
        Add("ItemSend", new[] { 3, 1 }, S("FlippFarmer", "player_self"), S(" sent "), S("Vessel_Fragment", "item_useful"), S(" to "), S("FlippKnight", "player_self"), S(" ("), S("Harvest Parsnip", "location"), S(")"));
        Add("Goal", new[] { 5 }, S("Kiwi (Team #1) has completed their goal."));
        Add("ItemSend", new[] { 1, 5 }, S("FlippKnight", "player_self"), S(" sent "), S("Spike Trap", "item_trap"), S(" to "), S("Kiwi", "player"), S(" ("), S("Grub-Crossroads_Acid", "location"), S(")"));
    }

    /// <summary>Renders each page to PNG for the README.</summary>
    public static async Task ScreenshotsAsync(MainWindow w, string dir)
    {
        Directory.CreateDirectory(dir);
        w.Width = 1400; w.Height = 940;
        Feed(App.Tracker);
        await Task.Delay(2500);   // box art
        Task Shot(string name) => ShotOf(w, name);
        async Task ShotOf(Window w, string name)
        {
            w.UpdateLayout();
            await Task.Delay(600);
            await w.Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            if (Environment.GetEnvironmentVariable("APMT_CHECK_OVALS") == "1")
            {
                try { MainWindow.AssertNoOvals(w, name); Console.WriteLine($"ovals ok: {name}"); }
                catch (InvalidOperationException ex) { Console.WriteLine("OVALS: " + ex.Message); }
            }
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(Native.CaptureClient(w)));
            using var f = File.Create(Path.Combine(dir, name + ".png"));
            enc.Save(f);
        }
        if (Recorded.Count > 0) { await RandomizerShotsAsync(w, ShotOf); return; }
        if (Environment.GetEnvironmentVariable("APMT_SHOT_LOCKS") == "1")
        {
            // Check shots: a SlotLock player has locked Hollow Knight and Stardew Valley (the engine's "locks" message).
            App.Tracker.ApplyLocks(new JsonObject { ["type"] = "locks", ["room"] = "demo", ["slotlock"] = "Locker",
                ["locked"] = new JsonArray("FlippKnight", "FlippFarmer"), ["unlocked"] = new JsonArray("FlippLink", "FlippTime") });
        }
        w.GoToTracker();
        App.Tracker.SetFocus(null);
        if (Environment.GetEnvironmentVariable("APMT_SHOT_VIEW") == "1")
        {
            App.Tracker.Disconnect(App.Tracker.Active!);
            await Shot("view");
            App.Tracker.Active!.Finished = true;
            App.Tracker.RaiseChanged(null);
            await Shot("view-finished");
            w.NavMultiworlds.IsChecked = true;
            await Shot("view-multiworlds");
            return;
        }
        await Shot("overview");
        w.TrackerView.SetOverviewGrouping(true);
        await Shot("overview-grouped");
        w.TrackerView.SetOverviewGrouping(false);

        App.Tracker.SetFocus(App.Tracker.Slots[0]);
        await Shot("focused");
        App.Tracker.SetFocus(App.Tracker.Slots[1]);
        await Shot("focused-2");
        App.Tracker.SetFocus(App.Tracker.Slots[0]);
        static JsonArray L(params (string Text, string Color)[] segs) =>
            new(segs.Select(s => (JsonNode)new JsonObject { ["text"] = s.Text, ["color"] = s.Color }).ToArray());
        w.TrackerView.RenderExplain("path", "Mantis_Claw", new JsonArray(
            L(("using ", ""), ("Glitches:", "yellow")),
            L(("Menu -> King's Pass", "blue")),
            L(("Dirtmouth -> Crossroads_01", "blue"), (":\n    ", ""), ("Crossroads access: ", ""), ("True", "green")),
            L(("Greenpath -> Fungal_Wastes", "blue"), (":\n    needs ", ""), ("Mothwing Cloak", "item"), (" or ", ""),
              ("Mantis Claw", "item"), (" (", ""), ("missing", "red"), (")", "")),
            L(("->", ""), ("Mantis_Claw", "green"))));
        await Shot("explain");
        w.NavFeed.IsChecked = true;
        await Shot("feed");

        // The feed docked in the Tracker: right, then bottom.
        w.GoToTracker();
        foreach (var dock in new[] { "Right", "Bottom" })
        {
            App.Config.ShowFeedInTracker = true;
            App.Config.FeedDock = dock;
            w.TrackerView.ApplyFeedDock();
            App.Tracker.SetFocus(null);
            await Shot($"tracker-feed-{dock.ToLowerInvariant()}");
            App.Tracker.SetFocus(App.Tracker.Slots[0]);
            await Shot($"tracker-feed-{dock.ToLowerInvariant()}-focused");
        }
        App.Config.ShowFeedInTracker = false;
        App.Config.FeedDock = "Right";
        w.TrackerView.ApplyFeedDock();
        App.Tracker.SetFocus(App.Tracker.Slots[0]);
        w.NavMultiworlds.IsChecked = true;
        await Shot("multiworlds");
        w.OpenMultiworldEditor(App.Config.Multiworlds[0]);
        await Shot("edit-multiworld");
        w.CloseMultiworldEditor();
        w.GoToSettings();
        await Shot("settings");
        w.OpenPatchNotes();
        await Shot("patch-notes");
        w.ClosePatchNotes();
        if (Environment.GetEnvironmentVariable("APMT_SHOT_GOMODE") == "1")
        {
            // Check shots (not used for the README): the Notifications settings and the in-app GO MODE banner.
            if (w.Host.Content is FrameworkElement page && FindScroll(page) is System.Windows.Controls.ScrollViewer sv)
            {
                sv.UpdateLayout();
                sv.ScrollToVerticalOffset(sv.ScrollableHeight * 0.62);
            }
            await Shot("settings-notifications");
            w.GoToTracker();
            w.ShowGoModeBanner(App.Tracker.Slots[3]);
            await Shot("gomode-banner");
        }
        if (Environment.GetEnvironmentVariable("APMT_SHOT_ERROR") == "1")
        {
            // Check shot: a game in the error state (the notice with its Retry button).
            w.GoToTracker();
            var slot = App.Tracker.Slots[0];
            App.Tracker.SetFocus(slot);
            slot.ApplyStatus(new JsonObject { ["status"] = "error", ["message"] =
                "Minecraft Dig needs your YAML, but the YAMLs in Universal Tracker's Players folder couldn't be loaded: Exception: Settings reports required version of generator is at least 0.6.8, however generator is of version 0.6.7" });
            w.TrackerView.RefreshFocusedForTest();
            await Shot("error-notice");
        }
        if (Environment.GetEnvironmentVariable("APMT_SHOT_HINTS") == "1")
        {
            // Check shot: the "Where is my item?" dropdown, open inside the Hints panel.
            w.GoToTracker();
            App.Tracker.SetFocus(App.Tracker.Slots[0]);
            await Shot("hints-panel");
            var t = w.TrackerView;
            t.HintSuggest.ItemsSource = new[] { "Abyss Shriek", "City Crest", "Crystal Heart", "Desolate Dive", "Dream Nail", "Isma's Tear",
                    "Lumafly Lantern", "Mantis Claw", "Monarch Wings", "Mothwing Cloak", "Shade Cloak", "Simple Key", "Tram Pass" }
                .Select((n, i) => new HintItem(n, 1, i % 3 == 0 ? 0 : 1, n == "Mantis Claw", false)).ToList();
            t.HintPopup.IsOpen = true;
            await Shot("hints-dropdown");
            t.HintPopup.IsOpen = false;
        }
        if (Environment.GetEnvironmentVariable("APMT_SHOT_FEED") == "1")
        {
            // Checks the docked feed's limits at a typical window size (not used for the README).
            w.GoToTracker();
            w.Width = 1486; w.Height = 933;
            App.Config.ShowFeedInTracker = true;
            foreach (var (dock, size, name) in new[] { ("Right", 400.0, "feedcheck-right-default"), ("Right", 2000.0, "feedcheck-right-dragged-wide"),
                                                      ("Bottom", 2000.0, "feedcheck-bottom-dragged-tall") })
            {
                App.Config.FeedDock = dock;
                if (dock == "Right") App.Config.FeedDockWidth = size; else App.Config.FeedDockHeight = size;
                w.TrackerView.ApplyFeedDock();
                App.Tracker.SetFocus(null);
                await Shot(name);
            }
            App.Config.FeedDock = "Right"; App.Config.FeedDockWidth = 400;
            w.TrackerView.ApplyFeedDock();
            App.Tracker.SetFocus(App.Tracker.Slots[3]);
            await Shot("feedcheck-right-focused");
            App.Config.ShowFeedInTracker = false;
            w.TrackerView.ApplyFeedDock();
            w.Width = 1400; w.Height = 940;
        }
        if (Environment.GetEnvironmentVariable("APMT_SHOT_SMALL") == "1")
        {
            // Checks the layout at a smaller window size (not used for the README).
            w.GoToTracker();
            w.Width = 1325; w.Height = 893;
            App.Tracker.SetFocus(App.Tracker.Slots[0]);
            w.TrackerView.RenderExplain("path", "Mantis_Claw", new JsonArray(
                new JsonArray(new JsonObject { ["text"] = "Menu -> King's Pass", ["color"] = "blue" }),
                new JsonArray(new JsonObject { ["text"] = "->", ["color"] = "" }, new JsonObject { ["text"] = "Mantis_Claw", ["color"] = "green" })));
            await Shot("small-focused-explain");
            App.Tracker.SetFocus(null);
            w.GoToTracker();
            await Shot("small-overview");
        }
    }
}
