<p align="center">
  <a href="https://github.com/dAn0id/CS2-AdvancedAdmin/actions/workflows/build.yml">
    <img src="https://github.com/dAn0id/CS2-AdvancedAdmin/actions/workflows/build.yml/badge.svg" alt="Build and Release CS2-AdvancedAdmin" />
  </a>
  <a href="https://github.com/dAn0id/CS2-AdvancedAdmin/releases/latest">
    <img src="https://img.shields.io/badge/Releases-Latest-orange?logo=github" alt="GitHub Releases" />
  </a>
  <a href="https://github.com/daffyyyy/CS2-SimpleAdmin">
    <img src="https://img.shields.io/badge/Based%20on-CS2--SimpleAdmin-blue" alt="Based on CS2-SimpleAdmin" />
  </a>
</p>

# CS2-AdvancedAdmin · Panorama Edition

> **2.0 development branch.** Build from this branch and follow the [Panorama setup](hud/README.md) before connecting. The release downloads below refer to the classic edition until a Panorama release is published. Only the full core replaces the menu renderer. Installing the bot module alone retains the host plugin’s UI.

> **Advanced Server Configuration and Bot Management for Counter-Strike 2.**  
> Based on [daffyyyy/CS2-SimpleAdmin](https://github.com/daffyyyy/CS2-SimpleAdmin) and its official `CS2-SimpleAdminApi`, this repository provides both a complete ready-to-deploy `CS2-AdvancedAdmin` bundle and the standalone drop-in addon **`CS2-SimpleAdmin_ServerBotManager`**.

## ✨ Key Features — Why "Advanced"?

- ⚙️ **Live Server Configuration:** Adjust gameplay CVars on the fly without editing configs or restarting the server — `mp_restartgame`, Warmup & Match Pause, `mp_friendlyfire`, Alltalk, `mp_freezetime`, `mp_buytime`, `mp_buy_anywhere`, `mp_limitteams`, `mp_autoteambalance`, `mp_roundtime` (auto-synced with `_defuse` & `_hostage`), `mp_maxrounds`, `mp_timelimit`, `mp_startmoney` (auto-raising `mp_maxmoney`), `sv_infinite_ammo`, Respawn on Death, `sv_gravity`, `sv_airaccelerate`, Auto-Bunnyhop, and `sv_cheats`.
- 🤖 **Full Bot Management:** Fill the server up to a target total player count (`bot_quota_mode fill`), deactivate bots in one click (resetting `bot_quota_mode normal`, `bot_quota 0`, and kicking all bots), add random or team-based (`CT`/`T`) bots, kick random/named/all bots, kill all or individual bots, toggle `bot_join_after_player` & `bot_stop` (freeze), adjust `bot_difficulty` & `bot_chatter`, and set bot weapon restrictions (`all`, `knives`, `pistols`, `snipers`).
- 🎛️ **Menu + Chat & Console Control:** Every action is available both through the in-game `!admin` menu (showing live CVar values and active presets) and via `!` / `/` chat or `css_` console commands.
- 🧩 **Drop-in Modular Architecture:** Extends `CS2-SimpleAdmin` via the official API without modifying core files — keeping upstream updates clean and conflict-free.
- 🌍 **Per-Player Localization & Full Customization:** Automatic English/German localization based on each player's `css_lang`, plus fully configurable permissions (default `@css/root`), command aliases, and menu presets.

---

## ⚙️ Requirements

- **CS2 Dedicated Server** (Linux or Windows)
- **[Metamod:Source](https://www.sourcemm.net/)**
- **[CounterStrikeSharp](https://github.com/roflmuffin/CounterStrikeSharp)** (`>= 1.0.381`, .NET 10 runtime)
- **Required CounterStrikeSharp Dependencies** (for `!admin` menus):
  - [MultiAddonManager](https://github.com/Source2ZE/MultiAddonManager) and the compiled AdvancedAdmin Workshop addon
  - [PlayerSettingsCS2](https://github.com/NickFox007/PlayerSettingsCS2)
  - [AnyBaseLibCS2](https://github.com/NickFox007/AnyBaseLibCS2)
- **Database:** MySQL (recommended) or SQLite (for CS2-SimpleAdmin)

> **If installing Addon-Only:** You additionally need an existing working **[CS2-SimpleAdmin](https://github.com/daffyyyy/CS2-SimpleAdmin)** installation (v1.9.x / .NET 10) including `addons/counterstrikesharp/shared/CS2-SimpleAdminApi/CS2-SimpleAdminApi.dll`.

---

## 📋 Prerequisites (Before Installation)

1. **Install CounterStrikeSharp & menu dependencies:**
   Make sure Metamod:Source, CounterStrikeSharp (`.NET 10`, `>= 1.0.381`), `AnyBaseLibCS2`, `PlayerSettingsCS2`, and MultiAddonManager are installed and loading cleanly (`css_plugins list`).
2. **Prepare database credentials (Full Installation):**
   Have your MySQL credentials ready (or use SQLite) for `CS2-SimpleAdmin.json`.
3. **Prepare admin permissions (`@css/root`):**
   All menus and commands in `CS2-SimpleAdmin_ServerBotManager` require **`@css/root`** by default. Assign `@css/root` via CS2-SimpleAdmin (`css_addadmin` / database) or `addons/counterstrikesharp/configs/admins.json`. *(Customizable in the addon config after first load.)*
4. **No conflict with core commands:**
   Delayed restarts use `!advrestart` / `!restartround` by default, leaving core CS2-SimpleAdmin commands (`!rr`, `!restart`, `!restartgame`) untouched.

---

## 🚀 Setup & Installation

Download the desired archive from **[GitHub Releases](https://github.com/dAn0id/CS2-AdvancedAdmin/releases)**:

### Option A: Full Deployment (`CS2-AdvancedAdmin-*.zip`)
Best for fresh servers or updating everything at once.

1. Download **`CS2-AdvancedAdmin-<version>.zip`** from [GitHub Releases](https://github.com/dAn0id/CS2-AdvancedAdmin/releases).
2. Extract directly into your server's `game/csgo/` directory. Resulting layout:
   ```text
   game/csgo/addons/counterstrikesharp/
   ├── plugins/
   │   ├── CS2-SimpleAdmin/
   │   ├── CS2-SimpleAdmin_ServerBotManager/
   │   ├── CS2-SimpleAdmin_FunCommands/       (optional — delete if not needed)
   │   └── CS2-SimpleAdmin_StealthModule/     (optional — delete if not needed)
   └── shared/
       └── CS2-SimpleAdminApi/
   ```
3. Start the server once to generate default configs, then configure:
   - Core plugin: `addons/counterstrikesharp/configs/plugins/CS2-SimpleAdmin/CS2-SimpleAdmin.json`
   - Server & Bot Manager: `addons/counterstrikesharp/configs/plugins/CS2-SimpleAdmin_ServerBotManager/CS2-SimpleAdmin_ServerBotManager.json`
4. Restart the server and verify with `css_plugins list` and `!admin` in-game.

### Option B: Addon-Only Drop-in (`CS2-SimpleAdmin_ServerBotManager-v*.zip`)
Best if you already have a running `CS2-SimpleAdmin` v1.9.x installation.

1. Verify `addons/counterstrikesharp/shared/CS2-SimpleAdminApi/CS2-SimpleAdminApi.dll` exists and `CS2-SimpleAdmin` is loaded (`css_plugins list`).
2. Download **`CS2-SimpleAdmin_ServerBotManager-v<version>.zip`** from [GitHub Releases](https://github.com/dAn0id/CS2-AdvancedAdmin/releases).
3. Extract directly into `game/csgo/` so the module is placed at:
   ```text
   game/csgo/addons/counterstrikesharp/plugins/CS2-SimpleAdmin_ServerBotManager/
   ├── CS2-SimpleAdmin_ServerBotManager.dll
   ├── CS2-SimpleAdmin_ServerBotManager.deps.json
   └── lang/
       ├── de.json
       └── en.json
   ```
4. Restart the server or hot-load via RCON / console:
   ```text
   css_plugins load CS2-SimpleAdmin_ServerBotManager
   ```

---

## 🔧 Configuration (`CS2-SimpleAdmin_ServerBotManager.json`)

Auto-generated on first load at:
```text
game/csgo/addons/counterstrikesharp/configs/plugins/CS2-SimpleAdmin_ServerBotManager/CS2-SimpleAdmin_ServerBotManager.json
```

Key options:
- **`BotPermission` / `ServerPermission`**: Default `"@css/root"` — change to any CounterStrikeSharp flag (per-command overrides in `admin_overrides.json` are also supported).
- **`BotFillTargetCount`**: Default total player count for `!botfill` (default: `10`).
- **`SyncRoundtimeModeCvars`**: When enabled (`true`), `!roundtime` updates `mp_roundtime`, `mp_roundtime_defuse`, and `mp_roundtime_hostage` together.
- **`AutoRaiseMaxMoney`**: When enabled (`true`), automatically raises `mp_maxmoney` if `mp_startmoney` exceeds the current max.
- **`*Presets`**: Configurable menu presets for all `!admin` submenus (`BotFillPresets`, `BotDifficultyPresets`, `RestartGamePresets`, `FreezetimePresets`, `BuytimePresets`, `LimitteamsPresets`, `RoundtimePresets`, `MaxroundsPresets`, `TimelimitPresets`, `StartmoneyPresets`, `GravityPresets`, `AiracceleratePresets`).
- **`*Commands`**: Customize command aliases freely. Setting a list to `[]` disables that command and hides its menu entry.

---

## 🎛️ Feature Overview (Server & Bot Manager)

### Bot Management (`!admin` → **Bot Management**)
| Feature | Commands | Description |
| :--- | :--- | :--- |
| **Fill with Bots** | `!botfill [count]`, `!fillbots` | Sets `bot_quota_mode fill` + `bot_quota` (default: `10`; `0` deactivates bots) |
| **Deactivate Bots** | `!botdeactivate`, `!deactivatebots`, `!nobots` | Reverses Fill with Bots (`bot_quota_mode normal`, `bot_quota 0`, kicks all bots) |
| **Add Bot** | `!botadd [random\|ct\|t] [count]`, `!addbot` | Adds random or team-based bots (`bot_add`, `bot_add_ct`, `bot_add_t`) |
| **Kick Bot** | `!botkick [random\|all\|ct\|t\|<name>]`, `!kickbot` | Kicks a random bot, a specific bot by name/menu, or all bots |
| **Kill Bots** | `!botkill [all\|ct\|t\|<name>]`, `!killbot`, `!killbots` | Kills all alive bots, a specific team, or an individual bot |
| **Bot Join After Player** | `!botjoinafterplayer [on\|off\|1\|0]`, `!bjap` | Toggles or sets `bot_join_after_player` |
| **Bot Difficulty** | `!botdifficulty [0-5\|easy\|normal\|hard\|expert]`, `!botdiff` | Gets or sets `bot_difficulty` (`0` = Easy up to `3` = Expert) |
| **Bot Stop (Freeze)** | `!botstop [on\|off\|1\|0]`, `!botfreeze` | Toggles or sets `bot_stop` (freezes/unfreezes bots) |
| **Bot Chatter** | `!botchatter [off\|minimal\|radio\|normal]`, `!botradio` | Gets or sets `bot_chatter` |
| **Bot Weapons** | `!botweapons <all\|knives\|pistols\|snipers>`, `!botweapon` | Sets bot weapon restriction (`bot_all_weapons`, `bot_knives_only`, `bot_pistols_only`, `bot_snipers_only`) |

### Advanced Server (`!admin` → **Advanced Server**)
| Feature | Commands | CVar / Behavior |
| :--- | :--- | :--- |
| **Restart Game** | `!advrestart [seconds]`, `!restartround` | `mp_restartgame <seconds>` (default: `2s`, menu presets: `1, 2, 3, 5, 10`) |
| **Warmup** | `!warmup [start\|end\|pause\|unpause\|<sec>]`, `!endwarmup` | Controls warmup (`mp_warmup_start`, `mp_warmup_end`, `mp_warmup_pausetimer`, `mp_warmuptime`) |
| **Match Pause** | `!pause`, `!unpause`, `!matchpause [pause\|unpause]` | Executes `mp_pause_match` / `mp_unpause_match` |
| **Friendly Fire** | `!friendlyfire [on\|off\|1\|0]`, `!ff` | Toggles or sets `mp_friendlyfire` |
| **Alltalk** | `!alltalk [on\|off\|1\|0]`, `!at` | Toggles or sets `sv_alltalk`, `sv_full_alltalk`, `sv_talk_enemy_living`, `sv_talk_enemy_dead` |
| **Freezetime** | `!freezetime [seconds]`, `!ft` | Gets or sets `mp_freezetime` |
| **Buytime** | `!buytime [seconds]`, `!bt` | Gets or sets `mp_buytime` |
| **Buy Anywhere** | `!buyanywhere [0-3\|off\|all\|t\|ct]`, `!ba` | Gets or sets `mp_buy_anywhere` |
| **Limit Teams** | `!limitteams [value]`, `!lt` | Gets or sets `mp_limitteams` (`0` = unlimited) |
| **Auto Team Balance** | `!autoteambalance [on\|off\|1\|0]`, `!atb` | Toggles or sets `mp_autoteambalance` |
| **Roundtime** | `!roundtime [minutes]`, `!rt` | Gets or sets `mp_roundtime` (+ `_defuse` & `_hostage`) |
| **Max Rounds** | `!maxrounds [rounds]`, `!mr` | Gets or sets `mp_maxrounds` (`0` = unlimited) |
| **Time Limit** | `!timelimit [minutes]`, `!tl` | Gets or sets `mp_timelimit` (`0` = unlimited) |
| **Start Money** | `!startmoney [amount]`, `!sm` | Gets or sets `mp_startmoney` |
| **Infinite Ammo** | `!infiniteammo [0-2\|off\|clip\|reserve]`, `!ammo` | Gets or sets `sv_infinite_ammo` |
| **Respawn on Death** | `!respawnondeath [on\|off\|1\|0]`, `!autorespawn`, `!rod` | Toggles or sets `mp_respawn_on_death_ct` & `mp_respawn_on_death_t` |
| **Gravity** | `!svgravity [1-10000]`, `!servergravity`, `!grav` | Gets or sets server-wide `sv_gravity` |
| **Air Accelerate** | `!airaccelerate [value]`, `!aa` | Gets or sets `sv_airaccelerate` |
| **Auto-Bunnyhop** | `!bhop [on\|off\|1\|0]`, `!autobhop`, `!bunnyhop` | Toggles or sets `sv_enablebunnyhopping` & `sv_autobunnyhopping` |
| **Cheats** | `!cheats [on\|off\|1\|0]`, `!svcheats` | Toggles or sets `sv_cheats` |

*(All commands work in chat with `!` or `/`, and in client/server console with the `css_` prefix. Menus and activity messages are localized per player in English and German via `css_lang`.)*

---

## 🔄 Syncing Upstream Updates (`daffyyyy/CS2-SimpleAdmin`)

Because `CS2-SimpleAdmin_ServerBotManager` lives in its own isolated module directory (`Modules/CS2-SimpleAdmin_ServerBotManager/`), core updates from `daffyyyy/CS2-SimpleAdmin` can be merged cleanly without touching module code.

- **Automated Sync (GitHub Actions):** `.github/workflows/sync-upstream.yml` checks `daffyyyy/CS2-SimpleAdmin` daily at `04:00 UTC` (and can also be triggered manually via **Actions → Sync Upstream → Run workflow**). Clean upstream updates are automatically merged into `main` and immediately trigger a new `CS2-AdvancedAdmin` release via `.github/workflows/build.yml`. If a merge conflict or workflow file change occurs, an Issue is opened automatically with manual merge instructions.
- **Manual Sync:**
  ```bash
  git fetch upstream
  git merge upstream/main
  git push origin main
  ```

---

## 🛠️ Building from Source

Requires the **.NET 10 SDK**:

```bash
# Build core + API
dotnet build CS2-SimpleAdmin.sln -c Release

# Build Server & Bot Manager addon
dotnet build Modules/CS2-SimpleAdmin_ServerBotManager/CS2-SimpleAdmin_ServerBotManager.sln -c Release
```

For module-specific documentation, see [Modules/CS2-SimpleAdmin_ServerBotManager/README.md](Modules/CS2-SimpleAdmin_ServerBotManager/README.md).

---

## 📚 Upstream & License

- **Upstream Core Plugin:** [daffyyyy/CS2-SimpleAdmin](https://github.com/daffyyyy/CS2-SimpleAdmin) ([Wiki & Documentation](https://cs2-simpleadmin.daffyy.dev))
- **License:** GPL-3.0 — see [LICENSE](LICENSE).
