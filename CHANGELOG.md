# Changelog

## v0.13.1

Fixes from a full code review (engine v0.4.31):

- Chat, hiding checks and closing no longer wait while the tracker catches up on a room, explains a check or finds slots.
- A hint you missed while away is no longer listed twice once its location is checked.
- The engine closes the moment the app does, even if the app crashes or a logic build is still running.
- A game that's in its room but can't build its logic (e.g. a missing YAML) no longer makes the tracker wake the room
  on archipelago.gg every 45 seconds.
- Hidden wild encounters count towards **Hidden (N)**, and **Unhide all** shows for them.
- The temporary copies of YAMLs made while building logic are deleted afterwards.
- Updates are only used when they match GitHub's checksum, and are checked again just before installing.
- Randomizers: **New** (on by default) lists the entrances you can reach but haven't been through yet, with **???**
  where they lead until you go through them. **Not found** still lists everything else as well.
- Smaller fixes: SlotLock's own join and leave lines no longer show in the feed, missed hints from a newer Archipelago
  version no longer stop the rest from being added, and box art lookups are saved safely.

## v0.13.0

- New: the **Randomizers** panel (engine v0.4.30). The new button in the Tracker's header lists what your game's
  randomizers turned out to be, as you discover them, e.g. Bob-omb Battlefield leads to Hazy Maze Cave. Dock it
  beside the tracker, or open it in its own window for a second screen (with an always-on-top pin).
  - One tab per randomizer. **Entrances** works with any game that reports the entrances you go through (SM64: Spicy
    Mycena 64, with its sub-areas, their exits and the castle returns when those are shuffled; Pokémon FireRed and
    LeafGreen; Diddy Kong Racing). **Wild Pokémon**, for FireRed and LeafGreen, lists
    where each Pokémon you've seen lives.
  - Entrances are listed in the game's own order (SM64's levels in level order); click the column title for A–Z.
  - Search it, swap the columns to look up where a place is, or turn on **Not found** to list what's left.
  - Nothing is spoiled: an answer only appears once the game reports that you've found it.
- Faster start:
  - Your games show up straight away as they were when you closed the tracker, marked **Last session**, until the
    live data takes over a few seconds later.
  - Archipelago loads up to twice as fast from the second launch on: compiled custom apworlds are kept, instead of
    being compiled again every time.
  - The engine starts 2 seconds sooner, and connecting to a room on archipelago.gg is a little quicker.
- Disconnected multiworlds keep their last session: press **View** on the Multiworlds page to look back at one, and
  **Connect** to go live.
- Once every player in a room has reached their goal, the tracker saves how it ended, disconnects, and stops connecting
  to it at launch.
- The **feed** is kept: all of a multiworld's messages are there the next time you open the tracker, until you delete
  that multiworld, also once its room has finished.
  - What happened while the tracker wasn't connected is added when it connects: items, goals and your games' hints. With a
    room link that covers every player, without one it covers your own slots.
  - Messages are grouped by day. Archipelago doesn't record when things happened, so what you missed is listed under
    "While you were away", with the times it happened between. Chat from that time can't be recovered.
  - The feed's Clear button is gone, now that the feed is something to look back at.
- For a room on archipelago.gg you can now type just its port as the server.
- Archipelago is only loaded when there's a multiworld to connect.
- Closing is instant: the window no longer stays on screen while the engine leaves its rooms.
- Fix: for up to a second after connecting, games with shuffled entrances showed a wrong list (entrances you'd already
  found as new, and hardly any checks in logic).
- Box art no longer needs Twitch: the sign-in is gone. Click a game's art to search Steam and about 44,000 console covers instead,
  with no account. Each game is looked up once, and more games now get art by themselves.

## v0.12.8

- Fix (engine v0.4.22), **SM64: Spicy Mycena 64** 1.0.6: an entrance a castle sign had revealed disappeared from
  the new entrances, even though you hadn't been through it and could still take it, and one revealed before you
  could reach it never showed up at all. These entrances are listed again, and since you already know where they go,
  the tag says so: **NEW ENTRANCE** leads to Tall, Tall Mountain.

## v0.12.7

- Fix (engine v0.4.21): a game whose apworld never sets a finish condition showed **GO MODE** from the very start,
  because Archipelago's placeholder counts as "already beaten". The tracker now ignores that placeholder.
