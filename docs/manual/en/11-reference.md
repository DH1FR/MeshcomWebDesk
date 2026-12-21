# Reference

For looking things up: ports, files, commands and the layout of the settings.

## Ports

| Port | Protocol | Purpose |
|---|---|---|
| **5162** | TCP | WebDesk's interface (HTTP) |
| **5163** | TCP | Interface over HTTPS (only if set up) |
| **1799** | UDP | EXTUDP between node and WebDesk |
| **8001** | TCP | KISS/TCP on the node (only if switched on) |

## Starting with parameters

| Parameter | Effect |
|---|---|
| `--reset-password` | Switches access protection off |
| `--reset-password NEWPASSWORD` | Sets a new password |
| `MESHCOM_RESET_ACCESS=1` (environment variable) | Like `--reset-password`, for Docker without a shell |

Important values of the configuration file `appsettings.json` (or as the environment variable `Meshcom__<name>`, e.g.
`Meshcom__DeviceIp`):

| Name | Meaning |
|---|---|
| `DeviceIp` | IP address of the node |
| `MyCallsign` | Your callsign with SSID |
| `DataPath` | Folder for settings and data |
| `LogPath` | Folder for log files |

## Bot commands

`>` or `--` directly in front of the command, see [Automation](06-automation.md).

| Command | Reply |
|---|---|
| `>help` | List of all commands |
| `>version` | Version of WebDesk |
| `>time` | Date and time |
| `>mh` | Stations heard recently |
| `>ping` | Signal and path of the packet |
| `>rx` | How the bot station receives you |
| `>echo <text>` | Sends the text back |
| `--weather` | Weather data (only with the weather API set up) |

Plus the commands you create yourself.

## Variables

The complete table of variables (`{mycall}`, `{callsign}`, `{date}`, `{time}`, `{locator}`, `{last-qso}`, `{telemetry}`,
`{my-eirp}` …) is in [Writing messages](04-writing-messages.md). For auto-reply and bot there are in addition `{srctype}` and
`{srctype-label}`. The calendar beacon knows `{title}`, `{event_date}`, `{event_time}`, `{days_until}` and `{hours_until}`.

## Keys

| Key | Effect |
|---|---|
| **Enter** | Sends the message |
| **Tab** | Shows the replaced variables in the send bar |

## Meaning of the status displays

| Display | Meaning |
|---|---|
| 🔴 No socket | WebDesk cannot open the UDP port (it retries every 5 seconds) |
| 🟡 Waiting for signal | Port open, no packet from the node yet |
| 🟢 Receiving | Packets are arriving |
| ⚠️ Callsign? | The callsign (SSID) does not match the node |
| ● with time | Next beacon or telemetry |
| 🔔 / 🔕 | Sounds on / muted |
| 🔊 / 🔇 | Voice announcement on / off |

The delivery symbols (⏳ ✓ ✓✓ ☁️ ❌ 📬) are in [The interface](03-interface.md).

## Settings at a glance

The settings are arranged in five tabs. The search field at the top also finds a card through keywords.

| Tab | Cards |
|---|---|
| **🔌 Connection** | Nodes, KISS Hub, Station / RF Parameters, Console |
| **📡 Sending & automation** | Auto-Reply, Bot, Beacon, Calendar Beacon, Telemetry, Quick texts |
| **💬 Chat & display** | Chat & Monitor, Watchlist, Blacklist, Group labels, Language, Appearance, Web |
| **🔗 Integrations** | Weather API, MQTT, Webhook, QRZ.com, AI, Database |
| **🛠️ System** | Logging, Data Storage, Access from other devices, Access protection, Backup & Restore, License |

## Group labels and language

- Under **Group labels** you give display names to group numbers (e.g. `#262` → `DL`). The list is pre-filled with the official
  MeshCom groups and can be changed, exported and imported.
- The interface exists in **German, English, French, Italian and Spanish**. You choose the language under **Language**. It
  applies immediately. The manual is so far available in German and English.
- Your own translations or new languages go in as a JSON file – see the next section.

### Adding your own language or translation

German and English are built in; every other language is a plain JSON file. You can use one to improve a translation or add a
whole new language (e.g. Dutch or Polish) without waiting for a new version.

1. **Find the folder:** **Settings → Chat & display → Language** shows the folder for additional language files
   (`<DataPath>/languages/`). If it does not exist yet, create it. With **Docker** this is the mounted data folder, e.g.
   `./data/languages/` on the host.
2. **Create a file:** the easiest way is to download a **template**: under **Translation template** enter the language code
   (e.g. `nl`) and click **⬇ Download template**. The file `nl.json` contains every text of the interface with empty values – you
   only fill in the translations and the name of the language (`name`, e.g. `Nederlands`). If you enter the code of an existing
   language (`it`, `es`, `fr`), its current translations are already in the file. By hand, a file looks like this, one per language,
   e.g. `nl.json`:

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

   - The **English text is the key**, the translation follows it.
   - `code` is a lower-case language code (`nl`, `pl`, `pt-br`); `de` and `en` are reserved. `name` appears in the selection list,
     `flag` is optional.
   - Placeholders like `{0}` or `{1}` (callsign, count, time) must stay in the translation; you may move them.
   - An empty value is ignored and the English text is shown instead, so you do not have to translate everything.
3. **Load it:** under **Language** click **🔄 Reload language files** (or restart WebDesk). The new language now appears in the
   **UI Language** list; choose it and **Save**.

**Changing single texts of an existing language:** use the same `code` in your file (e.g. `fr`) and list only the texts you want
to change. They override the built-in ones, everything else stays.

**After an update:** new texts are missing from your file and show in English until translated. Download the template with the
same language code again: it contains every text of the new version together with your current translations (your file must be in
the language folder for that), and the new texts are empty. Fill in only those. With a clone of the source code,
`python scripts/check_translations.py nl` also shows what is missing.

**Limits:** the spoken announcements (text-to-speech) exist only for German, English, French, Italian and Spanish; in any other
language they are spoken in English. The manual itself is only available in German and English.

Would you like to share your translation with everyone? Send it as a pull request (`MeshcomWebDesk/Languages/xx.json`) – details in
[translations.md](https://github.com/DH1FR/MeshcomWebDesk/blob/master/docs/translations.md).

## Further guides

- [Node connection](https://github.com/DH1FR/MeshcomWebDesk/blob/master/docs/node-connection-en.md) and
  [KISS/TCP](https://github.com/DH1FR/MeshcomWebDesk/blob/master/docs/kiss-tcp-guide-en.md)
- [Docker update](https://github.com/DH1FR/MeshcomWebDesk/blob/master/docs/docker-update-en.md)
- [Telemetry with Home Assistant](https://github.com/DH1FR/MeshcomWebDesk/blob/master/docs/homeassistant-telemetry.md) and
  [unread alert](https://github.com/DH1FR/MeshcomWebDesk/blob/master/docs/homeassistant-unread-alert.md)
- [README with all features](https://github.com/DH1FR/MeshcomWebDesk#readme) and
  [what is new per version](https://github.com/DH1FR/MeshcomWebDesk/releases)

Back to [Welcome](00-welcome.md).
