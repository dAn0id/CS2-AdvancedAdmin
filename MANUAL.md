# CS2-AdvancedAdmin · Panorama Edition 2.1.0

## Installation über SSH

Diese Anleitung gilt für Linux x86-64 mit SteamRT3. Getestet wurde die Panorama Edition mit CS2 1.42.0.2, Metamod 2.0 Build 1494, CounterStrikeSharp 1.0.381, .NET 10 und MultiAddonManager 1.7.5. Windows wurde nur als Build-Umgebung verwendet.

1. Stoppe die gewünschte Instanz und deren automatische Neustarts. Sichere `game/csgo` und die Datenbank. Bei einer vorhandenen SimpleAdmin-Installation lies zuerst den Abschnitt zur Migration.
2. Öffne eine interaktive SSH-Sitzung als Serverbesitzer und wechsle in das Serververzeichnis oder dessen Unterordner `game`. Ohne eindeutigen Pfad bietet der Assistent eine Serverauswahl an. Prüfe bei AMP immer den Port und das Instanzverzeichnis.
3. Starte den Assistenten mit curl und installierten CA-Zertifikaten.

```sh
(setup=$(curl -fsSL --retry 3 https://raw.githubusercontent.com/dAn0id/CS2-AdvancedAdmin/main/setup.sh) && sh -c "$setup")
```

Der Starter prüft Python ab 3.9 und bietet bei Bedarf die Installation über den Paketmanager an. Bei Start als root wechselt er nach Bestätigung zum Serverbesitzer. Der Starter prüft den SHA-256-Wert des festgelegten Python-Skripts. Der Assistent prüft die Downloads vor dem Entpacken.

4. Wähle das Profil und anschließend **Recommended**. **Preserve** registriert das Workshop-Item und lässt sonstige Einstellungen unverändert. **Production** und **Development** setzen die Timeouts auf 15 und 60 Sekunden, aktivieren den Download beim Einbinden und unterdrücken Loop-Shutdown-Meldungen. Production nutzt 3600 Sekunden Client-Cache ohne Debug-Ausgabe. Development deaktiviert den Cache und aktiviert Debug-Ausgaben. Die Profile gelten auch für WCS2 und alle weiteren Addons derselben Instanz. Bereits erkannte Abhängigkeiten bleiben erhalten. **Custom** erlaubt die gezielte Überprüfung einzelner Pakete. Bestätige den Download mit **y** und die Änderungsliste mit **INSTALL**. Mit **Q** kannst du vorher abbrechen.
5. Notiere das ausgegebene Backup-Verzeichnis. Starte den Server und prüfe die unten genannten Befehle. Der Installer vergibt keine Adminrechte.

## Manuelle Installation

Alle relativen Pfade beginnen unter `game/csgo/`. Entpacke die Pakete zuerst in einem separaten Verzeichnis. Übernimm jeweils den enthaltenen Verzeichnisbaum und vermeide ein doppeltes `addons/addons`.