- **Jak 3**: its current apworld has exactly that bug when the goal is "defeat final boss". While the bug is there, the
  tracker uses the intended goal instead (the final boss mission is reachable), so GO MODE works again. Once the
  apworld is fixed, its own goal is used.
- Fix: the keyboard focus ring (shown after using the keyboard, e.g. around **Only my slots**) was an oval instead of a
  pill.
- Fix: small icon buttons (the hide eye, the ▾ arrows, ×) and the thin scrollbar handles had squashed, lopsided
  rounded corners.
- The self-test now checks every screen for rounded shapes that would be drawn as ovals, so these can't creep back in.

## v0.12.6

- **Pokémon Emerald: fishing encounters match the PopTracker pack** (engine v0.4.20): the three rods fish from one
  table, so the same Pokémon can be on more than one rod at different chances. Each fishing encounter is now one row
  naming every rod that finds it, e.g. "Ever Grande City · Old-Good Rod encounter 2, 50%-33.3%", instead of a separate
  row per rod. (Fishing rows you'd hidden show again, since they're new rows.)

## v0.12.5

- **The Wind Waker: Current area** (engine v0.4.19): in a dungeon, boss arena, cave, grotto or fairy fountain, its
  checks go to the top under **📍 Current area**, like the other supported games. Out on the sea (and inside houses on
  the islands) the game only reports that you're at sea, not near which island, so it shows a grey **📍 Area: At Sea**
  and the sea's checks stay grouped by island. Stage names from Mysteryem's The Wind Waker PopTracker pack (MIT
  licence), with thanks.

## v0.12.4

- **Check lists group by place when a game lumps most of itself into one region**: The Wind Waker's apworld puts ~200
  checks in "The Great Sea" (only dungeons and caves get their own region), so Windfall Island, Dragon Roost Island and
  every other island were one huge group. A big region whose checks are named "<place> - …" is now grouped by that
  place instead (Windfall Island, Outset Island, …), in any game. Games whose regions already match are unchanged.
- Fix (engine v0.4.18): with an older Universal Tracker (before v0.2.26 or so, e.g. v0.2.22), every game failed with
  "Couldn't build logic for …: not enough values to unpack (expected 8, got 6)". Older Universal Trackers work again
  (without glitched logic, which they don't have). Updating Universal Tracker is still recommended.

## v0.12.3

- **Switch games from any page**: the focused game card in the sidebar has **‹ ›** buttons to step to the previous /
  next game (like Ctrl+Tab), and clicking the card opens a panel with every game's box art and number in logic: click
  one to focus it (click the card again to close it). Handy on the Feed page, which had no way to switch games. The
  panel opens beside the card and always fits inside the window.
- **Resize the Items / Hints panel**: drag its left edge (a grip appears on hover) to make it wider or narrower, so
  long item names fit. Remembered.
- Hover an item you've received to see its full name (and how many).

## v0.12.1

- **Items: "Progression, latest first"**: the sort button on the Items panel (the sort icon next to Events) opens a
  menu with three orders:
  **A–Z** (progression items first, then A to Z, as before), **Progression, latest first** (progression items first,
  each group newest first) and **Latest first** (newest first, progression or not, as before). Remembered. The
  current order is ticked in the menu and shown when you hover the icon, so the panel's header no longer gets cut off
  by a long order name.

## v0.12.0

Engine v0.4.17.

- **Current area**: for games whose client reports where you are, the checks in the area you're standing in move to
  the top of the game's list (and its All games column) under one **📍 Current area: …** heading. The game's header
  and column show where you are and what's left there: **📍 Route 115 · 10 checks here · 3 in logic · 1 glitched**
  (in logic in green, glitched in yellow). Works while the game's own client is connected, for:
  - **Pokémon Emerald**: the exact map (e.g. Route 104, or a single house). Shows up once you next change map.
  - **The Minish Cap**: the exact room.
  - **Paper Mario: The Thousand-Year Door**: the area (e.g. Rogueport).
  - **Twilight Princess**: the zone or dungeon (e.g. Faron, Forest Temple).
  - **CrossCode**: the area, and the floor in dungeons (e.g. Temple Mine U1). Area data from lurch9229's CrossCode
    PopTracker pack (MIT licence), with thanks.
  - **Any game whose apworld has a Universal Tracker map with auto-tabbing** (e.g. Donkey Kong 64, once you've picked
    its PopTracker pack for Universal Tracker): the map Universal Tracker would switch to, with the checks on it.

  For these games, when the area isn't known a small grey **📍 Area: not reported** shows instead (or **not
  recognised** / **unavailable**). Hover it to see why: the game's client isn't connected yet, it reported a place the
  tracker doesn't know, or its apworld has changed (with a link to raise an issue). Other games don't report where
  the player is, so they're unchanged.
