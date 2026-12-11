# CS2-SimpleAdmin Server & Bot Manager (Addon-Modul)

Drop-in-Addon-Modul für **[CS2-SimpleAdmin](https://github.com/daffyyyy/CS2-SimpleAdmin)** über die offizielle `CS2-SimpleAdminApi`. Erweitert das `!admin`-Menü sowie Chat-/Konsolen-Commands um fortgeschrittene **Bot-Verwaltung** und **Server-CVar-Steuerung**, ohne das Core-Plugin zu verändern.

---

## ⚙️ Requirements (Voraussetzungen)

- **Counter-Strike 2 Dedicated Server** (Linux / Windows)
- **[Metamod:Source](https://www.sourcemm.net/)**
- **[CounterStrikeSharp](https://github.com/roflmuffin/CounterStrikeSharp)** (`>= 1.0.369`, .NET 10)
- Laufende **[CS2-SimpleAdmin](https://github.com/daffyyyy/CS2-SimpleAdmin)**-Installation (v1.9.x / .NET 10) inkl.:
  - `addons/counterstrikesharp/plugins/CS2-SimpleAdmin/`
  - `addons/counterstrikesharp/shared/CS2-SimpleAdminApi/CS2-SimpleAdminApi.dll`
  - `MenuManagerCS2`, `PlayerSettingsCS2`, `AnyBaseLibCS2`

---

## 📋 Notwendige Vorarbeiten

1. Prüfen, dass `CS2-SimpleAdmin` und `MenuManager` über `css_plugins list` fehlerfrei laufen und `!admin` sich im Spiel öffnen lässt.
2. Sicherstellen, dass `addons/counterstrikesharp/shared/CS2-SimpleAdminApi/CS2-SimpleAdminApi.dll` vorhanden ist.
3. Sicherstellen, dass berechtigte Admins standardmäßig das Flag **`@css/root`** besitzen (später über die Config anpassbar).

---

## 🚀 Setup (Drop-in Installation)

### Option A: Fertiges Release installieren (empfohlen)
1. Lade `CS2-SimpleAdmin_ServerBotManager-v*.zip` aus den [GitHub Releases](https://github.com/dAn0id/CS2-AdvancedAdmin/releases) herunter.
2. Entpacke das Archiv direkt in dein `game/csgo/`-Verzeichnis. Zielstruktur:
   ```text
   game/csgo/addons/counterstrikesharp/plugins/CS2-SimpleAdmin_ServerBotManager/
   ├── CS2-SimpleAdmin_ServerBotManager.dll
   ├── CS2-SimpleAdmin_ServerBotManager.deps.json
   └── lang/
       ├── de.json
       └── en.json
   ```
3. Server neu starten oder live laden:
   ```text
   css_plugins load CS2-SimpleAdmin_ServerBotManager
   ```
4. Konfiguration nach dem ersten Start optional anpassen unter:
   ```text
   game/csgo/addons/counterstrikesharp/configs/plugins/CS2-SimpleAdmin_ServerBotManager/CS2-SimpleAdmin_ServerBotManager.json
   ```

### Option B: Selbst bauen (.NET 10 SDK)
```bash
dotnet build Modules/CS2-SimpleAdmin_ServerBotManager/CS2-SimpleAdmin_ServerBotManager.sln -c Release
```
Anschließend den Inhalt aus `Modules/CS2-SimpleAdmin_ServerBotManager/CS2-SimpleAdmin_ServerBotManager/bin/Release/net10.0/` (`CS2-SimpleAdmin_ServerBotManager.dll`, `CS2-SimpleAdmin_ServerBotManager.deps.json`, `lang/`) nach `game/csgo/addons/counterstrikesharp/plugins/CS2-SimpleAdmin_ServerBotManager/` kopieren.

---

## 🎛️ Features & Commands

### Bot-Verwaltung (`!admin` → Bot-Verwaltung / Bot Management)
- **Mit Bots auffüllen** (`!botfill [Anzahl]` / `!fillbots`, Standard: `10`): Setzt `bot_quota_mode fill` und `bot_quota <Anzahl>` (`0` kickt alle Bots).
- **Bot hinzufügen** (`!botadd [random|ct|t] [Anzahl]` / `!addbot`): Fügt einen oder mehrere Bots zufällig oder Team-basiert hinzu.
- **Bot kicken** (`!botkick [random|all|ct|t|<Name>]` / `!kickbot`): Kickt einen zufälligen Bot, gezielt per Name (exakt/Teilname), ein Team oder alle Bots.
- **Bots töten** (`!botkill [all|ct|t|<Name>]` / `!killbot`, `!killbots`): Tötet alle lebenden Bots, ein Team oder einen einzelnen Bot.
- **Bot Join After Player** (`!botjoinafterplayer [on|off|1|0]` / `!bjap`): Schaltet `bot_join_after_player` um oder setzt es gezielt.
- **Bot-Schwierigkeit** (`!botdifficulty [0-5|easy|normal|hard|expert]` / `!botdiff`): Zeigt oder setzt `bot_difficulty` (`0` = Einfach, `1` = Normal, `2` = Schwer, `3` = Experte).

### Server-Einstellungen (`!admin` → Server-Einstellungen / Advanced Server)
- **Restartgame** (`!advrestart [Sek]` / `!restartround [Sek]`): Führt `mp_restartgame <Sek>` aus (kein Konflikt mit Core-`!rr`).
- **Freezetime** (`!freezetime [Sek]` / `!ft`): Zeigt oder setzt `mp_freezetime`.
- **Buytime** (`!buytime [Sek]` / `!bt`): Zeigt oder setzt `mp_buytime`.
- **Limitteams** (`!limitteams [Wert]` / `!lt`): Zeigt oder setzt `mp_limitteams` (`0` = unbegrenzt).
- **Autoteambalance** (`!autoteambalance [on|off|1|0]` / `!atb`): Schaltet `mp_autoteambalance` um oder setzt es gezielt.
- **Roundtime** (`!roundtime [Min]` / `!rt`): Zeigt oder setzt `mp_roundtime` (inkl. `mp_roundtime_defuse` & `mp_roundtime_hostage`, wenn `SyncRoundtimeModeCvars` aktiv ist).
- **Maxrounds** (`!maxrounds [Runden]` / `!mr`): Zeigt oder setzt `mp_maxrounds`.
- **Startmoney** (`!startmoney [Betrag]` / `!sm`): Zeigt oder setzt `mp_startmoney` (erhöht optional `mp_maxmoney`, wenn `AutoRaiseMaxMoney` aktiv ist).
- **Airaccelerate** (`!airaccelerate [Wert]` / `!aa`): Zeigt oder setzt `sv_airaccelerate`.

---

## 🔐 Berechtigungen & Releases

- **Standard-Berechtigung:** `@css/root` (konfigurierbar über `BotPermission` und `ServerPermission` sowie CounterStrikeSharp `admin_overrides.json`).
- **Releases:** Werden automatisch über `.github/workflows/release-serverbotmanager.yml` erstellt (bei Änderungen am Modul auf `main`, bei Tags `serverbotmanager-v*` oder manuell via **Actions → Run workflow**).
