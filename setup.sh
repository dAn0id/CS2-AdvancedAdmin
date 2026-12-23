#!/bin/sh
# CS2-AdvancedAdmin Linux bootstrap. Only the package manager may run with elevated privileges.
set -eu

fail() { printf 'CS2-AdvancedAdmin setup: %s\n' "$*" >&2; exit 1; }
[ "$(uname -sm)" = "Linux x86_64" ] || fail "A Linux x86-64 server is required."
[ -t 0 ] && [ -t 1 ] || fail "Run from an interactive SSH terminal using the README command."
command -v curl >/dev/null || fail "Install curl and ca-certificates first."

find_python() {
    for py in python3 python3.14 python3.13 python3.12 python3.11 python3.10 python3.9; do
        if command -v "$py" >/dev/null && "$py" -I -c 'import sys, fcntl, hashlib, tarfile, zipfile; sys.exit(sys.version_info < (3, 9))' 2>/dev/null; then
            return 0
        fi
    done
    return 1
}

printf '\n  CS2-AdvancedAdmin   /   Linux x64   /   Preflight\n\n'
if ! find_python; then
    pkg=python3
    if command -v apt-get >/dev/null; then manager=apt-get
    elif command -v dnf >/dev/null; then manager=dnf
    elif command -v pacman >/dev/null; then manager=pacman; pkg=python
    elif command -v zypper >/dev/null; then manager=zypper
    else fail "Install Python 3.9 or newer with your distribution's package manager and retry."
    fi
    elevate=
    if [ "$(id -u)" != 0 ]; then
        command -v sudo >/dev/null || fail "Ask the host administrator to install Python 3.9 or newer."
        elevate=sudo
    fi
    printf '  Python 3.9+ required. Install %s with %s%s? [y/N] ' "$pkg" "${elevate:+sudo }" "$manager"
    read -r answer || exit 1
    case "$answer" in y|Y|yes|YES|Yes) ;; *) fail "Cancelled before package installation." ;; esac
    case "$manager" in
        apt-get) $elevate apt-get update && $elevate apt-get install python3 || fail "Could not install Python." ;;
        pacman) $elevate pacman -S --needed python ;;
        *) $elevate "$manager" install "$pkg" ;;
    esac
    hash -r
    find_python || fail "Python is still unavailable or too old. Install Python 3.9+ and retry."
fi
printf '  Using %s as %s\n' "$("$py" -I --version)" "$(id -un)"
wizard=$(curl --proto '=https' --proto-redir '=https' -fsSL --retry 2 --max-time 60 https://raw.githubusercontent.com/dAn0id/CS2-AdvancedAdmin/4af4635c4af35d79ce5de58b352a65ac87e55698/setup.py) || fail "Wizard download failed."
[ -n "$wizard" ] || fail "Empty wizard download."
actual=$(printf '%s\n' "$wizard" | sha256sum)
[ "${actual%% *}" = "470e98682e6cfe5a634e2164331fb3b8d53cac1e9afc59d3a8e1652f75c8ce84" ] || fail "Installer checksum mismatch."
exec "$py" -I -c "$wizard"
