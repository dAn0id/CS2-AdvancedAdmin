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

> **Erweitertes Bot- & Server-Management-Addon für [CS2-SimpleAdmin](https://github.com/daffyyyy/CS2-SimpleAdmin).**  
> Dieses Repository ist ein Fork von `daffyyyy/CS2-SimpleAdmin` und stellt das eigenständige Drop-in-Modul **`CS2-SimpleAdmin_ServerBotManager`** bereit. Es erweitert bestehende CS2-SimpleAdmin-Installationen über die offizielle `CS2-SimpleAdminApi` nahtlos um zusätzliche `!admin`-Menüs sowie Chat- und Konsolen-Befehle – **ohne das Core-Plugin zu verändern**.

---

## ⚙️ Requirements (Voraussetzungen)

Damit das Addon geladen werden kann, muss eine funktionsfähige **CS2-SimpleAdmin**-Installation vorhanden sein:

- **CS2 Dedicated Server** (Linux oder Windows)
- **[Metamod:Source](https://www.sourcemm.net/)**
- **[CounterStrikeSharp](https://github.com/roflmuffin/CounterStrikeSharp)** (`>= 1.0.369`, .NET 10 Runtime)
- **[CS2-SimpleAdmin](https://github.com/daffyyyy/CS2-SimpleAdmin)** (v1.9.x / .NET 10) inkl. Core-Abhängigkeiten:
  - `addons/counterstrikesharp/plugins/CS2-SimpleAdmin/`
  - `addons/counterstrikesharp/shared/CS2-SimpleAdminApi/CS2-SimpleAdminApi.dll`
  - [MenuManagerCS2](https://github.com/NickFox007/MenuManagerCS2) (für das `!admin`-Menü)
  - [PlayerSettingsCS2](https://github.com/NickFox007/PlayerSettingsCS2) & [AnyBaseLibCS2](https://github.com/NickFox007/AnyBaseLibCS2) (Abhängigkeiten von MenuManagerCS2)
  - Konfigurierte Datenbank für CS2-SimpleAdmin (MySQL oder SQLite)

---

## 📋 Notwendige Vorarbeiten (vor der Installation)

Prüfe vor dem Einspielen des Addons folgende Punkte auf deinem Server:

1. **Basis-Installation verifizieren:**
   Führe in der Server-Konsole `css_plugins list` aus und stelle sicher, dass `CS2-SimpleAdmin` und `MenuManager` ohne Fehler geladen sind und `!admin` im Spiel funktioniert.
2. **Shared API prüfen:**
   Vergewissere dich, dass die Datei `game/csgo/addons/counterstrikesharp/shared/CS2-SimpleAdminApi/CS2-SimpleAdminApi.dll` vorhanden ist (Bestandteil des regulären CS2-SimpleAdmin-Releases).
3. **Admin-Berechtigungen (`@css/root`) sicherstellen:**
   Alle Menüs und Commands dieses Addons erfordern standardmäßig das Flag **`@css/root`**. Stelle sicher, dass dein Account dieses Flag in CS2-SimpleAdmin (Datenbank / `css_addadmin`) oder in `addons/counterstrikesharp/configs/admins.json` besitzt. *(Das Flag lässt sich nach dem ersten Start in der Addon-Config frei anpassen.)*
4. **Kein Konflikt mit Core-Commands:**
   Das Addon registriert für den erweiterten Neustart standardmäßig `!advrestart` / `!restartround`, sodass bestehende CS2-SimpleAdmin-Commands wie `!rr`, `!restart` oder `!restartgame` unverändert weiter funktionieren.

---

## 🚀 Setup & Installation (Drop-in)

Das Modul kann direkt zu jeder bestehenden CS2-SimpleAdmin-Installation hinzugefügt werden:

1. **Release herunterladen:**
   Lade das aktuelle Archiv `CS2-SimpleAdmin_ServerBotManager-v*.zip` aus den **[GitHub Releases](https://github.com/dAn0id/CS2-AdvancedAdmin/releases)** herunter.
2. **In das Server-Verzeichnis entpacken:**
   Entpacke die ZIP-Datei direkt in dein `game/csgo/`-Verzeichnis. Danach muss folgende Struktur vorliegen:
   ```text
   game/csgo/addons/counterstrikesharp/plugins/CS2-SimpleAdmin_ServerBotManager/
   ├── CS2-SimpleAdmin_ServerBotManager.dll
   ├── CS2-SimpleAdmin_ServerBotManager.deps.json
   └── lang/
       ├── de.json
       └── en.json
   ```
   > **Hinweis:** Lege keine zweite `CS2-SimpleAdminApi.dll` in den Plugin-Ordner – das Addon nutzt automatisch die bereits vorhandene Shared-DLL aus `addons/counterstrikesharp/shared/CS2-SimpleAdminApi/`.
3. **Addon laden:**
   Starte den Server neu **oder** lade das Modul direkt im laufenden Betrieb über RCON / Server-Konsole:
   ```text
   css_plugins load CS2-SimpleAdmin_ServerBotManager
   ```
4. **Funktion prüfen:**
   - `css_plugins list` sollte `CS2-SimpleAdmin Server & Bot Manager` als geladen anzeigen.
   - Im Spiel `!admin` öffnen → als `@css/root`-Admin erscheinen die neuen Kategorien **Bot-Verwaltung** und **Server-Einstellungen** (automatisch in Deutsch/Englisch je nach `css_lang`).

---

## 🔧 Konfiguration

Beim ersten Laden wird automatisch eine Konfigurationsdatei erstellt:
```text
game/csgo/addons/counterstrikesharp/configs/plugins/CS2-SimpleAdmin_ServerBotManager/CS2-SimpleAdmin_ServerBotManager.json
```

Wichtige Einstellungen:
- **`BotPermission` / `ServerPermission`**: Standardmäßig `"@css/root"` – kann auf beliebige CounterStrikeSharp-Flags geändert werden (zusätzlich werden `admin_overrides.json`-Overrides pro Command respektiert).
- **`BotFillTargetCount`**: Standard-Spielerzahl für `!botfill` (Standard: `10`).
- **`SyncRoundtimeModeCvars`**: Synchronisiert bei `!roundtime` neben `mp_roundtime` auch `mp_roundtime_defuse` und `mp_roundtime_hostage` (Standard: `true`).
- **`AutoRaiseMaxMoney`**: Erhöht `mp_maxmoney` automatisch, falls `mp_startmoney` höher gesetzt wird (Standard: `true`).
- **`*Presets`**: Alle Auswahlwerte in den `!admin`-Untermenüs (z. B. `AiracceleratePresets`, `BuytimePresets`, `StartmoneyPresets`, `BotDifficultyPresets`).
- **`*Commands`**: Alle Command-Aliase sind frei anpassbar. Eine leere Liste `[]` deaktiviert den jeweiligen Command inkl. Menüeintrag.

---

## 🎛️ Funktionsübersicht

### Bot-Verwaltung (`!admin` → **Bot-Verwaltung** / **Bot Management**)
| Funktion | Commands | Beschreibung |
| :--- | :--- | :--- |
| **Mit Bots auffüllen** | `!botfill [Anzahl]`, `!fillbots` | Setzt `bot_quota_mode fill` + `bot_quota` (Standard: `10`; `0` kickt alle Bots) |
| **Bot hinzufügen** | `!botadd [random\|ct\|t] [Anzahl]`, `!addbot` | Fügt zufällige oder Team-basierte Bots (`bot_add`, `bot_add_ct`, `bot_add_t`) hinzu |
| **Bot kicken** | `!botkick [random\|all\|ct\|t\|<Name>]`, `!kickbot` | Kickt zufälligen Bot, gezielt per Name/Menü oder alle Bots |
| **Bots töten** | `!botkill [all\|ct\|t\|<Name>]`, `!killbot`, `!killbots` | Tötet alle lebenden Bots, ein Team oder einen einzelnen Bot |
| **Bot Join After Player** | `!botjoinafterplayer [on\|off\|1\|0]`, `!bjap` | Schaltet `bot_join_after_player` um oder setzt es gezielt |
| **Bot-Schwierigkeit** | `!botdifficulty [0-5\|easy\|normal\|hard\|expert]`, `!botdiff` | Zeigt oder setzt `bot_difficulty` (`0` = Einfach bis `3` = Experte) |

### Server-Einstellungen (`!admin` → **Server-Einstellungen** / **Advanced Server**)
| Funktion | Commands | CVar / Verhalten |
| :--- | :--- | :--- |
| **Restartgame** | `!advrestart [Sek]`, `!restartround` | `mp_restartgame <Sek>` (Standard: `2s`, Menü-Presets: `1, 2, 3, 5, 10`) |
| **Freezetime** | `!freezetime [Sek]`, `!ft` | Zeigt oder setzt `mp_freezetime` |
| **Buytime** | `!buytime [Sek]`, `!bt` | Zeigt oder setzt `mp_buytime` |
| **Limitteams** | `!limitteams [Wert]`, `!lt` | Zeigt oder setzt `mp_limitteams` (`0` = unbegrenzt) |
| **Autoteambalance** | `!autoteambalance [on\|off\|1\|0]`, `!atb` | Schaltet `mp_autoteambalance` um oder setzt es gezielt |
| **Roundtime** | `!roundtime [Min]`, `!rt` | Zeigt oder setzt `mp_roundtime` (+ `_defuse` & `_hostage`) |
| **Maxrounds** | `!maxrounds [Runden]`, `!mr` | Zeigt oder setzt `mp_maxrounds` (`0` = unbegrenzt) |
| **Startmoney** | `!startmoney [Betrag]`, `!sm` | Zeigt oder setzt `mp_startmoney` |
| **Airaccelerate** | `!airaccelerate [Wert]`, `!aa` | Zeigt oder setzt `sv_airaccelerate` |

*(Alle Befehle funktionieren im Chat mit `!`/`/` sowie in der Client- oder Server-Konsole mit `css_`-Präfix.)*

---

## 🛠️ Selbst bauen (Entwicklung)

Benötigt das **.NET 10 SDK**:

```bash
dotnet build Modules/CS2-SimpleAdmin_ServerBotManager/CS2-SimpleAdmin_ServerBotManager.sln -c Release
```

Die fertigen Plugin-Dateien liegen anschließend unter:
`Modules/CS2-SimpleAdmin_ServerBotManager/CS2-SimpleAdmin_ServerBotManager/bin/Release/net10.0/`

Weitere Details zum Modul findest du in [Modules/CS2-SimpleAdmin_ServerBotManager/README.md](Modules/CS2-SimpleAdmin_ServerBotManager/README.md).

---

## 📚 Upstream & Lizenz

- **Basis-Plugin:** [daffyyyy/CS2-SimpleAdmin](https://github.com/daffyyyy/CS2-SimpleAdmin) ([Wiki & Dokumentation](https://cs2-simpleadmin.daffyy.dev))
- **Lizenz:** GPL-3.0 – siehe [LICENSE](LICENSE).
