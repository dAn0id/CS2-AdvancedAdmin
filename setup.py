#!/usr/bin/env python3
"""Interactive CS2-AdvancedAdmin installation for Linux x86-64. No third-party Python modules."""
# Adapted from dAn0id/wcs2 setup.py
# MIT License
#
# Copyright (c) 2026 dAn!EL
#
# Permission is hereby granted, free of charge, to any person obtaining a copy
# of this software and associated documentation files (the "Software"), to deal
# in the Software without restriction, including without limitation the rights
# to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
# copies of the Software, and to permit persons to whom the Software is
# furnished to do so, subject to the following conditions:
#
# The above copyright notice and this permission notice shall be included in all
# copies or substantial portions of the Software.
#
# THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
# IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
# FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
# AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
# LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
# OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
# SOFTWARE.
import fcntl
import hashlib
import os
from pathlib import Path
import platform
import re
import shutil
import signal
import subprocess
import sys
import tarfile
import tempfile
import zipfile

CSS = "addons/counterstrikesharp/"
CFG = "cfg/multiaddonmanager/multiaddonmanager.cfg"
ITEM = "3861642963"
GH = "https://github.com/"
# Review package layout and update hashes together when changing versions.
PACKAGES = {
    "Metamod:Source 2.0 build 1494": (
        "https://mms.alliedmods.net/mmsdrop/2.0/mmsource-2.0.0-git1494-linux.tar.gz",
        "5f9bd83abd8a3188e048c1c6ff6c4e8fee50ec2e982f6dd277262c3e8c5b7881", ""),
    "CounterStrikeSharp 1.0.381 with .NET 10": (
        GH + "roflmuffin/CounterStrikeSharp/releases/download/v1.0.381/counterstrikesharp-with-runtime-linux-1.0.381.zip",
        "3de07c58ebc152dc4121e45c6cd58622566df2146ae6ccf134f6b44aa339782a", ""),
    "AnyBaseLib 0.9.4": (
        GH + "NickFox007/AnyBaseLibCS2/releases/download/0.9.4/AnyBaseLib.zip",
        "ab3190f43d7afc95d609bbb755279552fba0283ce0a2681c371601a4bd7867ff", ""),
    "MultiAddonManager 1.7.5 (SteamRT3)": (
        GH + "Source2ZE/MultiAddonManager/releases/download/v1.7.5/MultiAddonManager-v1.7.5-steamrt3.tar.gz",
        "e6e6ff6470153b4579f7d668871c3562184ef325d9934bdfb6566c34cae274b3", ""),
    "PlayerSettings 0.9.4": (
        GH + "NickFox007/PlayerSettingsCS2/releases/download/0.9.4/PlayerSettings.zip",
        "6d6645f728dbe07ca37264ab55f228ab4dcb3740cba02c52fbb27ef15faed0ac", ""),
    "CS2-AdvancedAdmin 2.1.0": (
        "https://raw.githubusercontent.com/dAn0id/CS2-AdvancedAdmin/2b72a511c7ad0045855c065fbfa5a765a451eb5e/dist/CS2-AdvancedAdmin-2.1.0.zip",
        "095b90e9a8901746eba6526017476aa93db0755d51d191639d8579943905f3e4", ""),
}
OPTIONS = list(PACKAGES) + ["Register Metamod in gameinfo.gi", "Mount Panorama / " + ITEM, "Keep timers active on empty servers"]


def ask(prompt):
    answer = input(prompt + " ").strip()
    if answer.lower() == "q":
        raise EOFError
    return answer


CS2_BINARY = "bin/linuxsteamrt64/cs2"


def running_games():
    for proc in Path("/proc").glob("[0-9]*/exe"):
        try:
            path = Path(os.readlink(proc).removesuffix(" (deleted)"))
        except OSError:
            continue
        if path.parts[-3:] == Path(CS2_BINARY).parts:
            yield path.parents[2], proc.parent.name


def search_roots():
    paths = [Path.cwd(), Path.home(), Path("/home"), Path("/srv"), Path("/opt"),
             Path("/var/lib/pterodactyl/volumes"), Path("/var/lib/pelican/volumes"),
             Path("/home/container"), Path("/games"), Path("/servers"),
             Path("/data"), Path("/steam"), Path("/var/games"), Path("/usr/local/games")]
    try:
        paths.extend(p for p in Path("/home").iterdir() if not p.is_symlink())
    except OSError:
        pass
    return [path for path in dict.fromkeys(paths) if path != Path("/")]


def find_servers(roots, running, seconds=6, limit=40000):
    """Prioritize known server layouts. Never follow directory links or descend into game content."""
    from collections import deque
    import time
    deadline = time.monotonic() + seconds
    queue = deque((path, 0) for path in dict.fromkeys([*running, *roots]))
    seen = set()
    found = []
    skip = {".git", ".cache", "node_modules", "Backups", "workshop", "logs", "lost+found"}
    preferred = {"game", "730", "cs2", "cs2server", "server", "serverfiles",
                 "counter-strike2", "steamapps", "common", "instances", ".ampdata",
                 "counter-strike global offensive", "counter-strike 2"}
    while queue and limit > 0 and time.monotonic() < deadline:
        path, depth = queue.popleft()
        if path in seen:
            continue
        seen.add(path)
        try:
            if path.is_symlink() or not path.is_dir():
                continue
            if (path.name == "game" or depth == 0) and (path / CS2_BINARY).is_file():
                if (path / "csgo/gameinfo.gi").is_file() and not (path / "csgo").is_symlink():
                    found.append(path.resolve(strict=True))
                continue
            if depth >= 10:
                continue
            with os.scandir(path) as entries:
                for entry in entries:
                    if limit <= 0 or time.monotonic() >= deadline:
                        break
                    limit -= 1
                    if (entry.name not in skip and not entry.name.startswith(".advancedadmin-")
                            and entry.is_dir(follow_symlinks=False)):
                        push = queue.appendleft if entry.name.lower() in preferred else queue.append
                        push((Path(entry.path), depth + 1))
        except (OSError, RuntimeError):
            continue
    return sorted(game for game in set(found) if all(ch.isprintable() for ch in str(game)))


