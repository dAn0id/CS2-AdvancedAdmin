# CS2-AdvancedAdmin · Panorama Edition

Moderate players, change match settings and manage bots from a single in-game menu. Type `!admin` in CS2 chat to open it.

**[Download](https://github.com/dAn0id/CS2-AdvancedAdmin/releases/latest)** · **[Wiki](https://github.com/dAn0id/CS2-AdvancedAdmin/wiki)** · [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3861642963) · [Deutsche Anleitung](MANUAL.md)

[![Panorama overview on Dust II showing player, server, admin, bot and practice controls](docs/screenshots/overview.jpg)](https://github.com/dAn0id/CS2-AdvancedAdmin/wiki)

[Manage Players](https://github.com/dAn0id/CS2-AdvancedAdmin/wiki/Players) · [Advanced Server](https://github.com/dAn0id/CS2-AdvancedAdmin/wiki/Server) · [Bot Management](https://github.com/dAn0id/CS2-AdvancedAdmin/wiki/Bots) · [Fun Commands](https://github.com/dAn0id/CS2-AdvancedAdmin/wiki/Players#fun-commands) · [All screenshots](docs/screenshots)

**Manage Server → Change Map** groups installed maps by mode and lists Workshop maps separately. [Configure discovery](MANUAL.md#mapverwaltung).

## Linux x64 installer

Use the **full bundle** for Panorama. The standalone ServerBotManager keeps the host plugin’s menus. Already running SimpleAdmin? Read the [migration guide](https://github.com/dAn0id/CS2-AdvancedAdmin/wiki/Installation#migrating-from-simpleadmin) first.

Stop CS2 and its watchdog. Back up the server and database. Run this in an interactive SSH terminal as the server owner, from the server root or its `game` directory.

```sh
(setup=$(curl -fsSL --retry 3 https://raw.githubusercontent.com/dAn0id/CS2-AdvancedAdmin/main/setup.sh) && sh -c "$setup")
```

1. Confirm the instance. Choose **Preserve** to keep existing MultiAddonManager settings or [compare profiles](https://github.com/dAn0id/CS2-AdvancedAdmin/wiki/Workshop).
2. Select **Recommended**, review the changes and type `INSTALL`. Save the backup path.
3. Start CS2 and check `css_aa_status` in the server console. [Grant admin access](https://github.com/dAn0id/CS2-AdvancedAdmin/wiki/Permissions) before opening `!admin`.

The installer registers the Workshop interface and keeps existing admin assignments. It sets `sv_hibernate_when_empty 0` so startup timers work on empty servers, which can increase idle CPU use.

[Manual installation](https://github.com/dAn0id/CS2-AdvancedAdmin/wiki/Installation) · [Diagnostics and recovery](https://github.com/dAn0id/CS2-AdvancedAdmin/wiki/Doctor) · [Build from source](https://github.com/dAn0id/CS2-AdvancedAdmin/wiki/Building)

---

Based on [CS2-SimpleAdmin](https://github.com/daffyyyy/CS2-SimpleAdmin) by daffyyyy · [GPL-3.0](LICENSE)
