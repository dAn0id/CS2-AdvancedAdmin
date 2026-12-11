# CS2-SimpleAdmin Server & Bot Manager (Addon Module)

**Advanced Server Configuration and Bot Management** for Counter-Strike 2.  
Built as a drop-in addon module for **[CS2-SimpleAdmin](https://github.com/daffyyyy/CS2-SimpleAdmin)** on top of the official `CS2-SimpleAdminApi` — extending `!admin` menus and chat/console commands without modifying the core plugin.

---

## ⚙️ Requirements

- **Counter-Strike 2 Dedicated Server** (Linux / Windows)
- **[Metamod:Source](https://www.sourcemm.net/)**
- **[CounterStrikeSharp](https://github.com/roflmuffin/CounterStrikeSharp)** (`>= 1.0.369`, .NET 10)
- Working **[CS2-SimpleAdmin](https://github.com/daffyyyy/CS2-SimpleAdmin)** installation (v1.9.x / .NET 10), including:
  - `addons/counterstrikesharp/plugins/CS2-SimpleAdmin/`
  - `addons/counterstrikesharp/shared/CS2-SimpleAdminApi/CS2-SimpleAdminApi.dll`
  - `MenuManagerCS2`, `PlayerSettingsCS2`, `AnyBaseLibCS2`

---

## 📋 Prerequisites

1. Confirm via `css_plugins list` that `CS2-SimpleAdmin` and `MenuManager` are loaded without errors and that `!admin` works in-game.
2. Confirm that `addons/counterstrikesharp/shared/CS2-SimpleAdminApi/CS2-SimpleAdminApi.dll` is present.
3. Ensure authorized admins have the **`@css/root`** flag assigned (configurable in the generated JSON config after first load).

---

## 🚀 Setup (Drop-in Installation)

### Option A: Install from GitHub Releases (Recommended)
1. Download `CS2-SimpleAdmin_ServerBotManager-v*.zip` from [GitHub Releases](https://github.com/dAn0id/CS2-AdvancedAdmin/releases).
2. Extract the archive directly into your `game/csgo/` directory. Target layout:
   ```text
   game/csgo/addons/counterstrikesharp/plugins/CS2-SimpleAdmin_ServerBotManager/
   ├── CS2-SimpleAdmin_ServerBotManager.dll
   ├── CS2-SimpleAdmin_ServerBotManager.deps.json
   └── lang/
       ├── de.json
       └── en.json
   ```
3. Restart your server or hot-load the plugin:
   ```text
   css_plugins load CS2-SimpleAdmin_ServerBotManager
   ```
4. Optionally customize the auto-generated config at:
   ```text
   game/csgo/addons/counterstrikesharp/configs/plugins/CS2-SimpleAdmin_ServerBotManager/CS2-SimpleAdmin_ServerBotManager.json
   ```

### Option B: Build from Source (.NET 10 SDK)
```bash
dotnet build Modules/CS2-SimpleAdmin_ServerBotManager/CS2-SimpleAdmin_ServerBotManager.sln -c Release
```
Copy the contents of `Modules/CS2-SimpleAdmin_ServerBotManager/CS2-SimpleAdmin_ServerBotManager/bin/Release/net10.0/` (`CS2-SimpleAdmin_ServerBotManager.dll`, `CS2-SimpleAdmin_ServerBotManager.deps.json`, `lang/`) to `game/csgo/addons/counterstrikesharp/plugins/CS2-SimpleAdmin_ServerBotManager/`.

---

## 🎛️ Features & Commands

### Bot Management (`!admin` → Bot Management)
- **Fill with Bots** (`!botfill [count]` / `!fillbots`, default `10`): Sets `bot_quota_mode fill` and `bot_quota <count>` (`0` deactivates bots).
- **Deactivate Bots** (`!botdeactivate` / `!deactivatebots` / `!nobots`): Reverses Fill with Bots (`bot_quota_mode normal`, `bot_quota 0`, kicks all bots).
- **Add Bot** (`!botadd [random|ct|t] [count]` / `!addbot`): Adds one or more bots randomly or to CT/T.
- **Kick Bot** (`!botkick [random|all|ct|t|<name>]` / `!kickbot`): Kicks a random bot, a specific bot by name (exact or partial match), a random bot from CT/T, or all bots.
- **Kill Bots** (`!botkill [all|ct|t|<name>]` / `!killbot`, `!killbots`): Kills all alive bots, all alive bots on CT/T, or a specific bot.
- **Bot Join After Player** (`!botjoinafterplayer [on|off|1|0]` / `!bjap`): Toggles or sets `bot_join_after_player`.
- **Bot Difficulty** (`!botdifficulty [0-5|easy|normal|hard|expert]` / `!botdiff`): Gets or sets `bot_difficulty` (`0` = Easy, `1` = Normal, `2` = Hard, `3` = Expert).
- **Bot Stop (Freeze)** (`!botstop [on|off|1|0]` / `!botfreeze`): Toggles or sets `bot_stop` to freeze/unfreeze bots.
- **Bot Chatter** (`!botchatter [off|minimal|radio|normal]` / `!botradio`): Gets or sets `bot_chatter`.
- **Bot Weapons** (`!botweapons <all|knives|pistols|snipers>` / `!botweapon`): Restricts bots to all weapons, knives, pistols, or snipers.

### Advanced Server (`!admin` → Advanced Server)
- **Restart Game** (`!advrestart [seconds]` / `!restartround [seconds]`): Executes `mp_restartgame <seconds>` (avoids conflicting with core `!rr`).
- **Warmup** (`!warmup [start|end|pause|unpause|<seconds>]` / `!endwarmup`): Starts, ends, or pauses/resumes the warmup timer.
- **Match Pause** (`!pause` / `!unpause` / `!matchpause [pause|unpause]`): Executes `mp_pause_match` / `mp_unpause_match`.
- **Friendly Fire** (`!friendlyfire [on|off|1|0]` / `!ff`): Toggles or sets `mp_friendlyfire`.
- **Alltalk** (`!alltalk [on|off|1|0]` / `!at`): Toggles or sets full alltalk (`sv_alltalk`, `sv_full_alltalk`, `sv_talk_enemy_living`, `sv_talk_enemy_dead`).
- **Freezetime** (`!freezetime [seconds]` / `!ft`): Gets or sets `mp_freezetime`.
- **Buytime** (`!buytime [seconds]` / `!bt`): Gets or sets `mp_buytime`.
- **Buy Anywhere** (`!buyanywhere [0-3|off|all|t|ct]` / `!ba`): Gets or sets `mp_buy_anywhere`.
- **Limit Teams** (`!limitteams [value]` / `!lt`): Gets or sets `mp_limitteams` (`0` = unlimited).
- **Auto Team Balance** (`!autoteambalance [on|off|1|0]` / `!atb`): Toggles or sets `mp_autoteambalance`.
- **Roundtime** (`!roundtime [minutes]` / `!rt`): Gets or sets `mp_roundtime` (and syncs `mp_roundtime_defuse` & `mp_roundtime_hostage` when `SyncRoundtimeModeCvars` is enabled).
- **Max Rounds** (`!maxrounds [rounds]` / `!mr`): Gets or sets `mp_maxrounds`.
- **Time Limit** (`!timelimit [minutes]` / `!tl`): Gets or sets `mp_timelimit` (`0` = unlimited).
- **Start Money** (`!startmoney [amount]` / `!sm`): Gets or sets `mp_startmoney` (auto-raises `mp_maxmoney` when `AutoRaiseMaxMoney` is enabled).
- **Infinite Ammo** (`!infiniteammo [0-2|off|clip|reserve]` / `!ammo`): Gets or sets `sv_infinite_ammo`.
- **Respawn on Death** (`!respawnondeath [on|off|1|0]` / `!autorespawn`, `!rod`): Toggles or sets `mp_respawn_on_death_ct` & `mp_respawn_on_death_t` (avoids conflicting with FunCommands `!respawn`).
- **Gravity** (`!svgravity [1-10000]` / `!servergravity`, `!grav`): Gets or sets server-wide `sv_gravity` (avoids conflicting with FunCommands `!gravity`).
- **Air Accelerate** (`!airaccelerate [value]` / `!aa`): Gets or sets `sv_airaccelerate`.
- **Auto-Bunnyhop** (`!bhop [on|off|1|0]` / `!autobhop`, `!bunnyhop`): Toggles or sets `sv_enablebunnyhopping` & `sv_autobunnyhopping`.
- **Cheats** (`!cheats [on|off|1|0]` / `!svcheats`): Toggles or sets `sv_cheats`.

---

## 🔐 Permissions & Releases

- **Default Permission:** `@css/root` (configurable via `BotPermission` and `ServerPermission`, and compatible with CounterStrikeSharp `admin_overrides.json`).
- **Releases:** Automatically built and published via `.github/workflows/build.yml` (both as part of the full `CS2-AdvancedAdmin-*.zip` bundle and as a standalone `CS2-SimpleAdmin_ServerBotManager-v*.zip` archive).