def metadata_text(path):
    """Read bounded, regular files only. Discovery can run before dropping root."""
    import stat
    try:
        if path.resolve(strict=True) != path:
            return ""
        fd = os.open(path, os.O_RDONLY | os.O_NONBLOCK | os.O_NOFOLLOW)
        with os.fdopen(fd, "rb") as stream:
            if stat.S_ISREG(os.fstat(fd).st_mode):
                return stream.read(1024 * 1024).decode("utf-8-sig", errors="replace")
    except (OSError, RuntimeError):
        pass
    return ""


def game_port(value):
    text = str(value).strip()
    if re.fullmatch(r"[0-9]{1,5}", text) and 1 <= int(text) <= 65535:
        return str(int(text))
    return ""


def amp_details(game):
    import json
    if len(game.parents) < 3 or game.parents[2].parent.name != "instances":
        return "", ""
    text = metadata_text(game.parents[2] / "GenericModule.kvp")
    fields = dict(line.split("=", 1) for line in text.splitlines()
                  if line.startswith(("App.AppSettings=", "App.Ports=", "App.PrimaryApplicationPortRef=")))

    def parse(key):
        try:
            return json.loads(fields.get(key, ""))
        except (ValueError, RecursionError):
            return None

    settings = parse("App.AppSettings")
    name = settings.get("hostname") if isinstance(settings, dict) else None
    ports = parse("App.Ports")
    ref = fields.get("App.PrimaryApplicationPortRef") or "ServerPort"
    port = ""
    if isinstance(ports, list):
        for item in ports:
            if isinstance(item, dict) and item.get("Ref") == ref:
                port = game_port(item.get("Port"))
                break
    return name if isinstance(name, str) else "", port


def server_details(game, pid):
    name, port = amp_details(game)
    cfg = metadata_text(game / "csgo/cfg/server.cfg")
    cfg_name = cfg_port = ""
    for line in cfg.splitlines():
        match = re.match(r'^\s*"?(hostname|hostport|port)"?\s+(?:"([^"]*)"|([^\s;"]+))', line, re.I)
        if match:
            value = match[2] if match[2] is not None else match[3]
            if match[1].lower() == "hostname":
                cfg_name = value
            else:
                cfg_port = game_port(value)
    name = name or cfg_name
    port = port or cfg_port
    if pid:
        proc = Path("/proc") / pid
        try:
            if os.readlink(proc / "exe").removesuffix(" (deleted)") == str(game / CS2_BINARY):
                args = metadata_text(proc / "cmdline").split("\0")
                for key, value in zip(args, args[1:]):
                    if key.lower() == "+hostname" and value and not value.startswith(("+", "-")):
                        name = value
                    elif key.lower() in ("-port", "+hostport", "+port"):
                        port = game_port(value) or port
        except OSError:
            pass
    name = "".join(ch for ch in name if ch.isprintable()).strip()[:160]
    return name or "Unknown server", port or "?"


def server_label(game, running):
    import pwd
    uid = (game / "csgo").stat().st_uid
    try:
        owner = pwd.getpwuid(uid).pw_name
    except KeyError:
        owner = str(uid)
    state = "RUNNING" if game in running else "CS2-AdvancedAdmin" if (game / "csgo" / CSS / "plugins/CS2-SimpleAdmin/CS2-SimpleAdmin.dll").is_file() else "CS2"
    name, port = server_details(game, running.get(game))
    return f"{state:<7}  :{port:<5}  {name}\n{owner}  {game}"


def choose_game():
    base = Path.cwd()
    for game in (base, base / "game"):
        if (game / "csgo/gameinfo.gi").is_file() and (game / CS2_BINARY).is_file():
            return game.resolve()
    while True:
        print("Looking for CS2 servers in common installation directories...", flush=True)
        running = dict(running_games())
        games = find_servers(search_roots(), running)
        labels = ["Enter a game path manually"]
        candidates = []
        for game in games:
            try:
                labels.append(server_label(game, running))
                candidates.append(game)
            except OSError:
                continue
        if candidates:
            choice = menu("Choose a CS2 server  /  status, port, name", labels, "SERVER SELECTION")
            if choice:
                game = candidates[choice - 1]
                print("Selected:", labels[choice])
                if game in running:
                    print("Stop this server in your manager before continuing.")
                    ask("Press Enter to scan again.")
                    continue
                if ask("Use this installation? [y/N]").lower() in ("y", "yes"):
                    return game
                continue
        else:
            print("No server found in the accessible search locations.")
        while True:
            raw = ask("CS2 game directory or server root (Enter to rescan):").strip("'\"")
            if not raw:
                break
            base = Path(raw).expanduser()
            for game in (base, base / "game"):
                if (game / "csgo/gameinfo.gi").is_file() and (game / CS2_BINARY).is_file():
                    return game.resolve()
            print("Expected csgo/gameinfo.gi and " + CS2_BINARY + " under game.")


def inspect(root):
    states = {}
    for name, markers in MARKERS.items():
        missing = []
        for pattern in markers:
            candidates = root.glob(pattern) if "*" in pattern else [root / pattern]
            if not any(safe(root, p.relative_to(root)).is_file() and p.stat().st_size
                       for p in candidates):
                missing.append(pattern)
        if not missing:
            states[name] = "Detected"
        elif len(missing) == len(markers):
            states[name] = "Not detected"
        else:
            states[name] = "Partial"
            print(f"  Missing for {name}: {', '.join(missing)}")
    for option, rel, transform in REGISTRATIONS:
        try:
            path = safe(root, rel)
            text = path.read_bytes().decode("utf-8-sig") if path.exists() else ""
            states[option] = "Configured" if transform(text) == text else "Needs setup"
        except (ValueError, OSError) as error:
            print(f"  {rel}: {error}")
            states[option] = "Review"
    return states


def terminal():
    if not sys.stdout.isatty() or not sys.stdin.isatty() or os.getenv("TERM", "dumb") == "dumb":
        return None
    try:
        import curses
    except ImportError:
        return None
    return curses


