"""
What each game's randomizers turned out to be, as far as the player has discovered: the Randomizers panel.

Nothing here may spoil: a row's answer is only sent once the game itself has reported finding it.

- Entrances: any game that supports Universal Tracker's deferred entrances (its client reports each one you go
  through). Those exits start out unconnected, and get connected as they're reported.
- Wild Pokémon: FireRed / LeafGreen, whose client reports the Pokédex's seen list. A Pokémon you've seen is shown
  everywhere it lives, as the game's own Pokédex does on its Area page.

A list is a dict the app draws as one tab:
  id, name        the tab
  from, to        column titles
  found, total    for the tab's count
  note            why the list is empty / what it can't know ("" = nothing to say)
  rows            {from, label: its short name under the group's heading (optional), group, to: [what it turned out to be], left: how many are still undiscovered, state}; state is
                  "found", "partial" (some of it), "sign" (shown by an in-game sign, not entered yet), "open"
                  (reachable, not found) or "unknown"
"""
import collections
import logging
import sys
from typing import Callable, Optional

log = logging.getLogger("APMultiTracker")


def source_name(entrance) -> str:
    """"Castle Basement -> Hazy Maze Cave" is listed under its region, so only the second half is worth showing."""
    name = entrance.name
    region = entrance.parent_region.name if entrance.parent_region is not None else ""
    return name[len(region) + 4:] if region and name.startswith(region + " -> ") else name


def heading(entrance, source: str) -> tuple[str, str]:
    """(heading, what to call the entrance under it). Usually the region it's in; but a place split up for the logic
    ("Cool, Cool Mountain", "Cool, Cool Mountain - Secret Slide") gets one heading, and its entrances
    ("Cool, Cool Mountain - Chimney") don't repeat it."""
    region = entrance.parent_region.name if entrance.parent_region is not None else ""
    place, dash, rest = source.partition(" - ")
    return (place, rest) if dash and region.partition(" - ")[0] == place else (region, source)


class Entrances:
    keys: tuple = ()

    def __init__(self, world, core, deferred: bool, destination: Callable):
        self.world = world
        self.destination = destination
        self.exits = []
        if deferred:
            # Taken before anything found is reconnected: exactly the exits the randomizer shuffled. Universal Tracker
            # hands back the same world on a refresh or reconnect, found exits connected, so the first list is kept on it.
            if not hasattr(world, "_apmt_shuffled_exits"):
                world._apmt_shuffled_exits = [e for region in core.multiworld.get_regions(core.player_id)
                                              for e in region.exits if e.connected_region is None]
            self.exits = world._apmt_shuffled_exits
        self.unreported = not self.exits and self._shuffled_anyway(core)

    @staticmethod
    def _shuffled_anyway(core) -> bool:
        """The spoiler log lists this player's entrances, so they're shuffled, but discoveries aren't reported."""
        spoiler = getattr(getattr(core.multiworld, "spoiler", None), "entrances", None) or {}
        return any(isinstance(k, tuple) and k[-1] == core.player_id for k in spoiler)

    def payload(self, state) -> Optional[dict]:
        out = {"id": "entrances", "name": "Entrances", "from": "Entrance", "to": "Leads to", "note": "", "rows": []}
        if self.unreported:
            return out | {"found": 0, "total": 0, "note": "Entrances are shuffled in this game, but it doesn't tell "
                          "trackers which ones you've been through, so they can't be listed without spoiling them."}
        if not self.exits:
            return None
        ids = {id(e): k for k, e in (getattr(self.world, "randomized_entrance_connections", None) or {}).items()}
        hinted = getattr(self.world, "hinted_entrance_access_rules", None) or {}
        for e in self.exits:
            source_id = ids.get(id(e))
            source = source_name(e)
            group, label = heading(e, source)
            row = {"from": source, "label": label, "group": group, "to": [], "left": 0}
            if e.connected_region is not None:
                row["to"] = [self.destination(self.world, source_id, e)]
                row["state"] = "sign" if source_id is not None and source_id in hinted else "found"
            else:
                try:
                    row["state"] = "open" if state is not None and e.can_reach(state) else "unknown"
                except Exception:
                    row["state"] = "unknown"
            out["rows"].append(row)
        return out | {"found": sum(r["state"] == "found" for r in out["rows"]), "total": len(out["rows"])}


class FrlgWildPokemon:
    """Pokémon FireRed / LeafGreen with randomized wild Pokémon. The room doesn't say whether that option is on, but the
    rebuilt game has the room's real encounters, so compare them with the original game's."""

    def __init__(self, world, core, team: int, slot: int):
        data = sys.modules[type(world).__module__.split(".__init__")[0] + ".data"]
        self.keys = (f"pokemon_frlg_pokemon_{team}_{slot}",)
        self.seen: set[int] = set()
        self.spots = collections.defaultdict(dict)   # "Route 1 (Land)" -> {species name: Pokédex number}
        for loc in core.multiworld.get_locations(core.player_id):
            if getattr(getattr(loc, "category", None), "name", "") == "EVENT_WILD_POKEMON" and loc.item is not None:
                species = data.data.species[data.NAME_TO_SPECIES_ID[loc.item.name]]
                self.spots[loc.spoiler_name][species.name] = species.national_dex_number
        version = world.options.game_version.current_key

        def encounters(maps):
            return {(name, str(kind)): [s.species_id for s in table.slots[version]]
                    for name, m in maps.items() for kind, table in m.encounters.items()}

        self.randomized = encounters(world.modified_maps) != encounters(data.data.maps)

    def on_value(self, value) -> bool:
        value = value if isinstance(value, dict) else {}
        seen = {int(n) for k in ("seen", "caught") for n in value.get(k) or []}
        changed, self.seen = seen != self.seen, seen
        return changed

    def payload(self, state) -> Optional[dict]:
        if not self.randomized:
            return None
        rows, found, total = [], 0, 0
        for spot, species in self.spots.items():
            known = sorted(n for n, dex in species.items() if dex in self.seen)
            found, total = found + len(known), total + len(species)
            place, _, how = spot.rpartition(" (")
            left = len(species) - len(known)
            rows.append({"from": place or spot, "group": how.rstrip(")") if place else "",
                         "to": known, "left": left,
                         "state": "unknown" if not known else "partial" if left else "found"})
        return {"id": "wild", "name": "Wild Pokémon", "from": "Area", "to": "Pokémon", "found": found, "total": total,
                "note": "", "rows": rows}


def make(game: str, world, core, team: int, slot: int, deferred: bool, destination: Callable) -> list:
    """The randomizers this slot has on (from its options), in tab order. Never raises."""
    lists = []

    def add(build):
        try:
            lists.append(build())
        except Exception:
            log.warning(f"{game}: couldn't list a randomizer", exc_info=True)

    add(lambda: Entrances(world, core, deferred, destination))
    if game == "Pokemon FireRed and LeafGreen":
        add(lambda: FrlgWildPokemon(world, core, team, slot))
    return lists


def payload(lists: list, state) -> list[dict]:
    out = []
    for r in lists:
        try:
            p = r.payload(state)
        except Exception:
            log.warning("couldn't describe a randomizer", exc_info=True)
            continue
        if p is not None:
            out.append(p)
    return out