- **Pokémon Emerald: Wild encounters** (with dexsanity on, like the Emerald PopTracker pack's encounter locations): a
  **🌿 Wild encounters** group lists every encounter on each map by method, with its chance: "Route 104 · Old Rod
  encounter 1, 70%" (grass & caves, surfing, Old / Good / Super Rod; equal chances with normalized encounter rates).
  Each is coloured by whether you can get there with what it takes, and counts like a check: in the number in logic,
  the All games column and your current area, where the ones on your map go to the top. Which Pokémon it is is
  randomized and not shared with trackers, so hide it (eye button) once you've caught it.
- **Pokédex checks** (dexsanity, e.g. Pokémon Emerald, Red and Blue, Crystal): the tracker can't judge them (an entry
  also shows up when you've only seen a Pokémon, say in a trainer battle, and wild Pokémon can be randomized), so with
  dexsanity on they all show a grey **?** (hover for why). They're still listed in the game's list and its All games
  column, so you can see what you haven't caught yet, but they don't count toward the number in logic.
- **Random YAML options use the room's values**: for games without Universal Tracker support, any option the room
  shares (most games share their settings) is taken from the room instead of being rolled again from the YAML, so an
  option left to chance in a YAML matches the real game. This applies to every tracked game sharing a YAML folder, so
  one player's random roll can't break the others' build either. Pokémon Emerald's **free fly town** (picked at random
  while generating) comes from the room too, so the logic no longer flies you somewhere else.
- The engine is reinstalled whenever the app's copy differs from the one in Archipelago, not only when its version
  number goes up.
- Test builds from GitHub no longer update themselves to the latest release as soon as they start.

## v0.11.4

- **Put your games in your own order**: drag a game's card at the top, or its column in **All games** (press on the
  column's art and name), to a new place. Cards and columns always share the same order, so moving one moves the
  other, and cards can move to another row as well as along one. A blue line shows where it will land, the pointer is
  a closed (grabbing) hand while you drag, and Esc cancels. A plain click still opens the game. Ctrl+1 to Ctrl+9 and
  Ctrl+Tab follow the order too. It's remembered for each multiworld. Games locked by SlotLock still stay after the
  unlocked ones, so you order each group on its own. Dragging a column near the left or right edge scrolls the columns.
- **All games: scroll arrows**: when the columns don't all fit, round arrows on the left and right scroll just far
  enough to show the next whole column. Hovering one gives it the same blue ring as other buttons.
- If the app can't start, its message now names the error even when the error has no description.

## v0.11.3

- **All games: unlocked games first**: in a room with a SlotLock player, the columns of games that are still
  **LOCKED** move to the right, so the games you can play sit side by side on the left instead of being spread out
  between locked ones. A game moves over by itself as soon as it unlocks. Without SlotLock the order is unchanged.
- **CrossCode: uses the room's botanics amount** (engine v0.4.12): a YAML with a random **Botanics Completion
  Amount** is no longer rolled again when the tracker rebuilds the game. The tracker takes the room's real amount
  instead, so the Crocus Pocus quest is in logic at the right time, and a roll over 77 without the DLC can't stop
  CrossCode from loading any more ("Cannot have more than 77 botanics chests required without DLC"). The same goes
  for the other games built from the same YAML folder (v0.12.0), so one player's random roll no longer forces them
  onto their own YAML with a warning. Your YAML files aren't changed.
- Fix (engine v0.4.12): when a game's YAML only fails alongside the others in the folder but works on its own, its
  notice blamed "another YAML". It now says the game couldn't be built together with the other YAMLs and was built
  from its own YAML. Notices also name whose YAML failed and in which step, without Python's object addresses, and
  give the underlying error when there is one.

## v0.11.2

- **SlotLock support** (engine v0.4.11): in a room with a SlotLock player, games it has locked show **LOCKED** instead
  of a number, count nothing as in logic (their checks only show under **All remaining**), and stay out of the
  All games total, until the SlotLock player receives their **Unlock** item. The game then unlocks by itself and the
  feed says so. Tracking the SlotLock slot itself shows how many games it has unlocked instead of an error.
- **One broken YAML no longer breaks every game**: games that need a YAML are built from all the YAMLs
  in the folder together, so one YAML that couldn't be loaded (for example one needing a newer Archipelago, or one
  excluding a location the tracker can't find) used to stop every one of them. Now each game falls back to being built
  from just its own player's YAML, with a notice saying which YAML was the problem. Your YAML folder isn't changed.
- Works with more versions of Universal Tracker, tested with v0.2.30, v0.3.0, v0.3.4 and the latest v0.3.8:
  - Fix: with Universal Tracker older than v0.2.34, every game failed with "'TrackerCore' object has no attribute
    'tracker_disabled'".
  - Fix: **Logical path** failed with Universal Tracker v0.3.5 and newer, and with versions older than v0.3.3.

## v0.11.1

- **All games: Glitched switch**: next to Group by region, turn off **Glitched** to list only the checks that are in
  logic in every game's column (like leaving out **+ Glitched** in a single game). Remembered; on by default.
- Fix: the **Retry** button on a game's error message looked like an oval rather than a pill.

## v0.11.0

- **Hint shop** (engine v0.4.8): a **Hints** toggle next to Items and Explain opens a panel for the focused game:
  - Your **hint points** and what a hint costs (the room's hint cost), and how many you can buy.
  - **Where is my item?**: search your game's items (with how many of each are still out there), pick one and press
    **Buy hint**. The button shows the cost, and the server's answer appears right under it. Re-showing a hint you
    already have is free.
  - Every hint for this game: **where your items are**, and **others' items in your world**, with found hints
    tucked away behind the **Found** switch.
- Right-click a check → **Hint this location** to find out what's there (like `!hint_location`).
- With the feed docked along the bottom, the Items / Hints column now runs down to the bottom of the window and the
  feed sits beside it, so the hint lists get the room.
- **Items received** can be sorted **latest first** (click **A–Z ▾** in the Items panel), so the newest items are on top.
- The **Pretend you have an item…** box works like Where is my item?: click into it (or its ▾) for the full item list,
  type to filter.
- Fix: clicking a button (like **Explain** or **Logical path**) left a cyan ring on it, which also made filled buttons
  a little wider. The ring now only shows when you move around with the Tab key, and never changes a button's size.

## v0.10.5

- **GO MODE notifications**: when one of your games goes into go mode, you get a Windows notification with the game's
  box art (or a banner in the corner when APMultiTracker is in front) and a short **GO MODE jingle**. Click it to open
  that game. It only fires for real go mode: not glitched, not games that were already in go mode when the app
  started, and not go mode that's only thanks to pretend items.
- Settings → **Notifications**: turn the notification or the jingle off, set the **jingle volume** (−/+), choose your
  own sound file, or press **Test**. The jingle stays quiet while Windows is in do not disturb, but does play over
  full-screen games. The notification shows for about 5 seconds (never more than 6) and stays in Windows' notification center.

## v0.10.4

- **Pretend you have an item** (engine v0.4.5): in the Items panel, type an item into **Pretend you have an item…**
  (suggestions come from the game's item list) to see what it would unlock, like Universal Tracker's
  `/manually_collect`. The logic counts pretend items as received, but they're not added to your items received. Each
  shows as an orange chip with an × to remove it, and while any are on, the game's header shows an orange
  **N pretend items** chip (click it to see them). Pretend items are saved per seed, like hidden checks.

## v0.10.3

- **Events** (engine v0.4.4): the Items panel (the **Items** toggle) has an **Events** tab next to Items received,
  listing the events the logic has reached, like Universal Tracker's `/event_inventory` and `/event_locations`: each
  event, with the location it comes from when that's different. Events are milestones the game's logic uses, like
  beating a boss or opening a door.

## v0.10.2

- **Hide or unhide everything at once**: right-click the check list for **Hide all in-logic checks…** (like Universal
  Tracker's `/ignore_all`) or **Unhide all hidden checks…** (like `/reset_ignored`). With the **Hidden** filter on, an
  **Unhide all** button does the same. Both ask first, and hidden checks stay hidden after a restart.

## v0.10.1

- **Excluded checks** (engine v0.4.3): checks excluded in a player's YAML (they only ever hold filler) are shown
  dimmed with an **EXCLUDED** tag, after the other checks in their region, and no longer count toward a game's number
  or keep it from showing BK. Settings → Tracker → **Hide excluded checks** leaves them out of the lists completely.
  Like in Universal Tracker, this works for games whose logic is built from the player's YAML.
- Fix: with Universal Tracker's `hide_excluded_locations` turned on in `host.yaml`, reachable excluded checks were
  shown as out of logic.
- Fix: in a narrow Tracker (e.g. with the feed docked), the completion % was cut off; it now moves to the next line.

## v0.10.0

- **New entrances** (engine v0.4.2): in games with entrance randomizers that reveal entrances as you find them (like
  SM64: Spicy Mycena 64's painting shuffle), entrances you can reach but haven't been through yet now show in the
  check lists, like Universal Tracker's unconnected entrances: the entrance's name in lime with a **NEW ENTRANCE**
  tag, under the region it's in. Once you go through one, it's replaced by the checks behind it.
- New entrances count toward a game's number on its card, so a game whose only way forward is a new painting isn't
  shown as BK. The focused game's header shows how many there are.
- **New entrances filter**: a **New entrances (N)** filter next to Hinted lists just the new entrances. It shows for
  games that have some.
- **Denser check list**: the focused game's checks take about 40% less height each (smaller hide button, tighter
  rows and region headers), so a lot more fit on screen.
- **Focused header**: the counts (in logic, glitched, hinted, new entrances) and go mode / goaled sit on the first
  line, the checked count with its bar and the completion % on the second.
- Hovering a check (in the focused list or an All games column) shows its full name.

## v0.9.2

- **Completion %**: the focused game's header shows how much of the game is checked, to two decimal places like
  the room page on archipelago.gg (e.g. **55.27%**), in a blue chip next to the checked count.

## v0.9.1

- **Patch notes in the app**: Settings → Updates → **Patch notes** shows what changed in every version. The current
  version is open; older ones are collapsed under their version number and open with a click.
- **Goal complete** (engine v0.4.1): once a game's goal is done, its number turns into a green tick, a **GOALED** pill
  replaces GO MODE and its progress bars turn green. If the room releases on goal (auto release), the bar fills up
  and the game's checks are cleared, since they've been sent out. If it doesn't, the remaining checks stay listed
  until the host releases them.
- **BK** now only shows when a game is really stuck: a game in go mode or with its goal done never shows BK, even
  with nothing left in logic.
- **Game cards**: the progress bar runs the full width along the bottom edge of the card, so cards are a line
  shorter. Connecting / Reconnecting / Error show in place of the slot name.

## v0.9.0

- **BK**: when a game has nothing in logic, its number shows a red **BK** instead of 0, on the game card, its All
  games column, the focused view and the sidebar.
- The in-logic number on game cards and All games columns is now centred on the box art (it sat about 2 px low).

## v0.8.1

- The **GO MODE** pill on an All games column now sits next to the in-logic number, lined up with it, instead of
  beside the game's name.

## v0.8.0

- **GO MODE badge**: like Universal Tracker's "Go mode", a game whose goal can be reached with what's in logic now
  shows **GO MODE** on its game card, its All games column and the focused view (yellow, "GO MODE (GLITCHED)", if
  it needs glitches). Nothing is shown until then. The feed also notes when one of your games goes into go mode.

## v0.7.0

- **Follows archipelago.gg rooms to their new port**: a multiworld now has a **Room link** field (the room's page,
  `https://archipelago.gg/room/…`). Paste it and the server address is filled in for you. When a game can't connect,
  the app opens the room page to wake it, reads the room's current port and, if it changed, updates the multiworld
  and reconnects. The feed notes the move. Ports are also checked at startup. Pasting a room link into the Server box
  works too. With a room link, **Find slots in this room** lists every slot straight from the room page.
- **Opens the way you left it**: the window's size, position and maximised state are remembered (if that screen is
  still connected), along with the page you were on and the Tracker's Items and Explain toggles.

## v0.6.0

- **Stays up to date when left running** (engine v0.4.0): a connection that dies silently (PC asleep, Wi-Fi drop,
  router or host dropping an idle connection) used to leave the tracker frozen on old numbers. Each slot now notices
  when its server goes quiet, checks the connection, and reconnects by itself, then catches up. Retries are capped at
  about a minute apart (they used to back off to hours), and a room that's down when the app starts (such as a
  sleeping archipelago.gg room) is retried every minute until it's back.
- **Slimmer game cards**: the big green number stays; the "x in logic" line is gone and the progress bar sits in its
  place, so the cards are shorter. Status (Connecting, Reconnecting, Error) shows there only when it needs attention.
- **Cards fit beside the feed**: with the feed docked, the cards narrow (down to 130 px, dropping their small art)
  to stay on one row before wrapping.
- **Feed dock limits**: the docked feed can't be dragged so wide (or tall) that it squeezes the tracker or pushes
  itself off-screen. On a narrow tracker, labels shorten and the Feed button shows just its icon.

## v0.5.0

- **Feed and Tracker together**: a new **Feed** button on the Tracker shows the feed right next to your checks,
  docked on the **right** (default) or along the **bottom**. Switch sides with the buttons in the feed's title bar,
  drag the divider to resize it (remembered for each side), and close it with ×. It's the full feed: filters,
  "Only my slots", highlights and the chat box.
- **Chat as the game you're looking at**: opening the Feed with a game focused makes that game's slot the sender;
  the docked feed follows as you switch games.

## v0.4.1

- Fix: switching to All games after the app started on a focused game showed no checks until the window was
  resized. The columns were sized before the view had ever been laid out (0 px tall). The self-test now starts on
  a focused game and checks this.

## v0.4.0

- **All games, grouped**: the All games view has its own "Group by region" option, with the same collapsible
  regions (click a header, Ctrl+click for all).
- **Box art collage**: with All games selected, the sidebar shows every game's box art in a small grid.
- **Explain panel**: no more flicker (the last answer stays until the new one replaces it), the button for the
  answer you're looking at is highlighted, and you can drag the panel's top edge to resize it.
- **Smaller windows**: the view toggles moved into the game's header card, so search and filters stay on one line;
  on shorter windows the header goes compact and the Explain panel never takes more than about half the space.
- **Bigger default window**: wide enough for four full game columns without a scrollbar.
- The search box no longer stretches tall when the filters wrap.

## v0.3.1

- **Collapsible regions**: click a region header in the check list to collapse or expand it; Ctrl+click does every
  region. Remembered per game.
- **Steadier Explain panel**: it keeps a fixed height and shows the previous answer (dimmed) while the next one
  loads, so the list no longer jumps. New answers fade in with a timestamp, so it's clear they updated.
- **Updates**: when GitHub can't show the app its releases (for example while the repository is private), Settings
  now says "Can't check for updates" instead of "Update failed".

## v0.3.0

- **Built-in updates**, like AutoSwitcher: checks GitHub for new versions, downloads in the background (verified
  against GitHub's SHA-256 checksum) and installs with one click, or automatically on the next launch.
  An "Update" badge and a toast let you know. See Settings → Updates.
- **Feed highlights your games**: any message involving one of the active multiworld's slots is highlighted green.
- **Feed is now the first item** in the sidebar (Feed, Tracker, Multiworlds, Settings).
- **App-styled menus**: right-click and dropdown menus match the rest of the app (no more white side bars),
  and always open to the right.
- **Explain / logical path fixes**: checks whose names end in brackets (e.g. "(Huge)") are now looked up by their
  real name, and any error from Universal Tracker or a world is shown instead of nothing happening.

## v0.2.0

- **Feed**: a new page with the room's messages as they happen, like the Text Client. Items sent (coloured by
  importance), hints, chat, goals and releases, with filters and "Only my slots". Chat or run commands like
  `!hint` as any of your slots. Each message shows once, and the tracker's own connections are hidden.
- **Several multiworlds at once**: activated multiworlds stay connected in the background, so switching is instant.
  The sidebar shows the active one. Switch from the Tracker's "Switch multiworld" menu or the Multiworlds page.
- Each multiworld remembers which game you had focused.
- The engine updates itself automatically when the app has a newer one.

## v0.1.0

First version.

- Track every slot in a multiworld from one window, using Universal Tracker's logic.
- All-games overview with each game's in-logic checks side by side, or focus one game with search, filters
  (In logic / + Glitched / All remaining / Hinted / Hidden), grouping by region and received items.
- Switch games with the tiles, Ctrl+1…9, Ctrl+0 (all games) or Ctrl+Tab.
- Explain and logical path (UT's `/explain` and `/get_logical_path`): double-click a check, right-click it, or type a name.
- Hints show the item and who it's for. Hide checks you've done (saved per seed).
- Box art from Twitch by game name, no login needed. Optional Twitch connect to search for art.
- Saved multiworlds with "Find slots in this room".
- One-click install of the tracker engine into Archipelago; the app starts and stops it for you.