def panel(game, states=None, changes=None):
    """Return None for the line interface. Never approve a write on terminal failure."""
    c = terminal()
    if not c:
        return None

    def draw(win):
        if hasattr(c, "set_escdelay"):
            c.set_escdelay(120)
        try:
            c.curs_set(0)
        except c.error:
            pass
        accent, muted, focus = c.A_BOLD, c.A_NORMAL, c.A_REVERSE
        if c.has_colors() and "NO_COLOR" not in os.environ and c.COLORS >= 8 and c.COLOR_PAIRS >= 4:
            try:
                c.use_default_colors()
                c.init_pair(1, c.COLOR_YELLOW, -1)
                c.init_pair(2, c.COLOR_CYAN, -1)
                c.init_pair(3, c.COLOR_BLACK, c.COLOR_CYAN)
                accent, muted, focus = c.color_pair(1) | c.A_BOLD, c.color_pair(2), c.color_pair(3) | c.A_BOLD
            except c.error:
                pass

        review = changes is not None
        if review:
            rows = [(str(path), "Replace" if (game / "csgo" / path).exists() else "New") for path in changes]
        else:
            rows = list(states.items())
        recommended = [name for name, state in rows if state not in ("Configured", "Detected") or name == OPTIONS[5]]
        chosen = set(recommended)
        custom = False
        pos = offset = 0
        typed = ""
        while True:
            height, width = win.getmaxyx()
            if height < 19 or width < 68:
                return None
            w = min(100, width - 2)
            x = (width - w) // 2

            def put(y, label, style=0):
                win.addnstr(y, x, label, w, style)

            win.erase()
            step = "03   REVIEW" if review else "02   COMPONENTS"
            put(1, " CS2-AdvancedAdmin   /   SERVER SETUP".ljust(w - 18) + step, accent)
            put(2, "=" * (w * (3 if review else 2) // 4), muted)
            put(3, " " + str(game)[-w+3:])
            if review:
                count = sum(status == "Replace" for _, status in rows)
                put(5, f" {len(rows)-count} new files    {count} replacements    Backup before writing", accent)
                put(6, " Review the plan. No server files have changed yet.")
            else:
                put(5, "  [R] Recommended    [C] Custom", muted)
                win.addstr(5, x + (20 if custom else 1), " [C] Custom " if custom else " [R] Recommended ", focus)
                put(6, " Select components to verify or configure." if custom else
                    " Verify packages and configure missing registrations.")
            put(8, (" STATUS".ljust(17) + ("FILE" if review else "COMPONENT")), muted)
            limit = height - 12
            offset = max(0, min(pos, max(offset, pos - limit + 1)))
            for index in range(offset, min(offset + limit, len(rows))):
                name, state = rows[index]
                marker = "" if review else ("[x] " if name in chosen else "[ ] ")
                room = w - 18 - len(marker)
                name = "".join(ch if ch.isprintable() else "?" for ch in name)
                short = name if len(name) <= room else "..." + name[3-room:]
                line = (" " + state).ljust(17) + marker + short
                put(9 + index - offset, line.ljust(w), focus if index == pos else
                    accent if state in ("Review", "Partial", "Replace") else c.A_NORMAL)
            if review:
                hint = " Type INSTALL to apply   > " + typed
                keys = " Up/Down  PgUp/PgDn   |   Esc/Q cancel"
            else:
                hint = f" {len(chosen)} selected   /   Detected files still need verification."
                keys = " Up/Down   Tab mode   Space toggle   Enter continue   Q quit"
            put(height - 3, hint, accent)
            put(height - 2, keys, muted)
            win.refresh()
            key = win.getch()
            if key in (27, ord("q"), ord("Q")):
                raise EOFError
            if key in (c.KEY_UP, c.KEY_DOWN, c.KEY_PPAGE, c.KEY_NPAGE):
                delta = {c.KEY_UP: -1, c.KEY_DOWN: 1, c.KEY_PPAGE: -limit, c.KEY_NPAGE: limit}
                pos = max(0, min(len(rows)-1, pos + delta[key]))
            elif key in (10, 13, c.KEY_ENTER):
                if review and typed == "INSTALL":
                    return True
                if not review and chosen:
                    return [name for name, _ in rows if name in chosen]
                c.beep()
            elif review:
                if key in (8, 127, c.KEY_BACKSPACE):
                    typed = typed[:-1]
                elif 32 <= key <= 126 and len(typed) < 12:
                    typed += chr(key)
            elif key in (9, ord("r"), ord("R"), ord("c"), ord("C")):
                custom = not custom if key == 9 else key in (ord("c"), ord("C"))
                chosen = set() if custom else set(recommended)
            elif key == 32:
                custom = True
                chosen.symmetric_difference_update([rows[pos][0]])

    try:
        return c.wrapper(draw)
    except c.error:
        return None


def heading(step, title):
    print(f"\n  CS2-AdvancedAdmin   /   {step:02d} of 04   {title}")
    print("  " + "-" * 54)


def select(states, game=None):
    if game is not None:
        result = panel(game, states)
        if result is not None:
            return result
    print("\nServer scan                   Target packages and settings")
    for name, state in states.items():
        print(f"  {state:<26} {name}")
    print("\nDetected means key files exist. Selected packages are verified against downloads.")
    print("Recommended keeps detected dependencies, verifies AdvancedAdmin and moves the CS2-AdvancedAdmin item from client-only to server and clients.")
    while True:
        mode = ask("[Enter/R] Recommended   [C] Custom   [Q] Quit:").lower()
        if mode in ("", "r"):
            return [name for name in OPTIONS if states[name] not in ("Configured", "Detected") or name == OPTIONS[5]]
        if mode != "c":
            print("Press Enter for Recommended or C to choose components.")
            continue
        for number, name in enumerate(OPTIONS, 1):
            print(f"  {number}. {name} [{states[name]}]")
        while True:
            ids = ask("Component numbers (e.g. 3,5) or B to go back:").replace(",", " ").split()
            if len(ids) == 1 and ids[0].lower() == "b":
                break
            if ids and set(ids) <= set(map(str, range(1, len(OPTIONS) + 1))):
                return [name for i, name in enumerate(OPTIONS, 1) if str(i) in ids]
            print("Invalid component numbers. Please try again.")


def register(text):
    if re.search(r'(?im)^[ \t]*"?Game"?[ \t]+"?csgo[/\\]addons[/\\]metamod[/\\]?"?(?=[ \t\r\n]|$)', text):
        return text
    match = re.search(r'(?im)^([ \t]*)"?Game"?[ \t]+"?csgo"?(?=[ \t\r\n]|$)', text)
    if not match:
        raise ValueError("Cannot locate Game csgo in gameinfo.gi. Check SearchPaths.")
    line = match[1] + "Game\tcsgo/addons/metamod" + newline(text)
    return text[:match.start()] + line + text[match.start():]


def newline(text):
    return "\r\n" if "\r\n" in text else "\n"


def timers(text):
    """Refuse ambiguous or compound lines instead of rewriting custom commands."""
    key = "sv_hibernate_when_empty"
    matches = list(re.finditer(r'(?im)^[ \t]*"?sv_hibernate_when_empty\b[^\r\n]*', text))
    if not matches:
        nl = newline(text)
        return text + (nl if text and not text.endswith("\n") else "") + key + " 0" + nl
    line = matches[0]
    value = re.fullmatch(r'([ \t]*sv_hibernate_when_empty[ \t]+)"?([01]|true|false)"?([ \t]*(?://.*)?)', line[0], re.I)
    if len(matches) != 1 or not value:
        raise ValueError("Check sv_hibernate_when_empty in cfg/server.cfg.")
    if value[2].lower() in ("0", "false"):
        return text
    return text[:line.start()] + value[1] + "0" + value[3] + text[line.end():]


PROFILES = {
    "preserve": {},
    **{name: {
        "mm_extra_addons_timeout": 15,
        "mm_addon_connection_timeout": 60,
        "mm_addon_mount_download": 1,
        "mm_cache_clients_with_addons": int(name == "production"),
        "mm_cache_clients_duration": 3600 if name == "production" else 0,
        "mm_block_disconnect_messages": 1,
        "mm_addon_debug": int(name == "development"),
    } for name in ("production", "development")},
}


def configure(text, profile):
    if profile != "preserve" and any(";" in line.split("//", 1)[0] for line in text.splitlines()):
        raise ValueError(f"Review compound commands in {CFG} before applying a profile.")
    text = workshop(text)
    for key, value in PROFILES[profile].items():
        lines = list(re.finditer(r'(?im)^[ \t]*"?' + key + r'\b[^\r\n]*', text))
        if not lines:
            nl = newline(text)
            text += (nl if text and not text.endswith("\n") else "") + f"{key} {value}" + nl
            continue
        match = re.fullmatch(r'([ \t]*\w+[ \t]+)("?)[0-9]+(?:\.[0-9]+)?\2([ \t]*(?://.*)?)', lines[0][0])
        if len(lines) != 1 or not match:
            raise ValueError(f"Ambiguous {key} in {CFG}. Review it manually.")
        prefix, quote, suffix = match.groups()
        text = text[:lines[0].start()] + f"{prefix}{quote}{value}{quote}{suffix}" + text[lines[0].end():]
    return text


def choose_profile():
    return list(PROFILES)[menu("Choose settings shared by ALL addons on this server", [
        "Preserve     Keep settings, register the Panorama item only",
        "Production   Download on mount, cache clients for 1 hour, debug off",
        "Development  Download on mount, no client cache, debug on",
    ], "MULTIADDONMANAGER")]


def runtime_checks(log, pid):
    # Only use the latest plugin generation. Never echo log lines or player data.
    marker = "Finished loading plugin CS2-SimpleAdmin ("
    start = log.rfind(marker)
    session = log[max(start, 0):]
    health = re.findall(r"AdvancedAdmin health pid=(\d+) ready=(True|False) hud=(idle|spawned|invalid)", session)
    current = health[-1] if health and health[-1][0] == str(pid) else None
    errors = re.findall(r"(?im)^.*(?:AdvancedAdmin Panorama failed|Failed to close AdvancedAdmin|"
                        r"Failed to (?:load|initialize) plugin .*SimpleAdmin|"
                        r"\[(?:ERRO?R?|FAIL|FATAL|CRIT)\].*(?:SimpleAdmin|AdvancedAdmin)).*$", session)
    return [
        (start >= 0 and current is not None, "AdvancedAdmin loaded in this process"),
        (current is not None and current[1] == "True", "Server ready"),
        ("Admin cache initialized" in session and "Loaded admins!" in session, "Admin cache and permissions"),
        (not errors, f"Admin / HUD errors in log window: {len(errors)}"),
        (current is not None and current[2] != "invalid",
         "Last reported HUD: " + (current[2] if current else "unknown") + " (idle until first use)"),
    ]


def tail(path):
    with path.open("rb") as stream:
        stream.seek(max(0, path.stat().st_size - 4 * 1024 * 1024))
        return stream.read().decode("utf-8", "replace")


def loader_ok(output):
    pending = set()
    for line in output.splitlines():
        if re.search(r"Failed to lookup (?:the )?(?:signature|vtable)|Failed to load (?:plugin|addon)", line, re.I):
            return False
        if "[MultiAddonManager]" not in line:
            continue
        failed = re.search(r"Addon download for (\d+) failed to start", line)
        retry = re.search(r"Addon download started for (\d+)|Addon (\d+) downloaded successfully", line)
        if failed:
            pending.add(failed[1])
        elif retry:
            pending.discard(retry[1] or retry[2])
        elif re.search("failed|panic", line, re.I):
            return False
    return not pending


def navigation_icons(index):
    return all(b"\0" + icon + b"\0" in index for icon in (b"back", b"home"))


def mounted(output):
    return bool(re.search(r"(?m)^\[MultiAddonManager\] Adding search path: .*/" + ITEM +
                          r"(?:/" + ITEM + r"(?:_dir)?\.vpk)?[ \t\r]*$", output))


def doctor(game, profile=None, console=None):
    import json
    root = game / "csgo"
    checks = []
    for option, state in inspect(root).items():
        name = option.split()[0] if option in PACKAGES else option
        checks.append((state in ("Configured", "Detected"), f"{name} [{state}]"))
    try:
        manifest = safe(root, CSS + "api/CounterStrikeSharp.API.deps.json")
        libs = json.loads(manifest.read_bytes())["libraries"]
        version = next(k.split("/")[1] for k in libs if k.startswith("CounterStrikeSharp.API/"))
        checks.append((tuple(map(int, version.split("."))) >= (1, 0, 381), "CSS API " + version))
    except (OSError, ValueError, KeyError, TypeError, StopIteration):
        checks.append((False, "Cannot verify CSS API >= 1.0.381"))
    try:
        text = safe(root, CFG).read_bytes().decode("utf-8-sig")
        matches = [p for p in ("production", "development") if configure(text, p) == text]
        checks.append((profile in (None, "preserve") or profile in matches,
                       "Shared settings: " + (matches or ["custom"])[0] + " (expected " + (profile or "any") + ")"))
    except (OSError, ValueError):
        checks.append((False, "Review " + CFG))
    folder = Path(CS2_BINARY).parent / "steamapps/workshop/content/730" / ITEM
    directory = safe(game, folder / (ITEM + "_dir.vpk"))
    content = safe(game, folder / (ITEM + "_000.vpk"))
    index = directory.read_bytes() if directory.is_file() else b""
    if index and not navigation_icons(index):
        print("WARN  Workshop item lacks navigation icons. Check the version delivered by Steam.")
    checks.append((b"advanced_admin" in index
                   and content.is_file() and content.stat().st_size > 0, "Panorama Workshop VPKs " + ITEM))
    pid = dict(running_games()).get(game)
    checks.append((bool(pid), "Running CS2 process"))
    logs = sorted((root / CSS / "logs").glob("log-all*.txt"), reverse=True)
    log = "\n".join(tail(safe(root, path.relative_to(root))) for path in reversed(logs[:2]))
    checks.extend(runtime_checks(log, pid))
    if console:
        output = tail(console)
        checks.append((mounted(output),
            "Workshop mounted in supplied console log"))
        checks.append((loader_ok(output), "No unresolved loader or signature failures in supplied console log"))
    else:
        print("INFO  Supply --console-log FILE for engine loader and Workshop mount checks.")
    for passed, label in checks:
        print("OK    " if passed else "FAIL  ", label)
    print("Verify css_aa_status and !admin in game. Log checks cover the last 4 MiB per file (two latest CSS logs).")
    return 0 if all(passed for passed, _ in checks) else 1


def workshop(text):
    """Mount Panorama for server and clients, retaining unrelated items."""
    target = "mm_extra_addons"
    for key in ("mm_client_extra_addons", target):
        lines = list(re.finditer(r'(?im)^[ \t]*"?' + key + r'\b[^\r\n]*', text))
        if not lines:
            if key == target:
                nl = newline(text)
                text += (nl if text and not text.endswith("\n") else "") + key + ' "' + ITEM + '"' + nl
            continue
        match = re.fullmatch(r'([ \t]*\w+[ \t]+)("[0-9, \t]*"|[0-9,]+)([ \t]*(?://.*)?)', lines[0][0])
        if len(lines) != 1 or not match:
            raise ValueError("Ambiguous " + key + " in " + CFG + ". Review it manually.")
        ids = [v.strip() for v in match[2].strip('"').split(",") if v.strip()]
        if ids.count(ITEM) == int(key == target):
            continue
        ids = [v for v in ids if v != ITEM]
        if key == target:
            ids.append(ITEM)
        text = (text[:lines[0].start()] + match[1] + '"' + ",".join(ids) +
                '"' + match[3] + text[lines[0].end():])
    return text


MM = tuple(Path("addons/metamod/bin/linuxsteamrt64") / file
           for file in ("libserver.so", "metamod.2.cs2.so"))


MARKERS = {
    OPTIONS[0]: tuple(map(str, MM)),
    OPTIONS[1]: ("addons/metamod/counterstrikesharp.vdf",
                 CSS + "bin/linuxsteamrt64/counterstrikesharp.so",
                 CSS + "api/CounterStrikeSharp.API.dll",
                 CSS + "dotnet/host/fxr/10.*/libhostfxr.so",
                 CSS + "dotnet/shared/Microsoft.NETCore.App/10.*/libcoreclr.so"),
    OPTIONS[2]: (CSS + "shared/AnyBaseLib/AnyBaseLib.dll",),
    OPTIONS[3]: ("addons/metamod/multiaddonmanager.vdf",
                 "addons/multiaddonmanager/bin/multiaddonmanager.so"),
    OPTIONS[4]: (CSS + "plugins/PlayerSettings/PlayerSettings.dll",
                 CSS + "shared/PlayerSettingsApi/PlayerSettingsApi.dll"),
    OPTIONS[5]: (CSS + "plugins/CS2-SimpleAdmin/CS2-SimpleAdmin.dll",
                 CSS + "shared/CS2-SimpleAdminApi/CS2-SimpleAdminApi.dll",
                 CSS + "plugins/CS2-SimpleAdmin_ServerBotManager/CS2-SimpleAdmin_ServerBotManager.dll"),
}
REGISTRATIONS = ((OPTIONS[6], "gameinfo.gi", register), (OPTIONS[7], CFG, workshop),
                 (OPTIONS[8], "cfg/server.cfg", timers))


# Exact changed files from the last Panorama preview. Unknown installations require manual migration.
PREVIEW = {
    "addons/counterstrikesharp/plugins/CS2-SimpleAdmin/CS2-SimpleAdmin.dll":
        "62ec303247ad76cde653f5cec41e3e3d6d3ba3fef667321303f3db8d168fab7d",
    "addons/counterstrikesharp/plugins/CS2-SimpleAdmin/CS2-SimpleAdminApi.dll":
        "002f0a1ad32f3bb1c483eee6efa73cf75b026e2ac6bfaac7fda727b3a5a4b982",
    "addons/counterstrikesharp/plugins/CS2-SimpleAdmin_FunCommands/CS2-SimpleAdmin_FunCommands.dll":
        "d028b3f641f6bef1b7838347ab06c0e3bbd051acf67088b5807a05bf96cd2b64",
    "addons/counterstrikesharp/plugins/CS2-SimpleAdmin_ServerBotManager/CS2-SimpleAdmin_ServerBotManager.dll":
        "546430703606ad88d2179b19dd0d03eacfe6ca7a732b0ad408dd4eac23dbc28c",
    "addons/counterstrikesharp/plugins/CS2-SimpleAdmin_ServerBotManager/CS2-SimpleAdminApi.dll":
        "002f0a1ad32f3bb1c483eee6efa73cf75b026e2ac6bfaac7fda727b3a5a4b982",
    "addons/counterstrikesharp/plugins/CS2-SimpleAdmin_StealthModule/CS2-SimpleAdmin_StealthModule.dll":
        "d1989dea3b4d031b76390f3a7594a47c01700c271312e6c4bbd5f909523b089a",
    "addons/counterstrikesharp/shared/CS2-SimpleAdminApi/CS2-SimpleAdminApi.dll":
        "002f0a1ad32f3bb1c483eee6efa73cf75b026e2ac6bfaac7fda727b3a5a4b982",
}


def preview_file(root, rel):
    digest = PREVIEW.get(rel.as_posix())
    if not digest:
        return False
    allowed = {digest}
    if rel.as_posix() == CSS + "plugins/CS2-SimpleAdmin/CS2-SimpleAdmin.dll":
        allowed.add("99d90eb3e52919a8def5c2b678d3a5f22c1ff633775dd12988b68bbfd10008e6")  # 2.0.0
    return hashlib.sha256(safe(root, rel).read_bytes()).hexdigest() in allowed


def prepare(root, stage, name, states):
    """Compare one whole package before admitting any files to the install plan."""
    candidate = stage.parent / "candidate"
    candidate.mkdir()
    try:
        unpack(name, candidate)
        for pattern in MARKERS[name]:
            if not any(path.is_file() for path in candidate.glob(pattern)):
                raise ValueError("Package missing " + pattern)
        conflicts = []
        missing = []
        for src in sorted(candidate.rglob("*")):
            if not src.is_file():
                continue
            rel = src.relative_to(candidate)
            dest = safe(root, rel)
            if not dest.exists():
                missing.append(rel)
            elif src.read_bytes() != dest.read_bytes() and (
                    dest.suffix in (".dll", ".so", ".vdf") or
                    dest.name.endswith((".deps.json", ".runtimeconfig.json"))):
                conflicts.append(rel)
        if name == OPTIONS[1]:
            # Runtime version directories differ even when no filenames collide.
            for pattern in MARKERS[name][-2:]:
                for existing in root.glob(pattern.replace("10.*", "*")):
                    rel = existing.relative_to(root)
                    if not (candidate / rel).exists():
                        conflicts.append(rel)
        if name == OPTIONS[5] and conflicts and not missing and all(preview_file(root, rel) for rel in conflicts):
            print("Recognized earlier Panorama build. Backing up and upgrading verified binaries on confirmation.")
            shutil.copytree(candidate, stage, dirs_exist_ok=True, copy_function=os.link)
            return "stage"
        if conflicts and name != OPTIONS[0]:
            print(f"\n{name}: {len(conflicts)} different binaries, runtimes or loaders.")
            for rel in conflicts[:3]:
                print("  ", rel)
            if name == OPTIONS[1]:
                print("Check meta list and css_plugins list. CS2-AdvancedAdmin needs CounterStrikeSharp 1.0.381+ with .NET 10.")
            if name == OPTIONS[5]:
                raise ValueError("Existing admin installation differs. Follow MANUAL.md for a clean migration.")
            print("Setup will not mix builds. Verify compatibility before keeping this package.")
            if states[name] != "Detected":
                raise ValueError("Incomplete component. Repair it separately before continuing.")
            if ask("Type KEEP to skip the entire package or Enter to cancel:") != "KEEP":
                raise EOFError
            print("Skipped:", name)
            return "skip"
        if not missing and not conflicts:
            print("No changes needed:", name)
            return "unchanged"
        print(f"  {len(missing)} missing files, {len(conflicts)} conflicting files.")
        shutil.copytree(candidate, stage, dirs_exist_ok=True, copy_function=os.link)
        return "stage"
    finally:
        shutil.rmtree(candidate)


def unpack(name, stage):
    url, digest, prefix = PACKAGES[name]
    print("Downloading and verifying", name, flush=True)
    package = stage.parent / "download"
    subprocess.run(["curl", "-q", "-fsSL", "--proto", "=https", "--retry", "3",
                    "--connect-timeout", "15", "--max-time", "300", "-o", str(package), url], check=True)
    if hashlib.sha256(package.read_bytes()).hexdigest() != digest:
        raise ValueError("SHA-256 mismatch for " + name)

    def save(path, source):
        if name == OPTIONS[0] and Path(path) not in MM:
            source.close()
            return
        if (path.startswith("/") or ".." in Path(path).parts or "\\" in path
                or not path.isprintable() or not path.removeprefix("./").startswith(("addons/", "cfg/"))):
            raise ValueError("Unsafe archive path")
        target = stage / prefix / path
        target.parent.mkdir(parents=True, exist_ok=True)
        with source, target.open("xb") as out:
            shutil.copyfileobj(source, out)

    if url.endswith(".zip"):
        with zipfile.ZipFile(package) as archive:
            for entry in archive.infolist():
                if not entry.is_dir():
                    save(entry.filename, archive.open(entry))
    else:
        with tarfile.open(package) as archive:
            for entry in archive:
                if entry.isfile():
                    save(entry.name, archive.extractfile(entry))
    package.unlink()


def safe(root, rel):
    path = root / rel
    if path.resolve() != path:
        raise ValueError(f"Refusing a symbolic link at {path}")
    if path.exists() and not path.is_file():
        raise ValueError(f"Expected a regular file at {path}")
    return path


def plan(root, stage, selected, profile="preserve"):
    edits = {}
    for option, rel, transform in REGISTRATIONS:
        if option in selected:
            dest = safe(root, rel)
            source = stage / rel
            old = dest if dest.exists() else source
            data = old.read_bytes() if old.exists() else b""
            source.parent.mkdir(parents=True, exist_ok=True)
            text = data.decode("utf-8-sig")
            updated = configure(text, profile) if rel == CFG else transform(text)
            source.write_bytes(updated.encode(
                "utf-8-sig" if data.startswith(b"\xef\xbb\xbf") else "utf-8"))
            edits[Path(rel)] = option
    if OPTIONS[0] in selected:
        if not all((stage / rel).is_file() for rel in MM):
            raise ValueError("Missing CS2 Metamod files in download. No server files changed.")
        existing = [rel for rel in MM if safe(root, rel).exists()]
        if any((root / rel).read_bytes() != (stage / rel).read_bytes() for rel in existing):
            print("Existing Metamod files differ from the recommended CS2 build.")
            if len(existing) == 2:
                print("Keep only if you have verified Metamod 2.x with meta version.")
                if ask("Keep existing Metamod? [y/N]").lower() in ("y", "yes"):
                    for rel in MM:
                        (stage / rel).unlink()
                    existing = []
            if existing:
                if ask("Back up and replace the CS2 Metamod pair? Type REPLACE:") != "REPLACE":
                    raise EOFError
                edits.update(dict.fromkeys(MM))
    changes = []
    for src in sorted(stage.rglob("*")):
        if not src.is_file():
            continue
        rel = src.relative_to(stage)
        dest = safe(root, rel)
        if dest.exists():
            if src.read_bytes() == dest.read_bytes():
                continue
            if rel not in edits and not (OPTIONS[5] in selected and preview_file(root, rel)):
                if dest.suffix in (".dll", ".so", ".vdf"):
                    raise ValueError(f"No server files changed. Different binary or loader at {dest}. Use Custom and skip that package.")
                print("Keeping existing", rel)
                continue
            print("Edit", rel)
        changes.append(rel)
    return changes


def install(root, stage, changes):
    backup = Path(tempfile.mkdtemp(prefix=".advancedadmin-backup-", dir=root.parent))
    print("Backup and file list:", backup)
    created = []
    replaced = []
    directories = []
    for rel in changes:
        dest = safe(root, rel)
        if dest.exists():
            copy = backup / rel
            copy.parent.mkdir(parents=True, exist_ok=True)
            shutil.copy2(dest, copy)
            if dest.stat().st_uid != os.geteuid():
                raise ValueError(f"Run as the owner of {dest}")
    (backup / "new-files.txt").write_text("".join(
        str(rel) + "\n" for rel in changes if not (backup / rel).exists()))
    try:
        for rel in changes:
            dest = safe(root, rel)
            for parent in reversed(dest.parents):
                if not parent.exists():
                    parent.mkdir()
                    directories.append(parent)
            if (backup / rel).exists():
                if dest.read_bytes() != (backup / rel).read_bytes():
                    raise ValueError(f"File changed during setup: {dest}")
                shutil.copymode(dest, stage / rel)
                original = stage.parent / "originals" / rel
                original.parent.mkdir(parents=True, exist_ok=True)
                os.link(dest, original)
                replaced.append(rel)
                os.replace(stage / rel, dest)
            else:
                os.link(stage / rel, dest)
                created.append(rel)
    except BaseException:
        print("Rolling back file changes...")
        failures = []

        def undo(action, *args):
            try:
                action(*args)
            except OSError as error:
                failures.append(str(error))

        for rel in reversed(created):
            undo(os.unlink, root / rel)
        for rel in reversed(replaced):
            undo(os.replace, stage.parent / "originals" / rel, root / rel)
        for directory in reversed(directories):
            undo(os.rmdir, directory)
        if failures:
            print("Rollback incomplete. Keep CS2 stopped. Recovery files:", backup)
            print(*failures, sep="\n")
        else:
            print("Rollback complete. Server files restored.")
        raise


def check_stopped(game):
    for active, pid in running_games():
        if active == game:
            raise ValueError(f"Stop CS2 (PID {pid}) before setup.")


def assume_owner(game):
    import pwd
    root = game / "csgo"
    if root.is_symlink() or not root.is_dir():
        raise ValueError("Expected a real csgo directory.")
    target = root.stat()
    owner = pwd.getpwuid(target.st_uid)
    print(f"Server owner: {owner.pw_name} (UID {owner.pw_uid})")
    if not owner.pw_uid:
        raise ValueError("The csgo directory belongs to root. Assign it to a dedicated account first.")
    if os.geteuid() != owner.pw_uid:
        if os.geteuid():
            raise ValueError(f"Run setup as {owner.pw_name} or use sudo sh for the launcher.")
        if ask(f"Continue as {owner.pw_name}? [y/N]").lower() not in ("y", "yes"):
            raise EOFError
        os.initgroups(owner.pw_name, owner.pw_gid)
        os.setgid(owner.pw_gid)
        os.setuid(owner.pw_uid)
        terminal_env = {k: os.environ[k] for k in ("TERM", "NO_COLOR") if k in os.environ}
        os.environ.clear()
        os.environ.update(terminal_env)
        os.environ.update(HOME=owner.pw_dir, USER=owner.pw_name, LOGNAME=owner.pw_name,
                          PATH="/usr/local/bin:/usr/bin:/bin", LANG="C.UTF-8")
        os.umask(0o022)
        tempfile.tempdir = None
    if (os.getuid() != owner.pw_uid or os.geteuid() != owner.pw_uid or root.resolve() != root or
            not os.path.samestat(root.stat(), target) or not os.access(game, os.W_OK)):
        raise ValueError("Check the server owner's access to the game directory.")
    os.chdir(game)


def menu(title, labels, section="ADMIN ACCESS"):
    """Choose one entry. The first entry is the safe default."""
    c = terminal()

    def draw(win):
        pos = 0
        if hasattr(c, "set_escdelay"):
            c.set_escdelay(120)
        while True:
            h, w = win.getmaxyx()
            if h < 10 or w < 60:
                return None
            win.erase()
            width = min(w - 4, 92)
            left = (w - width) // 2
            win.addnstr(1, left, "CS2-AdvancedAdmin    /    " + section, width, c.A_BOLD)
            win.addnstr(3, left, title, width, c.A_BOLD)
            lines = 2 if section == "SERVER SELECTION" else 1
            count = (h - 7) // lines
            start = max(0, pos - count + 1)
            for i, label in enumerate(labels[start:start + count]):
                active = start + i == pos
                main, _, detail = label.partition("\n")
                row = 5 + i * lines
                if len(main) > width - 3:
                    main = main[:width - 6] + "..."
                win.addnstr(row, left, ((" > " if active else "   ") + main).ljust(width),
                            width, c.A_REVERSE if active else c.A_NORMAL)
                if detail:
                    if len(detail) > width - 3:
                        detail = detail[:12] + "..." + detail[-(width - 18):]
                    win.addnstr(row + 1, left, "   " + detail, width, c.A_DIM)
            win.addnstr(h - 2, left, "Up/Down   Enter select   Esc/Q back", width)
            win.refresh()
            key = win.getch()
            if key in (27, ord("q"), ord("Q")):
                if section == "SERVER SELECTION":
                    raise EOFError
                return 0
            if key in (10, 13, c.KEY_ENTER):
                return pos
            if key in (c.KEY_DOWN, 9, c.KEY_UP):
                pos = (pos + (-1 if key == c.KEY_UP else 1)) % len(labels)

    if c:
        try:
            choice = c.wrapper(draw)
            if choice is not None:
                return choice
        except c.error:
            pass
    print("\n" + title)
    for i, label in enumerate(labels):
        print(f"  {i}  " + label.replace("\n", "\n     "))
    while True:
        raw = ask("Choice [0]:") or "0"
        if raw in map(str, range(len(labels))):
            return int(raw)


def main():
    import argparse
    parser = argparse.ArgumentParser(prog="setup.sh")
    parser.add_argument("command", nargs="?", choices=["install", "doctor"], default="install")
    parser.add_argument("--game", type=Path, help="CS2 game directory or server root")
    parser.add_argument("--profile", choices=PROFILES, type=str.lower)
    parser.add_argument("--console-log", type=Path, help="Current server console log for doctor")
    args = parser.parse_args()
    base = (args.game or Path.cwd()).expanduser().resolve()
    if args.command == "doctor":
        game = base / "game" if (base / "game" / CS2_BINARY).is_file() else base
        if not (game / CS2_BINARY).is_file() or not (game / "csgo/gameinfo.gi").is_file():
            parser.error("Pass --game /path/to/game")
        sys.exit(doctor(game, args.profile, args.console_log))
    if args.console_log:
        parser.error("--console-log is only valid for doctor")
    if args.game and not any((g / CS2_BINARY).is_file() and (g / "csgo/gameinfo.gi").is_file()
                             for g in (base, base / "game")):
        parser.error("Invalid --game directory")
    os.chdir(base)
    sys.stdin = open("/dev/tty", "r")
    if sys.platform != "linux" or platform.machine() != "x86_64":
        raise ValueError("This installer requires Linux x86-64.")
    heading(1, "Locate server")
    print("Enter q to quit. Stop the CS2 server before installing.")
    game = choose_game()
    root = game / "csgo"
    print("Game directory:", game)
    assume_owner(game)
    lock = os.open(game, os.O_RDONLY)
    fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
    check_stopped(game)
    import json
    manifest = safe(root, CSS + "api/CounterStrikeSharp.API.deps.json")
    if manifest.exists():
        libraries = json.loads(manifest.read_bytes())["libraries"]
        version = next((name.split("/")[1] for name in libraries if name.startswith("CounterStrikeSharp.API/")), "")
        if not re.fullmatch(r"[0-9]+[.][0-9]+[.][0-9]+", version) or tuple(map(int, version.split("."))) < (1, 0, 381):
            raise ValueError("Update CounterStrikeSharp to 1.0.381+ before installation.")
    states = inspect(root)
    if states[OPTIONS[1]] == "Detected" and not manifest.is_file():
        raise ValueError("Cannot verify the installed CounterStrikeSharp version.")
    heading(2, "Verify components")
    profile = args.profile or choose_profile()
    if profile != "preserve":
        states[OPTIONS[7]] = "Needs setup"
    selected = select(states, game)
    print("MultiAddonManager profile:", profile, "(shared by all addons)")
    for key, value in PROFILES[profile].items():
        print(f"  {key} {value}")
    for name, state in states.items():
        if state == "Review" or (name not in selected and state not in ("Configured", "Detected")):
            raise ValueError("Resolve missing or ambiguous component: " + name)
    if OPTIONS[5] not in selected:
        raise ValueError("Include AdvancedAdmin to verify the installed plugin.")
    print("Selected for", game, *selected, sep="\n  ")
    print("Existing plugin configuration, admins and unrelated Workshop IDs are preserved.")
    if OPTIONS[8] in selected:
        print("Sets sv_hibernate_when_empty 0 in cfg/server.cfg. Empty servers may use more CPU.")
    if ask("Server stopped and ready to download? [y/N]").lower() not in ("y", "yes"):
        raise EOFError
    with tempfile.TemporaryDirectory(dir=game, prefix=".advancedadmin-stage-") as tmp:
        stage = Path(tmp) / "files"
        planned = []
        for index, name in enumerate(selected, 1):
            print(f"\n  [{index}/{len(selected)}] {name}", flush=True)
            action = prepare(root, stage, name, states) if name in PACKAGES else "stage"
            if action == "stage":
                planned.append(name)
        changes = plan(root, stage, planned, profile)
        if changes:
            heading(3, "Review changes")
            if panel(game, changes=changes) is None and ask(f"Apply {len(changes)} file changes? Type INSTALL to confirm:") != "INSTALL":
                raise EOFError
            check_stopped(game)
            install(root, stage, changes)
            print("Installation complete.")
        else:
            print("No changes needed.")
    heading(4, "Start and verify")
    print("Start CS2 and check meta list, css_plugins list, css_aa_status and mm_extra_addons.")
    print("Use !admin with @css/generic or @css/root. See MANUAL.md for access and rollback.")


def interrupt(*_):
    raise KeyboardInterrupt


if __name__ == "__main__":
    try:
        signal.signal(signal.SIGHUP, interrupt)
        signal.signal(signal.SIGTERM, interrupt)
        if sys.version_info < (3, 9):
            raise ValueError("Python 3.9 or later is required.")
        main()
    except (EOFError, KeyboardInterrupt):
        sys.exit("\nSetup cancelled.")
    except Exception as error:
        sys.exit(f"Setup failed: {error}")
