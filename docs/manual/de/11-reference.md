# Referenz

Zum Nachschlagen: Ports, Dateien, Befehle und die Gliederung der Einstellungen.

## Ports

| Port | Protokoll | Wofür |
|---|---|---|
| **5162** | TCP | Oberfläche von WebDesk (HTTP) |
| **5163** | TCP | Oberfläche über HTTPS (nur wenn eingerichtet) |
| **1799** | UDP | EXTUDP zwischen Node und WebDesk |
| **8001** | TCP | KISS/TCP am Node (nur wenn eingeschaltet) |

## Starten mit Parametern

| Parameter | Wirkung |
|---|---|
| `--reset-password` | Schaltet den Zugriffsschutz aus |
| `--reset-password NEUESPASSWORT` | Setzt ein neues Passwort |
| `MESHCOM_RESET_ACCESS=1` (Umgebungsvariable) | Wie `--reset-password`, für Docker ohne Shell |

Wichtige Werte der Konfigurationsdatei `appsettings.json` (oder als Umgebungsvariable `Meshcom__<Name>`, z. B.
`Meshcom__DeviceIp`):

| Name | Bedeutung |
|---|---|
| `DeviceIp` | IP-Adresse des Nodes |
| `MyCallsign` | Dein Rufzeichen mit SSID |
| `DataPath` | Ordner für Einstellungen und Daten |
| `LogPath` | Ordner für Logdateien |

## Bot-Befehle

`>` oder `--` direkt vor dem Befehl, siehe [Automatik](06-automation.md).

| Befehl | Antwort |
|---|---|
| `>help` | Liste aller Befehle |
| `>version` | Version von WebDesk |
| `>time` | Datum und Uhrzeit |
| `>mh` | Zuletzt gehörte Stationen |
| `>ping` | Signal und Weg des Pakets |
| `>rx` | Wie die Bot-Station dich empfängt |
| `>echo <Text>` | Schickt den Text zurück |
| `--weather` | Wetterdaten (nur mit eingerichteter Wetter-API) |

Dazu kommen die Befehle, die du selbst anlegst.

## Variablen

Die vollständige Tabelle der Variablen (`{mycall}`, `{callsign}`, `{date}`, `{time}`, `{locator}`, `{last-qso}`,
`{telemetry}`, `{my-eirp}` …) steht in [Nachrichten schreiben](04-writing-messages.md). Für Auto-Reply und Bot
gibt es zusätzlich `{srctype}` und `{srctype-label}`. Die Termin-Bake kennt `{title}`, `{event_date}`, `{event_time}`,
`{days_until}` und `{hours_until}`.

## Tasten

| Taste | Wirkung |
|---|---|
| **Enter** | Sendet die Nachricht |
| **Tab** | Zeigt in der Sendeleiste die ersetzten Variablen |

## Bedeutung der Statusanzeigen

| Anzeige | Bedeutung |
|---|---|
| 🔴 Kein Socket | WebDesk kann den UDP-Port nicht öffnen (versucht es alle 5 Sekunden erneut) |
| 🟡 Warte auf Signal | Port offen, noch kein Paket vom Node |
| 🟢 Empfang OK | Pakete kommen an |
| ⚠️ Rufzeichen? | Das Rufzeichen (SSID) passt nicht zum Node |
| ● mit Uhrzeit | Nächste Bake oder Telemetrie |
| 🔔 / 🔕 | Töne an / stumm |
| 🔊 / 🔇 | Sprachansage an / aus |

Die Symbole der Zustellung (⏳ ✓ ✓✓ ☁️ ❌ 📬) stehen in [Die Oberfläche](03-interface.md).

## Einstellungen im Überblick

Die Einstellungen sind in fünf Reitern geordnet. Das Suchfeld oben findet eine Karte auch über Stichwörter.

| Reiter | Karten |
|---|---|
| **🔌 Verbindung** | Nodes, KISS-Hub, Station / HF-Parameter, Console |
| **📡 Senden & Automatik** | Auto-Reply, Bot, Bake, Termin-Bake, Telemetrie, Schnelltexte |
| **💬 Chat & Anzeige** | Chat & Monitor, Watchlist, Blacklist, Gruppen-Namen, Sprache, Erscheinungsbild, Web |
| **🔗 Integrationen** | Wetter-API, MQTT, Webhook, QRZ.com, KI, Datenbank |
| **🛠️ System** | Logging, Datenspeicherung, Zugriff von anderen Geräten, Zugriffsschutz, Datensicherung, Lizenz |

## Gruppen-Namen und Sprache

- Unter **Gruppen-Namen** vergibst du Anzeigenamen für Gruppennummern (z. B. `#262` → `DL`). Die Liste ist mit den
  offiziellen MeshCom-Gruppen vorbelegt und lässt sich ändern, exportieren und importieren.
- Die Oberfläche gibt es in **Deutsch, Englisch, Französisch, Italienisch und Spanisch**. Die Sprache wählst du unter
  **Sprache**. Sie gilt sofort. Das Handbuch gibt es bisher auf Deutsch und Englisch.
