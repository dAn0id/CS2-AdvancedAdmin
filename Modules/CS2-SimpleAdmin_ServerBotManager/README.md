# CS2-SimpleAdmin Server & Bot Manager Module

An official-API module for [CS2-SimpleAdmin](../../) adding advanced **Bot Management** and **Server CVar Management** via both the `!admin` menu and chat/console commands.

## Features

### Bot Management (`!admin` -> Bot Management / Bot-Verwaltung)
- **Fill with Bots** (`!botfill [count]`, default `10`): Sets `bot_quota_mode fill` and `bot_quota <count>` to fill the server up to the target total player count (`0` kicks all bots).
- **Add Bot** (`!botadd [random|ct|t] [count]`): Adds one or more bots randomly or to CT/T.
- **Kick Bot** (`!botkick [random|all|ct|t|<name>]`): Kicks a random bot, a specific bot by name (exact or partial match), a random bot from CT/T, or all bots.
- **Kill Bots** (`!botkill [all|ct|t|<name>]`): Kills all alive bots, all alive bots on CT/T, or a specific bot by name.
- **Bot Join After Player** (`!botjoinafterplayer [on|off|1|0]` / `!bjap`): Toggles or sets `bot_join_after_player`.
- **Bot Difficulty** (`!botdifficulty [0-5|easy|normal|hard|expert]` / `!botdiff`): Gets or sets `bot_difficulty` (`0` = Easy, `1` = Normal, `2` = Hard, `3` = Expert).

### Server Management (`!admin` -> Advanced Server / Server-Einstellungen)
- **Restart Game** (`!advrestart [seconds]` / `!restartround [seconds]`): Executes `mp_restartgame <seconds>` (selectable delay presets in menu).
- **Freezetime** (`!freezetime [seconds]` / `!ft`): Gets or sets `mp_freezetime`.
- **Buytime** (`!buytime [seconds]` / `!bt`): Gets or sets `mp_buytime`.
- **Limit Teams** (`!limitteams [value]` / `!lt`): Gets or sets `mp_limitteams` (`0` = unlimited).
- **Auto Team Balance** (`!autoteambalance [on|off|1|0]` / `!atb`): Toggles or sets `mp_autoteambalance`.
- **Roundtime** (`!roundtime [minutes]` / `!rt`): Gets or sets `mp_roundtime` (and syncs `mp_roundtime_defuse` & `mp_roundtime_hostage` when `SyncRoundtimeModeCvars` is enabled).
- **Max Rounds** (`!maxrounds [rounds]` / `!mr`): Gets or sets `mp_maxrounds`.
- **Start Money** (`!startmoney [amount]` / `!sm`): Gets or sets `mp_startmoney` (auto-raises `mp_maxmoney` if `AutoRaiseMaxMoney` is enabled and value exceeds current max).
- **Air Accelerate** (`!airaccelerate [value]` / `!aa`): Gets or sets `sv_airaccelerate`.

## Permissions
- Default permission for both categories and all commands: **`@css/root`** (configurable via `BotPermission` and `ServerPermission` in the generated plugin config JSON, and compatible with CounterStrikeSharp `admin_overrides.json`).

## Setup (Drop-in Installation für bestehende CS2-SimpleAdmin Server)

Das Modul kann direkt zu jeder bestehenden **CS2-SimpleAdmin**-Installation hinzugefügt werden – ohne das Core-Plugin zu ersetzen.

### Voraussetzungen
- CounterStrikeSharp (`>= 1.0.369`, .NET 10)
- Installiertes `CS2-SimpleAdmin` inkl. `addons/counterstrikesharp/shared/CS2-SimpleAdminApi/CS2-SimpleAdminApi.dll`

### Option A: Fertiges Release installieren (empfohlen)
1. Lade die neueste Datei `CS2-SimpleAdmin_ServerBotManager-v*.zip` aus den [GitHub Releases](https://github.com/dAn0id/CS2-AdvancedAdmin/releases) herunter.
2. Entpacke das Archiv direkt in dein `game/csgo/`-Verzeichnis. Zielstruktur:
   ```text
   game/csgo/addons/counterstrikesharp/plugins/CS2-SimpleAdmin_ServerBotManager/
   ├── CS2-SimpleAdmin_ServerBotManager.dll
   ├── CS2-SimpleAdmin_ServerBotManager.deps.json
   └── lang/
       ├── de.json
       └── en.json
   ```
3. Server neu starten oder das Modul direkt ohne Neustart laden:
   ```text
   css_plugins load CS2-SimpleAdmin_ServerBotManager
   ```
4. Beim ersten Start wird die Konfiguration automatisch erzeugt unter:
   ```text
   game/csgo/addons/counterstrikesharp/configs/plugins/CS2-SimpleAdmin_ServerBotManager/CS2-SimpleAdmin_ServerBotManager.json
   ```

### Option B: Selbst bauen
1. Release-Build erstellen:
   ```bash
   dotnet build Modules/CS2-SimpleAdmin_ServerBotManager/CS2-SimpleAdmin_ServerBotManager.sln -c Release
   ```
2. Inhalt aus `Modules/CS2-SimpleAdmin_ServerBotManager/CS2-SimpleAdmin_ServerBotManager/bin/Release/net10.0/` (`CS2-SimpleAdmin_ServerBotManager.dll`, `CS2-SimpleAdmin_ServerBotManager.deps.json`, `lang/`) nach `game/csgo/addons/counterstrikesharp/plugins/CS2-SimpleAdmin_ServerBotManager/` kopieren.

### Neues Release erstellen
- Automatisch bei Änderungen am Modul auf `main` (Version aus `Modules/CS2-SimpleAdmin_ServerBotManager/VERSION`),
- oder gezielt per Git-Tag `serverbotmanager-v1.0.0`,
- oder manuell über GitHub Actions → **Release Server & Bot Manager Addon** → **Run workflow**.
