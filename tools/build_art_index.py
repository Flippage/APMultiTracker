"""Rebuilds src/Assets/console-art.txt.gz: the names of the covers in github.com/libretro-thumbnails, one per game and
console, which the app's box art search looks through. Needs the GitHub CLI (gh), signed in.

Format: "=<repository>|<console name>" starts a console, then one file name (without .png) per line.
"""
import gzip
import json
import pathlib
import re
import subprocess

CONSOLES = {
    "Nintendo - Nintendo Entertainment System": "NES", "Nintendo - Super Nintendo Entertainment System": "SNES",
    "Nintendo - Nintendo 64": "Nintendo 64", "Nintendo - GameCube": "GameCube", "Nintendo - Wii": "Wii",
    "Nintendo - Wii U": "Wii U", "Nintendo - Game Boy": "Game Boy", "Nintendo - Game Boy Color": "Game Boy Color",
    "Nintendo - Game Boy Advance": "Game Boy Advance", "Nintendo - Nintendo DS": "Nintendo DS",
    "Nintendo - Nintendo 3DS": "Nintendo 3DS", "Sony - PlayStation": "PlayStation", "Sony - PlayStation 2": "PlayStation 2",
    "Sony - PlayStation 3": "PlayStation 3", "Sony - PlayStation Portable": "PSP",
    "Sega - Master System - Mark III": "Master System", "Sega - Mega Drive - Genesis": "Genesis / Mega Drive",
    "Sega - Saturn": "Saturn", "Sega - Dreamcast": "Dreamcast", "Microsoft - Xbox": "Xbox", "Atari - 2600": "Atari 2600",
    "DOS": "DOS", "ScummVM": "ScummVM",
}


def tree(repo: str, sha: str) -> list[dict]:
    result = json.loads(subprocess.run(["gh", "api", f"repos/libretro-thumbnails/{repo}/git/trees/{sha}"],
                                       capture_output=True, check=True, encoding="utf-8").stdout)
    assert not result["truncated"], repo
    return result["tree"]


def rank(name: str) -> tuple:
    """Lower is better: a released game, from an English-speaking region, with the fewest extra tags."""
    tags = " ".join(re.findall(r"[(\[]([^)\]]*)[)\]]", name))
    return (bool(re.search(r"Beta|Proto|Demo|Sample|Hack|Pirate|Unl|Aftermarket|Kiosk|Program", tags)),
            0 if re.search(r"USA|World", tags) else 1 if re.search(r"Europe|Australia|UK", tags) else 2, len(name), name)


lines, links_only = [], 0
for console, label in CONSOLES.items():
    repo = console.replace(" ", "_")
    folder = next(t["sha"] for t in tree(repo, "master") if t["path"] == "Named_Boxarts")
    files, links = {}, set()
    for entry in tree(repo, folder):
        if not entry["path"].endswith(".png"):
            continue
        name = entry["path"][:-4]
        # The original console has Virtual Console games too, and e-Reader cards aren't games
        if "(Virtual Console" in name or re.search(r"Card-e|-e TCG|e-Reader", name):
            continue
        title = re.sub(r"\s*[(\[].*", "", name).lower()
        if entry["mode"] == "120000":   # a link to another file: raw.githubusercontent.com only gives its name
            links.add(title)
        elif title and (title not in files or rank(name) < rank(files[title])):
            files[title] = name
    links_only += len(links - files.keys())
    lines += [f"={repo}|{label}", *sorted(files.values())]
    print(f"{label}: {len(files)} games, {len(links - files.keys())} only as links")

out = pathlib.Path(__file__).parent.parent / "src" / "Assets" / "console-art.txt.gz"
out.write_bytes(gzip.compress("\n".join(lines).encode("utf-8"), 9, mtime=0))
print(len(lines) - len(CONSOLES), "games,", links_only, "left out,", out.stat().st_size // 1024, "KB")