- Eigene Übersetzungen oder neue Sprachen legst du als JSON-Datei ab – siehe den nächsten Abschnitt.

### Eigene Sprache oder Übersetzung hinzufügen

Deutsch und Englisch sind fest eingebaut, alle anderen Sprachen sind einfache JSON-Dateien. Du kannst damit eine Übersetzung
verbessern oder eine ganz neue Sprache ergänzen (z. B. Niederländisch oder Polnisch), ohne dass dafür eine neue Version nötig ist.

1. **Ordner finden:** Unter **Einstellungen → Chat & Anzeige → Sprache** steht der Ordner für zusätzliche Sprachdateien
   (`<DataPath>/languages/`). Gibt es ihn noch nicht, legst du ihn an. Bei **Docker** ist das der eingebundene Datenordner,
   also z. B. `./data/languages/` auf dem Host.
2. **Datei anlegen:** Am einfachsten lädst du dir eine **Vorlage** herunter: Unter **Übersetzungsvorlage** gibst du den Sprachcode
   ein (z. B. `nl`) und klickst auf **⬇ Vorlage herunterladen**. Die Datei `nl.json` enthält alle Texte der Oberfläche mit leeren
   Werten – du trägst nur noch die Übersetzungen ein und den Namen der Sprache (`name`, z. B. `Nederlands`). Gibst du den Code
   einer vorhandenen Sprache ein (`it`, `es`, `fr`), stehen deren bisherige Übersetzungen schon in der Datei. Von Hand sieht eine
   Datei pro Sprache so aus, z. B. `nl.json`:

   ```json
   {
     "code": "nl",
     "name": "Nederlands",
     "flag": "🇳🇱",
     "strings": {
       "Settings": "Instellingen",
       "{0} min ago": "{0} min geleden"
     }
   }
   ```

   - Der **englische Text ist der Schlüssel**, die Übersetzung steht dahinter.
   - `code` ist ein kleingeschriebener Sprachcode (`nl`, `pl`, `pt-br`); `de` und `en` sind reserviert. `name` erscheint in der
     Auswahlliste, `flag` ist optional.
   - Platzhalter wie `{0}` oder `{1}` (Rufzeichen, Anzahl, Zeit) musst du in der Übersetzung behalten; du darfst sie verschieben.
   - Ein leerer Wert wird ignoriert, es erscheint dann der englische Text. Du musst also nicht alles übersetzen.
3. **Laden:** Unter **Sprache** auf **🔄 Sprachdateien neu laden** klicken (oder WebDesk neu starten). Die neue Sprache steht dann
   in der Liste **Oberflächensprache**; mit **Speichern** übernimmst du sie.

**Einzelne Texte einer vorhandenen Sprache ändern:** Verwende in deiner Datei denselben `code` (z. B. `fr`) und nenne nur die
Texte, die du ändern willst. Sie überschreiben die eingebauten, alles andere bleibt.

**Nach einem Update:** Neue Texte fehlen in deiner Datei und erscheinen bis zur Übersetzung auf Englisch. Lade die Vorlage mit
demselben Sprachcode erneut herunter: Sie enthält alle Texte der neuen Version samt deinen bisherigen Übersetzungen (dafür muss
deine Datei im Sprachordner liegen), die neuen Texte sind leer. Trage nur diese nach.
Mit einem Klon des Quellcodes zeigt außerdem `python scripts/check_translations.py nl`, was fehlt.

**Grenzen:** Die gesprochenen Ansagen (Sprachausgabe) gibt es nur für Deutsch, Englisch, Französisch, Italienisch und Spanisch;
in einer anderen Sprache werden sie auf Englisch gesprochen. Das Handbuch selbst gibt es nur auf Deutsch und Englisch.

Möchtest du deine Übersetzung für alle bereitstellen? Schick sie als Pull Request (`MeshcomWebDesk/Languages/xx.json`) – Details in
[translations.md](https://github.com/DH1FR/MeshcomWebDesk/blob/master/docs/translations.md).

## Weiterführende Anleitungen

- [Node-Verbindung](https://github.com/DH1FR/MeshcomWebDesk/blob/master/docs/node-connection-de.md) und
  [KISS/TCP](https://github.com/DH1FR/MeshcomWebDesk/blob/master/docs/kiss-tcp-guide-en.md)
- [Docker-Update](https://github.com/DH1FR/MeshcomWebDesk/blob/master/docs/docker-update-de.md)
- [Telemetrie mit Home Assistant](https://github.com/DH1FR/MeshcomWebDesk/blob/master/docs/homeassistant-telemetry.md) und
  [Ungelesen-Alarm](https://github.com/DH1FR/MeshcomWebDesk/blob/master/docs/homeassistant-unread-alert.md)
- [README mit allen Funktionen](https://github.com/DH1FR/MeshcomWebDesk#readme) und
  [Neuigkeiten je Version](https://github.com/DH1FR/MeshcomWebDesk/releases)

Zurück zu [Willkommen](00-welcome.md).
