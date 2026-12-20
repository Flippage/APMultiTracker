"""Keeps the compiled code of apworlds between launches of the engine.

Python imports an .apworld without compiled files by compiling all of it, every time: 3+ seconds with a few big ones.
Here the results are kept in Archipelago's cache folder, and used again when the source is exactly the same. Nothing in
Archipelago or the apworlds is changed, and only the engine's own process does this.

It can only help apworlds loaded after this one. Archipelago loads the highest world_version first, so the one in this
apworld's manifest starts with 1000; engine_version is the real one.
"""
import hashlib
import logging
import marshal
import os
import sys
import zipimport

# Compiled code only works with the Python version (and optimization) that made it
PYTHON = f"{sys.version} {sys.flags.optimize}"
original = getattr(zipimport, "_compile_source", None)
kept: dict[str, bytes] = {}   # from earlier launches
used: dict[str, bytes] = {}   # in this one: what's saved, so code from old versions goes away


def cache_file() -> str:
    from Utils import cache_path
    return cache_path("apmultitracker", "compiled.bin")


def compile_source(pathname: str, source: bytes):
    key = hashlib.sha256(pathname.encode("utf-8", "replace") + b"\0" + source).hexdigest()
    if key in kept:
        used[key] = kept[key]
        return marshal.loads(kept[key])
    code = original(pathname, source)
    used[key] = marshal.dumps(code)
    return code


def start() -> None:
    if original is None:   # internal to Python, so it could go away: then it's just slower
        return
    try:
        with open(cache_file(), "rb") as f:
            digest, data = f.read(32), f.read()
        if hashlib.sha256(data).digest() == digest:
            python, entries = marshal.loads(data)
            if python == PYTHON:
                kept.update(entries)
    except FileNotFoundError:
        pass
    except Exception as e:
        logging.warning(f"Couldn't read the compiled apworlds: {e}")
    zipimport._compile_source = compile_source


def finish() -> None:
    """All apworlds are loaded: save what changed."""
    if original is None or zipimport._compile_source is not compile_source:
        return
    zipimport._compile_source = original
    logging.info(f"Apworld code: {len(used.keys() & kept.keys())} files already compiled, {len(used.keys() - kept.keys())} new")
    if used.keys() != kept.keys():
        try:
            path = cache_file()
            data = marshal.dumps((PYTHON, used))
            os.makedirs(os.path.dirname(path), exist_ok=True)
            with open(path + ".tmp", "wb") as f:
                f.write(hashlib.sha256(data).digest() + data)
            os.replace(path + ".tmp", path)
        except OSError as e:
            logging.warning(f"Couldn't save the compiled apworlds: {e}")
    kept.clear()
    used.clear()