1. Installiere [Metamod:Source 2.0](https://mms.alliedmods.net/mmsdrop/2.0/mmsource-2.0.0-git1494-linux.tar.gz). Füge in `gameinfo.gi` unter `SearchPaths` unmittelbar vor `Game csgo` einmalig die Zeile `Game csgo/addons/metamod` ein.
2. Installiere [CounterStrikeSharp mit .NET 10](https://github.com/roflmuffin/CounterStrikeSharp/releases/tag/v1.0.381) ab Version 1.0.381. Wähle das Linux-Paket mit Runtime.
3. Installiere [MultiAddonManager](https://github.com/Source2ZE/MultiAddonManager/releases/tag/v1.7.5) passend zur Steam-Runtime sowie [AnyBaseLib 0.9.4](https://github.com/NickFox007/AnyBaseLibCS2/releases/download/0.9.4/AnyBaseLib.zip) und [PlayerSettings 0.9.4](https://github.com/NickFox007/PlayerSettingsCS2/releases/download/0.9.4/PlayerSettings.zip). Bestehende kompatible Komponenten kannst du weiterverwenden.
4. Lade das [Serverpaket](https://raw.githubusercontent.com/dAn0id/CS2-AdvancedAdmin/2b72a511c7ad0045855c065fbfa5a765a451eb5e/dist/CS2-AdvancedAdmin-2.1.0.zip) herunter. Der SHA-256-Wert ist `095b90e9a8901746eba6526017476aa93db0755d51d191639d8579943905f3e4`. Übernimm den Ordner `addons`. Unter `addons/counterstrikesharp/plugins` liegen Kern, ServerBotManager, FunCommands und StealthModule. Die API liegt in `shared/CS2-SimpleAdminApi`. Der Fork behält die Verzeichnisnamen von SimpleAdmin für bestehende Module bei.
5. Setze in `cfg/server.cfg` einmalig `sv_hibernate_when_empty 0`. Damit laufen die Timer für die Initialisierung auf leeren Servern. Die CPU-Last im Leerlauf kann steigen.
6. Ergänze in `cfg/multiaddonmanager/multiaddonmanager.cfg` die ID des [Workshop-Items CS2-AdvancedAdmin](https://steamcommunity.com/sharedfiles/filedetails/?id=3861642963) in der vorhandenen Zeile `mm_extra_addons`. Entferne diese ID aus `mm_client_extra_addons`. Behalte alle anderen IDs bei.

Nur AdvancedAdmin

```cfg
mm_extra_addons "3861642963"
```

Gemeinsam mit WCS2

```cfg
mm_extra_addons "3861001356,3861642963"
```

7. Starte CS2. MultiAddonManager lädt das Item nach der Steam-Anmeldung und wechselt gegebenenfalls die Karte. Kontrolliere im Log den Eintrag `Adding search path` für jede ID. Bei `Access Denied` prüfe die Verfügbarkeit des Items per anonymem SteamCMD-Download, bevor du den Server für Spieler öffnest.

## Rechte und Konfiguration

Die Dateien unter `addons/counterstrikesharp/configs/plugins/` werden beim ersten Start angelegt. Der Kern verwendet standardmäßig SQLite im Plugin-Verzeichnis. In `CS2-SimpleAdmin/CS2-SimpleAdmin.json` kannst du `ServerIp` auf die IPv4-Adresse des bestehenden Eintrags in `sa_servers` setzen. Das ist bei NAT und einer gemeinsamen MySQL-Datenbank wichtig. Ohne eindeutige Adresse verwendet SQLite bei einer Wildcard-Bindung die lokale Identität `127.0.0.1:Port`. Bei MySQL lädt der Kern in diesem Fall nur globale Admins und protokolliert einen Fehler.

Bestehende Rechte in `addons/counterstrikesharp/configs/admins.json` bleiben erhalten. Für die Übersicht genügt `@css/generic`. Die Server- und Bot-Verwaltung benötigt standardmäßig `@css/root`. Vergib diese umfassenden Rechte nur an vertrauenswürdige Betreiber. Ein Beispiel für einen zusätzlichen Eintrag mit eingeschränkten Rechten ist unten gezeigt. Ersetze den Platzhalter durch die SteamID64 und füge den Eintrag in das vorhandene JSON-Objekt ein.

```json
{
  "Operator": {
    "identity": "STEAMID64",
    "flags": ["@css/generic"]
  }
}
```

Die Menüs folgen standardmäßig der CounterStrikeSharp-Sprache (`css_lang de` in der Spielkonsole). Die CS2-Sprache allein bestimmt diese Einstellung nicht. Unter `MenuConfig` in `CS2-SimpleAdmin.json` kannst du für einzelne Admins optional `"PlayerLanguages": { "STEAMID64": "de" }` setzen. Ersetze den Platzhalter durch die SteamID64. Unterstützt werden `de` und `en`. Entferne den Eintrag, um wieder der CounterStrikeSharp-Sprache zu folgen. WCS2 und die globale Serversprache bleiben unverändert.

Die Modulberechtigungen und Presets findest du in `CS2-SimpleAdmin_ServerBotManager/CS2-SimpleAdmin_ServerBotManager.json`. Starte nach Änderungen neu.

## Funktionsprüfung und Engine-Updates

- Prüfe nach einem Update zuerst die Metamod-Zeile in `gameinfo.gi`. Valve kann diese Datei ersetzen. Prüfe die Kompatibilität der installierten Metamod-, CounterStrikeSharp- und MultiAddonManager-Versionen sowie die Gamedata von CounterStrikeSharp.
- Verwende in der Serverkonsole `meta list`, `css_plugins list`, `mm_extra_addons` und `css_aa_status`. Nach dem Laden sollte `Server ready: True` erscheinen. `HUD: idle` ist vor dem ersten Öffnen normal.
- Verbinde einen Client neu. Prüfe `!admin`, Vor- und Zurückblättern, ein reversibles Preset, Abbrechen einer Aktion und Schließen. `!adminclose` gibt den Cursor frei. Teste mit WCS2 zusätzlich `!wcs` und die Reihenfolge beider Menüs.
- Fehlen Menüs, prüfe die Workshop-IDs auf Server und Client, starte CS2 nach einem Workshop-Update neu und kontrolliere `addons/counterstrikesharp/logs`. Es gibt keinen klassischen Menü-Fallback.
- Die Panorama Edition verwendet die HUD-Schnittstelle von CounterStrikeSharp. Die Tests erkennen bekannte direkte Signaturzugriffe und feste native Bindungen im Quellcode. Sie können weder geänderte CS2-Schemata noch den Client nach einem zukünftigen Update prüfen. Bei Fehlern vor dem Produktiveinsatz zuerst die passende Framework-Version auf einem Testserver validieren.

## Migration und Wiederherstellung

Stoppe für einen Wechsel vom ursprünglichen SimpleAdmin den Server. Sichere den vollständigen alten Kern, die gemeinsame API, Module, Konfigurationen und insbesondere `plugins/CS2-SimpleAdmin/cs2-simpleadmin.sqlite` oder die konfigurierte Datenbank. Verschiebe die alten Plugin- und API-Verzeichnisse aus den Ladepfaden. Installiere den neuen Kern zusammen mit der passenden API. Stelle die Datenbank vor dem ersten Start aus einer Kopie wieder her und prüfe die Serveridentität. Andere Plugins können MenuManager weiterhin benötigen.

Bei einem Schreibfehler versucht der Assistent, die gerade ausgeführten Dateischritte zurückzunehmen. Für eine spätere Rückkehr stoppe den Server und sichere neue Daten. Die ersetzten Dateien liegen unter `game/.advancedadmin-backup-*/` mit Pfaden relativ zu `game/csgo/`. Vergleiche `new-files.txt` mit der aktuellen Installation. Entferne nur Dateien, die seit der Installation unverändert geblieben sind und von keinem anderen Plugin benötigt werden. Stelle ersetzte Konfigurationen und bei einem Versionswechsel die zusammengehörigen alten Plugin-, API- und Datenbankstände wieder her. Laufzeitdaten und SQL-Migrationen sind vom automatischen Datei-Rollback ausgenommen.

## Diagnose nach einem Update

Führe im laufenden Betrieb als Serverbesitzer im Verzeichnis `game` folgenden Befehl aus.

```sh
(setup=$(curl -fsSL --retry 3 https://raw.githubusercontent.com/dAn0id/CS2-AdvancedAdmin/main/setup.sh) && sh -c "$setup" setup.sh doctor)
```

Für eine automatische Prüfung nach dem Serverstart kann ein Update-Hook `python3 -I setup.py doctor --game /pfad/game --profile development --console-log /pfad/aktuell.log` aufrufen. Das Profil und das aktuelle Konsolenlog sind optional. Nur mit Konsolenlog prüft doctor auch das Einbinden des Workshop-Items und bekannte Ladefehler. Der Befehl liest die letzten 4 MiB je Logdatei und ändert keine Serverdateien. Exitcode 0 meldet erfolgreiche Prüfungen. Bei fehlenden Nachweisen oder Fehlern ist der Exitcode ungleich 0. Der letzte HUD-Zustand bleibt bis zum ersten Aufruf üblicherweise `idle`. Prüfe die Darstellung zusätzlich im Spiel.

## Mapverwaltung

Unter `!admin → Manage Server → Change Map` erscheinen lokale Maps nach Spielmodus und Workshop-Maps in einer eigenen Gruppe. Die aktuelle Map steht markiert oben und ist gesperrt. Der Server prüft beim Laden und alle 60 Sekunden die lokalen VPKs in `game/csgo/maps` und die installierten Workshop-Pakete unter `steamapps/workshop/content/730`. Öffne das Menü erneut, um Änderungen zu sehen. Reine HUD-Addons und erkannte Test- oder Hintergrundmaps werden übersprungen.

In `CS2-SimpleAdmin.json` steuert `MapDiscovery` die Auswahl.

- `auto` (Standard) ergänzt leere Listen automatisch. Eine befüllte Liste ersetzt die Erkennung für ihre Quelle.
- `merge` kombiniert installierte Maps mit beiden Listen. Eigene Namen für Workshop-IDs haben Vorrang.
- `manual` zeigt ausschließlich konfigurierte Einträge.

Beispiel für eine feste Auswahl mit einer lokalen Map und einer Workshop-ID (Platzhalter durch die eigene ID ersetzen).

```json
{
  "MapDiscovery": "manual",
  "DefaultMaps": ["de_dust2"],
  "WorkshopMaps": {"My map": 1234567890}
}
```
