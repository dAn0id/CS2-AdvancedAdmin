<p align="center">
  <a href="https://github.com/dAn0id/CS2-AdvancedAdmin/actions/workflows/release-serverbotmanager.yml">
    <img src="https://github.com/dAn0id/CS2-AdvancedAdmin/actions/workflows/release-serverbotmanager.yml/badge.svg" alt="Release Server & Bot Manager Addon" />
  </a>
  <a href="https://github.com/dAn0id/CS2-AdvancedAdmin/releases/latest">
    <img src="https://img.shields.io/github/v/release/dAn0id/CS2-AdvancedAdmin?color=orange&label=Addon%20Release" alt="GitHub Release" />
  </a>
  <a href="https://github.com/daffyyyy/CS2-SimpleAdmin">
    <img src="https://img.shields.io/badge/Addon%20for-CS2--SimpleAdmin-blue" alt="Addon for CS2-SimpleAdmin" />
  </a>
</p>

# CS2-AdvancedAdmin (`CS2-SimpleAdmin_ServerBotManager`)

> **Advanced Bot & Server Management addon for [CS2-SimpleAdmin](https://github.com/daffyyyy/CS2-SimpleAdmin).**  
> This repository is a fork of `daffyyyy/CS2-SimpleAdmin` providing the standalone drop-in module **`CS2-SimpleAdmin_ServerBotManager`**. It seamlessly extends existing CS2-SimpleAdmin installations via the official `CS2-SimpleAdminApi` with dedicated `!admin` menus as well as chat and console commands — **without modifying the core plugin**.

---

## ⚙️ Requirements

A working **CS2-SimpleAdmin** installation is required to load this addon:

- **CS2 Dedicated Server** (Linux or Windows)
- **[Metamod:Source](https://www.sourcemm.net/)**
- **[CounterStrikeSharp](https://github.com/roflmuffin/CounterStrikeSharp)** (`>= 1.0.369`, .NET 10 runtime)
- **[CS2-SimpleAdmin](https://github.com/daffyyyy/CS2-SimpleAdmin)** (v1.9.x / .NET 10) including its core dependencies:
  - `addons/counterstrikesharp/plugins/CS2-SimpleAdmin/`
  - `addons/counterstrikesharp/shared/CS2-SimpleAdminApi/CS2-SimpleAdminApi.dll`
  - [MenuManagerCS2](https://github.com/NickFox007/MenuManagerCS2) (required for `!admin` menus)
  - [PlayerSettingsCS2](https://github.com/NickFox007/PlayerSettingsCS2) & [AnyBaseLibCS2](https://github.com/NickFox007/AnyBaseLibCS2) (dependencies of MenuManagerCS2)
  - Configured database for CS2-SimpleAdmin (MySQL or SQLite)

---

## 📋 Prerequisites (Before Installation)

Verify the following on your server before installing the addon:

1. **Verify your base installation:**
   Run `css_plugins list` in the server console and confirm that both `CS2-SimpleAdmin` and `MenuManager` are loaded without errors and that `!admin` opens in-game.
2. **Verify the Shared API DLL:**
   Confirm that `game/csgo/addons/counterstrikesharp/shared/CS2-SimpleAdminApi/CS2-SimpleAdminApi.dll` exists (included in the standard CS2-SimpleAdmin release).
3. **Prepare admin permissions (`@css/root`):**
   All menus and commands in this addon require the **`@css/root`** permission flag by default. Make sure authorized admins have `@css/root` assigned in CS2-SimpleAdmin (database / `css_addadmin`) or in `addons/counterstrikesharp/configs/admins.json`. *(Permissions can be customized in the addon config after first load.)*
4. **No conflict with core commands:**
   The addon registers `!advrestart` / `!restartround` by default for delayed restarts, leaving existing CS2-SimpleAdmin core commands (`!rr`, `!restart`, `!restartgame`) untouched.

---

## 🚀 Setup & Installation (Drop-in)

This module can be dropped directly into any existing CS2-SimpleAdmin installation:

1. **Download the latest release:**
   Grab `CS2-SimpleAdmin_ServerBotManager-v*.zip` from **[GitHub Releases](https://github.com/dAn0id/CS2-AdvancedAdmin/releases)**.
2. **Extract to your server directory:**
   Extract the archive directly into your `game/csgo/` directory so the resulting structure is:
   ```text
   game/csgo/addons/counterstrikesharp/plugins/CS2-SimpleAdmin_ServerBotManager/
   ├── CS2-SimpleAdmin_ServerBotManager.dll
   ├── CS2-SimpleAdmin_ServerBotManager.deps.json
   └── lang/
       ├── de.json
       └── en.json
   ```
   > **Note:** Do not place a second copy of `CS2-SimpleAdminApi.dll` inside the plugin folder — the addon automatically uses the shared DLL from `addons/counterstrikesharp/shared/CS2-SimpleAdminApi/`.
3. **Load the addon:**
   Restart your server **or** hot-load the module via RCON / server console:
   ```text
   css_plugins load CS2-SimpleAdmin_ServerBotManager
   ```
4. **Verify:**
   - `css_plugins list` should show `CS2-SimpleAdmin Server & Bot Manager` as loaded.
   - Open `!admin` in-game — admins with `@css/root` will see the new **Bot Management** and **Advanced Server** categories (localized per player in English/German based on `css_lang`).

---

## 🔧 Configuration

On first load, the configuration file is generated automatically at:
```text
game/csgo/addons/counterstrikesharp/configs/plugins/CS2-SimpleAdmin_ServerBotManager/CS2-SimpleAdmin_ServerBotManager.json
```

Key options:
- **`BotPermission` / `ServerPermission`**: Default `"@css/root"` — can be changed to any CounterStrikeSharp flag (per-command overrides in `admin_overrides.json` are also supported).
- **`BotFillTargetCount`**: Default total player count for `!botfill` (default: `10`).
- **`SyncRoundtimeModeCvars`**: When enabled (`true`), `!roundtime` updates `mp_roundtime`, `mp_roundtime_defuse`, and `mp_roundtime_hostage` together.
- **`AutoRaiseMaxMoney`**: When enabled (`true`), automatically raises `mp_maxmoney` if `mp_startmoney` is set higher than the current limit.
- **`*Presets`**: Configurable menu presets for all `!admin` submenus (e.g., `AiracceleratePresets`, `BuytimePresets`, `StartmoneyPresets`, `BotDifficultyPresets`).
- **`*Commands`**: Customize command aliases freely. Setting a list to `[]` disables that command and hides its menu entry.

---

## 🎛️ Feature Overview

### Bot Management (`!admin` → **Bot Management**)
| Feature | Commands | Description |
| :--- | :--- | :--- |
| **Fill with Bots** | `!botfill [count]`, `!fillbots` | Sets `bot_quota_mode fill` + `bot_quota` (default: `10`; `0` kicks all bots) |
| **Add Bot** | `!botadd [random\|ct\|t] [count]`, `!addbot` | Adds random or team-based bots (`bot_add`, `bot_add_ct`, `bot_add_t`) |
| **Kick Bot** | `!botkick [random\|all\|ct\|t\|<name>]`, `!kickbot` | Kicks a random bot, a specific bot by name/menu, or all bots |
| **Kill Bots** | `!botkill [all\|ct\|t\|<name>]`, `!killbot`, `!killbots` | Kills all alive bots, a specific team, or an individual bot |
| **Bot Join After Player** | `!botjoinafterplayer [on\|off\|1\|0]`, `!bjap` | Toggles or sets `bot_join_after_player` |
| **Bot Difficulty** | `!botdifficulty [0-5\|easy\|normal\|hard\|expert]`, `!botdiff` | Gets or sets `bot_difficulty` (`0` = Easy up to `3` = Expert) |

### Advanced Server (`!admin` → **Advanced Server**)
| Feature | Commands | CVar / Behavior |
| :--- | :--- | :--- |
| **Restart Game** | `!advrestart [seconds]`, `!restartround` | `mp_restartgame <seconds>` (default: `2s`, menu presets: `1, 2, 3, 5, 10`) |
| **Freezetime** | `!freezetime [seconds]`, `!ft` | Gets or sets `mp_freezetime` |
| **Buytime** | `!buytime [seconds]`, `!bt` | Gets or sets `mp_buytime` |
| **Limit Teams** | `!limitteams [value]`, `!lt` | Gets or sets `mp_limitteams` (`0` = unlimited) |
| **Auto Team Balance** | `!autoteambalance [on\|off\|1\|0]`, `!atb` | Toggles or sets `mp_autoteambalance` |
| **Roundtime** | `!roundtime [minutes]`, `!rt` | Gets or sets `mp_roundtime` (+ `_defuse` & `_hostage`) |
| **Max Rounds** | `!maxrounds [rounds]`, `!mr` | Gets or sets `mp_maxrounds` (`0` = unlimited) |
| **Start Money** | `!startmoney [amount]`, `!sm` | Gets or sets `mp_startmoney` |
| **Air Accelerate** | `!airaccelerate [value]`, `!aa` | Gets or sets `sv_airaccelerate` |

*(All commands work in chat using `!` or `/`, and in client/server console with the `css_` prefix.)*

---

## 🛠️ Building from Source

Requires the **.NET 10 SDK**:

```bash
dotnet build Modules/CS2-SimpleAdmin_ServerBotManager/CS2-SimpleAdmin_ServerBotManager.sln -c Release
```

The compiled addon files will be located at:
`Modules/CS2-SimpleAdmin_ServerBotManager/CS2-SimpleAdmin_ServerBotManager/bin/Release/net10.0/`

For additional module details, see [Modules/CS2-SimpleAdmin_ServerBotManager/README.md](Modules/CS2-SimpleAdmin_ServerBotManager/README.md).

---

## 📚 Upstream & License

- **Base Plugin:** [daffyyyy/CS2-SimpleAdmin](https://github.com/daffyyyy/CS2-SimpleAdmin) ([Wiki & Documentation](https://cs2-simpleadmin.daffyy.dev))
- **License:** GPL-3.0 — see [LICENSE](LICENSE).
