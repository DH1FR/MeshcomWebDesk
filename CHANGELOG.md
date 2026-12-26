# Changelog

## [1.20.4] – unreleased

### Improvements
- **Firmware 4.41a.12.24**: the console's **📻 LoRa** highlighting knows the new log format (`~1 … rx.pkt …`); older firmware is still coloured as before. New command cards `--beep dm`, `--beep group`, `--beep melody dm|group|alarm` and `--rxamp`.
- **`--wifi`**: the card applies to all boards and asks before switching WiFi off.

---

## [1.20.3] – 2026-12-23

### Bugfixes
- **Settings: white input fields** – password fields, the backup file name and the access-protection selection now look like the other fields.
- **Removed groups and bot commands came back** – a saved list that was shorter than the default list in `appsettings.json` was filled up with the default entries again when the settings were loaded. If you saved your settings with an affected version, remove the reappeared entries once more.

### Under the hood
- The settings page is split into components, one per section (MQTT, webhook, QRZ.com, database, AI, telemetry, calendar beacon, watchlist, appearance, chat & monitor); leftover unused files removed.

---

## [1.20.2] – 2026-12-23

### Improvements
- **☀️ UV index from firmware 4.41a** – the UV index the node reports (ext-UDP telemetry `uv`, KISS position comment `/S=`, values 0–20) is shown in the monitor (telemetry and position rows), in the map popup (heard stations and your own node) and in the MQTT payload. It is also a new **history metric "UV index"**: chart and sparkline, local history, MySQL (column `uv`, created or migrated automatically, only written when there is a reading) and InfluxDB (field `uv`).
- **📡 KISS stations show their sensor values** – a KISS position frame that carries sensor values (`/T= /O= /H= /P= /S=`) now updates the heard station like a telemetry packet. Before, stations heard over KISS showed no sensor values on the map or in the MH list.
- **🎛️ New console commands in the Command Helper** – cards for `--aprswxfields`, `--posprec`, `--posvalues`, `--uvtag`, `--tempswap`, `--posparmkeep` and `--heapmarks` (firmware 4.41a). Checked against firmware v4.41a.12.18 and v4.41a.12.20: the ext-UDP format and the `--info` lines WebDesk reads are unchanged.
- **🔄 Restart WebDesk from the update page** – **/update** (linked from Settings) has a **Restart WebDesk** button. The program stops cleanly so data is saved, then exits so Docker (restart policy), systemd or the Windows service starts it again; a manual install relaunches itself through a helper. With **Docker** the button also works from another device (access protection applies); every other install type only from the computer itself. It is refused for development runs and while an update is running, and the page reloads itself once the server answers again. The manual (chapter *Quick start and installation*, de/en) has a new section **Restarting WebDesk**.
- **🪟 One look for all windows** – new shared building blocks give MH list, charts, console, quick texts and bot commands the same header (icon, title, status, actions) and the same dialogs (**Esc**, click outside or ✕ closes; same sizes and footer). The old separate styles are gone.
- **🖥️ Console: one name, clearer toolbar** – the page is called **Console** everywhere (it was "NET Console" / "TLS Console"); the mode is a badge (*TLS*, *NET (HMAC)*, *Serial*). The toolbar is split into four groups, the node actions (Web, Firmware, OTA, Reboot) sit in one menu, and an empty console says which node it is connected to and what to do. The manual uses the new name.
- **🎛️ Command Helper easier to find things in** – the page is called **Commands**; its cards are sorted into 15 sub-groups with a **search** (name, description, unit), a filter **only what the node reports**, a chip bar that jumps to a group, and groups that stay folded (WebDesk remembers which are open). Harmless actions (no confirmation, e.g. queries) are one **Queries & actions** button bar. **☆ Favourites** put a command in a block at the top (saved per browser). The descriptions are translated (en/es/fr/it). The old mini console popup is removed.
- **🌐 Download a translation template** – **Settings → Language → Translation template**: enter a language code (e.g. `nl`) and **Download template** gives `nl.json` with every text of the interface and an empty value, plus the translations that already exist for that code – so it also brings an existing language (`it`, `es`, `fr` or your own file) up to date after an update. Put the filled file into the language folder and **Reload language files**. The manual (de/en) and `docs/translations.md` describe how to add your own language.
- **🌍 `--gateway`: all firmware servers** – the dropdown now offers **`srv HB`, `srv SP`, `srv HC` and `srv PA`** besides OE, DL and IT. **PA** is the new server for the Netherlands (firmware 4.41a; reachable over HAMNET only, so there is no gateway dashboard to read for it). `TT` (test server) is left out on purpose.

### Bugfixes
- **MH list: sorting by hops keeps local, direct and relayed apart** – sorting the hop column mixed the local entry (*0 hops*) with stations heard directly over LoRa (📡). The order now follows the icons: local / 0-hop entries first, then **📡 direct LoRa**, then **🌐 gateway (UDP)**, then relayed stations by hop count; equal keys are ordered by last heard (#37).
- **Plural forms in the MH list and telemetry preview** – the station counter built the plural by appending an "s" to the translated word ("Staziones" in Italian instead of "Stazioni"). It now uses real singular and plural texts, as does the *Preview LoRa Message(s)* heading in the telemetry settings (new key *Preview LoRa Messages* in es/fr/it) (#38).
- **Error logging** – unexpected errors in the chat, map and MH pages are now written to the log instead of being silently ignored.

---

## [1.20.1] – 2026-12-15

### Improvements
- **💳 PayPal link with the amount filled in** – the support form now asks for the **amount first** and uses it for both payment options. **PayPal** opens the payment page with the amount already entered (`paypal.me/DH1FR/12.50EUR`), **Wero** gets it as the amount to request. Some users could not type an amount on the bare `paypal.me` page (it stayed at 0,00 €), so they could not donate at all. The separate PayPal button is gone; the mail form is headed **Amount and payment** and now also needs the amount for the PayPal option (the e-mail says how much was donated). The form also takes an optional **e-mail address** (it goes into the mail), and for PayPal it offers callsign and e-mail as a one-line **note to copy** into PayPal's message field – paypal.me has no URL parameter for a note.
- **⟶ Via route in the chat history** – a message that reached you (or that you sent) through a via node now shows a small **⟶ via DJ4XI-12** mark behind its text in the chat window, not only in the monitor line; the tooltip shows the whole route (sender ⟶ relay hops ⟶ via nodes ⟶ destination). Messages without via routing look as before. Until now the route was only visible in the monitor, so a message sent by a secondary node (e.g. -61 via the gateway -12) looked like a direct one in the chat (#25).

### Bugfixes
- **Time-sync broadcasts: text shown, no duplicates in the monitor** – the network time-sync packets (`{CET}2026-12-14 08:44:56`) were already kept out of the chat and the *All* group and shown in the monitor only, but the monitor hid every text starting with `{` (meant for raw JSON), so the row showed only sender and path without the time. The text is now displayed. The same packet also showed up **twice** when it reached WebDesk twice (KISS and ext-udp both active, or delivered twice by the mesh) – the monitor rows skipped the duplicate check that chat messages go through; time-sync packets now use it too. They still do not open or fill any chat tab.
- **AI connection test: no false "Request failed"** – the *DB + API test* in **Settings → Integrations → AI / QSO summary** reported "❌ API: Request failed" even when no request had been sent, because there were simply no direct messages for the tested callsign. It now says **"⚠️ API: Not tested – no messages for this callsign."** and skips the API call; if the call returns nothing for another reason, the message reads "Request failed, or no messages within the summary period" (the *Summary period (days)* setting also limits which messages are sent). Reported by IU5VKF in a test with a local MLX server (#34).

---

## [1.20.0] – 2026-12-12

### Improvements
- **🔀 Conditions in texts** – a text can now decide what it says. A block `{= … }` is calculated and replaced by its result, e.g. `{=if({tele:Rain} > 0, 'it is raining', 'dry')}` or `{=if({node-temp} < 3, 'black ice', '')}`. Inside a block the variables are written as usual (`{node-temp}`), a measured value is the bare number there (`22.5`, not `22.5°C`), text goes between single quotes, and a value that is not available is *empty* – `has({node-temp})` asks for it. Comparisons (`< > <= >= = !=`), `and` / `or` / `not`, `if`, `ifs` (several branches), calculating and `Round`, `Min`, `Max`, `Abs` … are available (the expressions are evaluated by the small NCalc library – no scripting, no access to anything but the variables). Works in beacon, calendar beacon, auto-reply, bot commands, quick texts and the send bar. A block that cannot be evaluated gives an empty text and a log entry; in **Settings** a line under the text field shows a **preview** of the finished text or says what is wrong, and the length counter / packet warning counts the *finished* text. Values from outside (callsigns, names, measured values) are handed to the expression as data, never pasted into it.
- **🕐 Time variables** – `{hour}`, `{minute}`, `{weekday}` (1 = Monday … 7 = Sunday), `{day}` and `{month}` for such conditions, e.g. a beacon that only says *QRT time* at night.
- **📅 Calendar beacon variables in conditions** – `{days_until}` and `{hours_until}` are numbers inside a block (`{=if({days_until} < 2, 'tomorrow', 'soon')}`), `{title}`, `{event_date}` and `{event_time}` text.
- **↗ Own window for quick texts** – **Settings → Quick Texts** has the same **Own window** button (with an icon) as the log files: the editor opens in a separate browser window (`/quicktexts`, no menu) with its own *Save*. Changes made there appear in Settings right away and the other way round; what you typed but did not save yet is kept when something else is saved. The send bar picks up the new list at once.
- **↗ Own window and multi-line responses for bot commands** – **Settings → Bot** gets the same **Own window** button for the custom commands (`/botcommands`, own *Save*, kept in step with Settings). The response is now a multi-line field like the quick texts (up to 2000 characters, grows with its text, fixed-width font, live preview and packet count), so a longer `{= … }` script is readable and editable; line breaks and indentation become one blank in the reply. A long reply is split into several packets as before. Output of external scripts is passed on unchanged.
- **📝 Log viewer in the browser** – **Settings → System → Logging** now lists the log files (the Serilog files and the console logs) with size and date. A click shows the last 200–2000 entries of a file, warnings and errors coloured, with a text filter, a level filter (all / warnings and errors / errors only) and optional auto refresh every 5 s; stack traces stay together with their entry. The ⬇ button downloads the whole file – the operating system opens it in your default editor, which also works with Docker on a server. Only plain `*.log` files from the log folders can be reached, and the page is covered by the access protection like everything else. **↗ Own window** opens the selected file in a separate browser window (`/logs?name=…`, no menu, the log fills the window) – handy on a second screen.
- **{=} Format button for conditions** – next to a quick text or a bot response that contains a `{= … }` block, **Format** lays a long expression out over several lines (one argument per line, indented by nesting). Only blanks and line breaks change – the sent text stays the same; quoted text and variables are untouched; formatting twice changes nothing.
- **⚡ Longer, multi-line quick-text source** – a quick text is now a multi-line field of up to 2000 characters (was 149), so that a longer condition fits and can be written readably over several lines with indentation. A message is one line, so every line break (with the indentation after it) becomes a single blank when the text is expanded – in a block `{= … }` it is just white space. The counter shows the length of the finished text, which must still fit into 149. An expression block itself may now be up to 2000 characters (was 500). The field grows with its text (long lines that wrap included, up to 60 % of the window height, then it scrolls), uses a fixed-width font, and the counter and the preview update while you type.
- **🤖 Own / local LLM server for the AI features** – with the provider *OpenAI* a new field **Own server** (`Ai.OpenAiEndpoint`) takes the base URL of any OpenAI-compatible server, e.g. `http://192.168.1.22:8000/v1` (Ollama, LM Studio, vLLM, llama.cpp, MLX …). WebDesk then calls `<url>/chat/completions`; a full `…/chat/completions` address is accepted too. The API key becomes optional, the model name is typed in freely, the automatic model choice and the OpenAI balance check (which only make sense for api.openai.com) are skipped, and requests may take up to 5 minutes for a slow local model. Empty field = unchanged behaviour (api.openai.com) (#34).

### Bugfixes
- **Own window on iPhone / iPad: too large, no way back** – the own-window pages had no way to leave (an installed app has no browser bar) and used `100vh`, which on iOS is taller than the visible area, so the bottom was cut off and could not be scrolled. They now use `100dvh` and the safe-area insets, and on touch devices show a **✕ Close** button (closes the window, otherwise leads back to Settings). On phones (small touch screens, also held sideways) the **Own window** button is hidden – a phone shows one page at a time anyway; tablets keep it. The quick-text and bot-command lists also show **one card per entry** on screens up to 700 px wide (Android and iPhone in Settings): before, six squeezed columns made the response field 93 px wide and pushed the delete button off the screen.
- **Settings: fields and long paths ran over the right edge** – the input fields in Settings were about 22 px wider than their column (no `box-sizing: border-box`), and long unbreakable text such as the *effective path* under *Log path* / *Data path* did not wrap. Both now stay inside the page.
- **Docker: `docker compose pull` failed** – `docker-compose.yml` named its image `meshcom-webdesk:latest`, which exists in no registry (*pull access denied*). It now uses `ghcr.io/dh1fr/meshcomwebdesk:latest`: `docker compose pull` fetches the published image, `docker compose up -d --build` still builds from source (#32).
- **Docker: `./keys` stayed empty** – the compose files keep the Data Protection keys in `./keys` only through `DATAPROTECTION_KEYPATH=/app/keys`; without that line they end up in `./data/keys`. Comments in both compose files and the README now say so (#33).

---

## [1.19.4] – 2026-12-11

### Improvements
- **🌡️ Single telemetry values as variables** – the values of the telemetry mapping can now be used one by one in texts, not only as the whole `{telemetry}` string: `{tele:Label}` gives one value with its unit (e.g. `{tele:temp.out}` → `22.5°C`), and entries that have a *role* in the mapping also get a short name – `{temp}`, `{humidity}`, `{pressure}`, `{temp2}`, `{qnh}`, `{gasres}`, `{co2}`. A value that is not available (not configured, file missing or stale) becomes empty. They work wherever variables work: send bar, beacon, calendar beacon, auto-reply, bot commands, quick texts.
- **{} picker and variable tables show the telemetry values** – the **{}** picker in the send bar lists *Telemetry: Label* rows with the current value (only for values that are configured **and** present), and the variable reference tables in Settings (auto-reply, bot commands, quick texts) show the same rows with their current value.
- **One variable list** – the variables are now defined in a single place; the **{}** picker and the three reference tables in Settings are generated from it, so they always list the same variables (the quick-text table now also has `{srctype}` and `{srctype-label}`).
- **📟 Measured values of the main node and of the chat partner as variables** – the values the nodes report in their own telemetry packets can now be used in texts: `{node-temp}`, `{node-temp2}` (OneWire probe), `{node-hum}`, `{node-press}`, `{node-batt}` (battery) and `{node-alt}` (altitude) for the **main node**, and `{dest-temp}`, `{dest-temp2}`, `{dest-hum}`, `{dest-press}`, `{dest-batt}` for the **chat partner** (e.g. an auto-reply “it is {dest-temp} at your place”). Values that were reported more than 2 hours ago, or never, stay empty instead of showing old numbers. They also appear in the **{}** picker and in the variable tables in Settings. These are independent of the telemetry file: `{temp}` and `{tele:…}` stay your own sensors, `{node-…}` is what the node itself reports.
- **🔕 CQ detection can be switched off** – new switch **CQ detection active** in **Settings → Watchlist** (on by default). When it is off, CQ calls are not evaluated at all – no toast, tone, voice announcement or desktop notification, neither in groups nor to everybody (the *CQ calls to everybody* switch is greyed out then). The switch is part of the settings backup.

### Bugfixes
- **📢 CQ detection: fewer false alarms** – a message that only talks *about* CQ (e.g. “is that a CQ?”) was treated as a CQ call, because any standalone “CQ” anywhere in the text counted. Now the message has to *open* with the call: “CQ” must be among the first three words (a leading callsign is fine, e.g. `IY6GM CQ 144300`), must not be followed directly by a question mark (“CQ?”) and must not follow an article or negation (“a CQ”, “no CQ”, “kein CQ”, “un CQ”). Calls like `CQ de OE6TZD` or `CQ, CQ, CQ de DL1ABC anybody?` are still detected; `CQ/DL` and `CQ-DL` stay ignored.

---

## [1.19.3] – 2026-12-06

### Improvements
- **🌡️₂ Second temperature (OneWire / outdoor probe)** – MeshCom nodes report two temperatures: `temp1` (internal sensor, APRS `/T=`) and `temp2` (OneWire probe such as a DS18B20 or an outdoor sensor, APRS `/O=`, shown as *Tout* on the node's own web page). WebDesk received `temp2` from the EXTUDP telemetry but then dropped it. Now it is kept and shown as **🌡️₂** in the monitor, in the map popups (also for your own station) and in the 24-hour trend lines of the MH card; the large **Charts** page offers it as *Temperature 2*. Over **KISS/TCP** the `/O=` value of position frames is now read as well, which was missing completely. A mapping entry with the role *temp2* (Settings → Telemetry) now also fills your own map popup.
- **📈 Pick a point on the Charts page** – a click (or tap) in a chart now selects the data point nearest to the pointer and shows its station, time and value **with unit** in a label next to a marker and a guide line (e.g. `DL1AAA-1 · 04.12.2026 07:24 · 13,0 °C`). A second click on the same point – or a click far from every point – clears it. The value used to appear only as a hover tooltip, which a touch screen does not have.
- **🎛️ Command helper fills itself on first open** – when you open **Commands** from the Console window while the console is connected, WebDesk now queries the node status (`--info`) once on its own, so the values are filled right away instead of showing “–” until you press *Refresh*. It happens once per connection (again after a reconnect or a settings change); the *Refresh* button still works as before.
- **⌨️ Command history in the console** – on the **Console** page the up and down arrow keys (**↑ / ↓**) now walk through the commands you sent before, like in a terminal; what you had typed so far comes back when you go past the newest one. The last 100 commands are kept in the browser (they survive a reload), the same command sent twice in a row is kept once, and commands that set a node password (`--passwd`, `--password`, `--pwd`) are never stored.
- **🎛️ New firmware commands in the command helper** – the helper now has cards for the commands that the MeshCom firmware has added: **network** – `--setnet` (gateway network auto / inet / hamnet, replaces `--sethamnet` / `--setinet`), `--mtu`, `--setudpcall`, `--blockcall`, `--remotemgmt`, `--rmstrictsecurity` and the APRS-IS weather report (`--aprswx`, `--aprswxint`, `--aprswxcall`, `--sendaprswx`); **system** – `--autoupdate`, `--updchan`, `--update` (check / status / install / apply), `--settz`, `--id`, `--stor`, `--gpiocontrol`, `--charge led` and the T-Deck display commands `--bl`, `--bl auto`, `--bl mode`, `--theme`, `--chatfont`; **sensors** – `--uv`, `--wind`, `--windpin`, `--windcal`. Where the firmware answers a query (e.g. `--setnet`, `--blockcall`, `--aprswx`, `--theme`), the card shows the current value after *Refresh*. Cards with a fixed list of options now have the first option preselected, so *send* no longer waits for you to pick another one first. Note: `--update install` / `apply` start a firmware update and reboot the node without further confirmation.
- **🔵 Bluetooth hub on the About page** – a link to the [MeshCom UDP Bluetooth Hub](https://github.com/DH1FR/MeshComUDPBluetoothHub) repository next to the WebDesk repository link.
- **🆕 Firmware v4.41a** – WebDesk was checked against the new MeshCom firmware v4.41a: the EXTUDP data format and the `--info` lines that WebDesk reads are unchanged. Three new board types are shown by name: **FakeTec v4** (id 62), **Ebyte EoRa-S3** (63) and **KFR-LR2012-V1** (64). The command helper has cards for the new commands `--applink` (phone app over the LAN, port 8002), `--wifi` (T-Deck), `--beep`, `--beep alarm`, `--lowbattsleep` (T-Beam 1W) and `--relaynoise`.

### Bugfixes
- **🌡️ 0 °C / 0 % for stations without a sensor** – the node always puts `temp1`, `temp2` and `hum` into its EXTUDP telemetry and uses `0` for “no sensor” (its own APRS text leaves these fields out then). WebDesk took the `0` as a measurement: the map popup showed a false `0.0°C` / `0%`, the history charts drew a flat zero line, and a `0` overwrote the last real value in the MH list. Now `0` (humidity: `0` or less) counts as “no value”. The monitor already hid it.
- **📡 EXTUDP telemetry could be switched off at exactly 0.0 °C** – WebDesk checks whether the node firmware applies the values by waiting for the echo of what it sent. A value of exactly `0.0` (e.g. an outdoor temperature at the freezing point) cannot come back as a measurement, so the firmware could be wrongly judged “not supported” and EXTUDP telemetry stopped until the next restart. Values of `0` are no longer part of that check.
- **😀 Emoji button hidden on a touch notebook with mouse** – the emoji picker next to the message field was hidden whenever the browser reported touch as the primary input, which a Surface Pro with a mouse and keyboard still does. It is now hidden only on touch devices with a narrow display (phones); tablets and touch notebooks keep it.
- **📅 Calendar beacon could miss a minute** – the beacon service checked once per minute with a fixed 60-second wait, so the moment of the check slowly drifted through the minute and, every now and then, one whole minute was skipped. A calendar beacon (or an announcement lead time) scheduled exactly in that minute was then not sent, without any log line. The service now wakes up right after every full minute and checks every minute since the last check, so none can be lost. After a long pause (e.g. the computer was suspended) only the last 5 minutes are caught up, so nothing that is long over gets announced afterwards. A restart in the very minute of a beacon still skips that minute, as before, so it is not sent twice.
- **📱 QR code dialog hidden behind the map** – on the **Map** page the dialog of the 📱 **QR** button opened underneath the map: the zoom buttons, markers, legend and attribution of the map were drawn on top of it. The dialog sits in the top bar, whose layer was lower than the layers the map uses. While the dialog is open the top bar now lies above everything; afterwards it returns to its normal layer.

---

## [1.19.2] – 2026-12-03

### Features
- **😀 Emoji picker in the send bar** – for computers without an emoji keyboard (remote desktop, Windows Server, Linux, Raspberry Pi): the **😀** button next to **{}** opens a picker with more than 200 emoji in eight groups – including a **Ham radio** group (📡 📻 🗼 🎙️ 🌐 🌌 🚨 📬 ⛰️ ⛺ …) – plus a *recently used* tab (remembered in the browser). A click inserts the emoji at the cursor; the picker stays open for several in a row. The tooltip shows the `:shortcode:` and what the emoji costs in the packet (usually 12 bytes). Only simple emoji (no skin tones, nothing newer than Unicode Emoji 11), so Windows 10 and older Linux fonts draw them. Hidden on phones and tablets, which have an emoji keyboard of their own. No external library, works offline.
- **`:shortcodes:` become emoji** – with *Convert emoticons to emoji* switched on, texts such as `:heart:`, `:coffee:`, `:73:`, `:88:`, `:qsl:`, `:sota:` or `:mast:` are converted as well (like `;-)`), while typing and when sending.
- **Emoji font fallback** – the page now names *Segoe UI Emoji*, *Apple Color Emoji* and *Noto Color Emoji*, so emoji come out in colour instead of as monochrome symbols. The manual explains what to install on Linux (`fonts-noto-color-emoji`) if boxes appear.

### Improvements
- **👤 Names in the MH list without QRZ.com** – the *Name / Location* column now shows the first name that operators enter on their node (field *Operator* of the MeshCom gateway pages), so a QRZ.com account is no longer needed. Only entries that look like a first name are used (no places, locators, frequencies or device texts, none from club / relay callsigns such as DB0xxx); the lowest SSID wins. With QRZ.com on, the home location is added and QRZ.com fills in where the network has no name. The names are loaded on demand (every 30 minutes at most) and kept in memory only.

### Bugfixes
- **📱 Menu bar cut off on narrow screens** – on phones and tablets (and in narrow browser windows) the top menu bar could be wider than the screen, so the last entries (*Clear*, *About*, *Help*) could not be reached without turning the device; the switch to icons only happened at a fixed width (600 px) and ignored how many links there were (*Web* and *NET Console* are optional) or how long the texts are (translations). Now WebDesk measures the real space: the labels disappear as soon as they do not fit, and if even the icons do not fit (e.g. a 360 px phone with all links) the bar scrolls sideways – by finger or mouse wheel, with a fade at the edge that still has links, and the current page is scrolled into view. On phones the side margins and gaps are a little smaller, so 375 px wide phones show all standard links without scrolling.

---

## [1.19.1] – 2026-11-30

### Features
- **Live view on the map (⚡ Live)** – when a packet arrives (message, position, telemetry, ACK), the map highlights its path for a few seconds: from the sender over the relays to your node, with a label such as `DL1AAA-1 → * · MSG` and a dot running along the line. Colour by type: blue message, green position, purple telemetry, gold ACK. Only hops whose position is known are drawn. The animation uses a fixed duration and is **only a visual aid** – WebDesk knows when the packet arrived, not how long it spent on each hop. The **⚡ Live** button in the map's bar switches it off (remembered in the browser); it works only while the map page is open, shows at most 20 paths at a time, is skipped in a hidden tab and respects the system setting *reduce motion*.

### Improvements
- **⇄ Tab bar mode** – the new button at the far left of the tab bar switches the tab bar between *auto* (⇄ A, one row only when many tabs are open), *always one row* (⇄ 1) and *always wrapped* (☰). Remembered per browser.
- **🖱️ Mouse wheel scrolls the tab bar** – with many tabs open (one-row view) the wheel over the tabs scrolls sideways, so no touch display is needed.
- **📍 100 km button on the map** – next to *50 km* and *25 km*, zooms the map to a radius of 100 km around your station.
- **External commands work without a license** – external scripts for bot commands and calendar beacons no longer need a license key. The 🔒 hints in the settings and the "requires a license" reply are gone. WebDesk is completely free; the callsign license (PayPal donation) only shows your callsign in the header.
- **Clearer license hint** – the header now says **☕ License with callsign?** instead of "Free – License via PayPal?", which could be misread as a limitation. The ☕ icon stays when the window is narrow; a click still leads to the support section, and the tooltip explains how to get a license.
- **User manual completed and corrected** – new: *Charts*, *Web pages*, reading and correcting the node settings over the net console, data retention and the UDP retry. Corrected: the signal colours on the map (green better than −105 dBm, yellow better than −115 dBm; SNR counts too) and the name of the 🔍 *Check* button.

---

## [1.19.0] – 2026-11-29

### Features
- **User manual in the app (❓ Help)** – WebDesk now has a manual of its own, in **German and English**. **❓ Help** opens it inside the application (page `/help`: chapter list on the left, text on the right) instead of a page on GitHub. It works **without an internet connection** and always matches the installed version, because the Markdown files are built into the program. It consists of a welcome page and eleven chapters: *Quick start and installation*, *Connecting the node*, *The interface*, *Writing messages*, *Notifications*, *Automation*, *Map and range*, *Integrations*, *Security and access*, *Backup, maintenance and troubleshooting* and a *Reference* (ports, parameters, bot commands, settings at a glance). The language follows the interface language; the other languages show the English text with a note. The same files are on GitHub in `docs/manual`.
- **Trend sparklines (last 24 h)** – the station card in the **MH list** and the hover popup of a callsign in the chat now show small trend lines for the last 24 hours: temperature 🌡️, humidity 💧, pressure 🧭, battery 🔋, RSSI and SNR, each with the latest value (min/max in the tooltip). They are loaded when you hover, cached for a minute, and rows without enough data are simply left out. The data comes from the configured database; without a database (or if it is unreachable) WebDesk uses a **built-in local history** instead: 15-minute averages per station, kept for 7 days in `telemetry-history.json` in the data folder (so it also survives restarts and updates in Docker).
- **Database: how long to keep the data** – **Settings → Database → Keep data**: *Unlimited* (default, nothing changes for existing installations), 30, 90, 180 or 365 days. **MySQL / MariaDB:** WebDesk deletes older rows of the monitor table once a day (in small batches, never touching other tables). **InfluxDB:** the retention rule of the bucket is set to the chosen period (the token needs write access to buckets); *Unlimited* never changes an existing rule. The minimum is 7 days. **🧹 Check cleanup** shows how many entries would be deleted and asks before deleting anything.
- **Charts page (📈)** – a new menu entry with large line charts: choose one or more measurements (temperature, humidity, pressure, battery, RSSI, SNR), pick up to five stations from a list (sorted by latest data, with the age of the last value) and compare them in one chart. **➕ Add another chart** adds further blocks below, each with its own stations and measurements; all share the time range (24 hours up to 90 days). Your selection is remembered in the browser. Hover a point for the exact value and time; gaps in the data stay visible. Reachable from the new 📈 link in the sparkline box of a station card. The history comes from the configured database (MySQL / InfluxDB) or from the built-in local history (7 days).

### Improvements
- **Variable picker `{}` in the send bar** – the list is now compact (at most 440 px wide, anchored above the button) instead of spanning the whole width of the window.
- **Support area easier to find** – the unlicensed hint in the header now shrinks to a 💛 icon on narrow windows instead of disappearing, and it jumps straight to the support section on the About page. On unlicensed installs that section is now shown first on the About page; the mail form is headed **E-mail template**.
- **Warning for bot commands in groups** – a message that starts like a bot command (`--cmd` or `>cmd`) and is about to be sent into a group or broadcast tab now asks for confirmation first, because everybody there sees it and bots may answer in public. *Cancel* puts the text back into the input field.

### Bugfixes
- **UDP socket is retried after a failed start** – if the UDP socket could not be opened at startup (typically "The requested address is not valid in this context" because Wi-Fi/DHCP had no IP yet after boot or standby), WebDesk used to stay red until it was restarted. It now retries every 5 seconds with the current settings and turns green on its own as soon as the address is available.

---

## [1.18.4] – 2026-11-28

### Features
- **Optional access protection (password)** – WebDesk can now ask for a shared password so that not everybody in the local network can open it. **Settings → System → Access protection**: choose *Only from other devices* (recommended – the PC running WebDesk gets in without a password, phones, tablets and other PCs log in once per device and stay logged in for 90 days), *Always* (this PC too) or *Off* (default, nothing changes for existing installations), enter the password twice and press *Apply* – it takes effect at once and this browser is signed in automatically. Also there: *Sign out all devices* and *Sign out this device*. The password is stored only as a salted PBKDF2 hash in `<DataPath>/access.json` (not part of the settings backup, not touched by *Save*); wrong passwords are throttled per address (5 tries, then 30 s doubling up to 5 min). A small standalone login page (`/login`) is shown in the interface language; everything else – pages, the live connection and the `/api/*` endpoints – needs the login. `POST /api/telemetry` keeps its own `X-Api-Key` and stays reachable for Home Assistant & co. If WebDesk also listens on https (profile `lan-https`, port `5163`), a protected request over plain http from another device is redirected there first so the password does not cross the network in clear text; otherwise the login page warns that the connection is not encrypted. **Forgot the password?** Start WebDesk once with `--reset-password` (switches the protection off; `--reset-password NEWPASSWORD` sets a new one), in Docker `docker exec <container> ./MeshcomWebDesk --reset-password`, or – without a shell – start the container once with `MESHCOM_RESET_ACCESS=1` (remove it afterwards). A running WebDesk picks the change up within seconds. The 📱 QR dialog now only warns about missing protection when none is set.
- **All gateway dashboards are queried by default** – the gateway highlight list and the "last seen on the server" presence now read all built-in MeshCom dashboards (OE, DL, IT, HB, SP) instead of OE only. The dashboards hardly overlap (about 880 gateways in total, OE alone knows only about 480), so with the old default many gateways were not marked and many nodes showed no server presence. New option **Settings → Gateway source → All (OE, DL, IT, HB, SP)**, now the default; a single dashboard or *None* can still be chosen. At the update every installation is switched to *All* once, whatever was selected before; after that the choice is yours (selecting e.g. OE again and saving keeps it).
- **`{}` button in the send bar** – inserts the current value of a variable (e.g. `{callsign}`, `{locator}`, `{last-qso}`) at the cursor. A scrollable table lists the variables with a short description; values that take a moment to determine are loaded lazily.
- **Text emoticons become emoji** – `;-)`, `:D`, `<3` and similar are converted in the message field while typing, once a space follows, and the last word when the message is sent. Switch: **Settings → Chat & Monitor** (on by default). Also works on iOS keyboards.
- **Tabs open at the "New messages" line** – a tab with many unread messages opens at the line where the new messages start. A button *↑ N unread* jumps back to that line. Unread counts survive a restart.
- **Unread badge shows total and direct/mention count** – in the browser tab title, in the favicon dots and on the app icon badge.
- **New app icon** – new mesh-network icon (higher contrast) for the favicon, PWA manifest, iOS touch icon, Windows `app.ico`, the header, the About page and desktop notifications.
- **Tab bar switches to a one-row swipeable layout when too many tabs** would take the chat area, on any screen size (not only on phones).

### Improvements
- **Bot commands work with `--` again** – besides `>` the bot answers direct messages that start with `--` (two hyphens) or `—` (em dash, as typed by many mobile keyboards) and a letter: `--ping` and `>ping` are the same, likewise `--version`, `--help`, `--time`, … Reason: some devices, e.g. the LilyGo T-Deck, have no `>` key. `---===` style decoration and a bare `ping` are still ordinary chat text. The ping round-trip time works for both forms.
- **Header title fits small and mid-size screens** – up to 900 px the license hint is dropped and the title never wraps (version small underneath); below 700 px only "WebDesk" is shown. In the compact mode (phone held sideways) the name stays visible from 600 px width.
- **Dialogs and pages scroll on small displays** – the About, Update and Clear pages and the QR dialog are reachable on low screens.

### Bugfixes
- **`>rx` or `--rx` over KISS no longer answers "signal unknown" on the first try** – with a KISS/TCP node the signal values (RSSI/SNR) arrive in a separate frame just after the message, but the bot had already built its reply by then. It now waits up to 1 s for them before answering `rx`.
- **extudp telemetry stays enabled across restarts** – a missing node echo within 20 s used to switch the setting off and save it, so it had to be switched on again after every restart. Sending is now only suspended at runtime; the setting is kept and the next start tries again.
- **KISS relay hops with a clamped SSID** – hops with SSID −15 showed as `-?`; they are now repaired from the full ext-udp path.
- **Unread favicon dots show again** – the static icon links are lifted out while the badge is active.

---

## [1.18.3] – 2026-11-25

### Features
- **Alert when somebody mentions you in a group** – a group (or broadcast) message from somebody else that contains `@<your callsign>` (e.g. `@DH1FR-4`) is recognised when it arrives. The row gets a strong tint with a coloured edge, a pill *@ for you* and a short glow, the callsign in the text is highlighted, and the tab gets an *@N* badge next to the unread counter. On top of that you get a toast *You were mentioned* (a click opens the tab), its own two-pair tone (follows the 🔔 button) and a voice announcement in the five languages, at most once a minute per tab (follows the 🔊 button). No alert while you are looking at exactly that tab. Matching is case-insensitive and for the whole callsign: `@DH1FR-4` counts for your DH1FR-4, `@DH1FR` without SSID for every callsign with that base; other SSIDs, `/P`, e-mail addresses and foreign callsigns do not. The callsigns of all enabled nodes count; ACKs, positions, telemetry and your own messages never do. Switch for the alert: **Settings → Chat & display → Watchlist → Mention** (default on); the row mark and the tab badge stay on either way.
- **CQ calls to everybody are detected too** – until now only a CQ in a *group* raised the CQ alert; a CQ sent to everybody (it lands in the *All* tab) was ignored. It now raises the same alert: the yellow toast *CQ All*, the CQ tone, the voice announcement (*… to everybody*) and, if enabled, the desktop notification. Acknowledgements, positions, telemetry, your own messages and messages that start with `@callsign` are never a CQ. Switch: **Settings → Chat & display → Watchlist → CQ calls to everybody** (default on).
- **Your callsign is always highlighted in message text** – `@DH1FR-4` / `@DH1FR` of your own callsigns is marked in every incoming message, in old history and after a restart too, with a clearly visible background (50 % of the theme's warning colour, readable on the dark panel and on an iPhone in daylight). Nothing is stored; the row mark, the pill, the tab badge and the alert still exist only for mentions that arrive as new messages.
- **Unread count in the browser tab** – with the sound off you still see that something happened: the tab title becomes `(3) MeshCom WebDesk` and the favicon gets a red dot while messages are unread. It uses the same criterion as the unread alert: a tab only counts as read while somebody is *really looking* at it (browser tab visible, window focused, recent mouse/keyboard activity), so with WebDesk in the background the number keeps growing and drops to 0 as soon as you look. Direct, group and *All* tabs of all nodes are counted. On an installed web app (PWA) the number is also shown on the app icon (taskbar on Windows, Dock on macOS; Chrome/Edge on Linux and Firefox have no app badge – title and favicon work everywhere). Switch: **Settings → Chat & display → Show unread count in browser tab** (default on).
- **Desktop notifications** – operating-system pop-ups for the alerts that also appear as toasts at the top right, plus direct messages: *direct messages* (with the message text, shortened), *mentions* (`@callsign` in a group), *watchlist callsigns*, *watched groups* and *CQ calls*. They appear **only while nobody is looking at WebDesk**, so there is no double signal. A click brings the window to the front and opens the matching tab (on the right node). Off by default – **Settings → Chat & display → Watchlist → Desktop notifications**: enable it (the browser asks for permission once), choose which kinds you want, optionally *Without system sound*, and try it with the test button. Shown through the service worker, so it also works on Android Chrome while the page is open. Needs a secure context (HTTPS or `localhost`); a phone that has locked the screen or closed the app receives nothing – for that use the MQTT unread alert (Home Assistant).

### Improvements
- **Phone held sideways** – on screens up to 500 px high in landscape the automatic *compact* display mode now starts (before: 340 px, meant for 480×320 touch displays): one-row tab bar, slim header and send bar, monitor collapsed. At 844×390 the conversation gets 255 px instead of 31 px (tabs used to wrap onto four or five rows). The tab bar stays one swipeable row at that height in every mode, with the *+* and search buttons sticky at the edges. Portrait and normal windows are unchanged; *Normal* can still be chosen in Settings → Appearance.
- **iPhone in landscape stays inside the safe area** – the page no longer fills the area under the notch and the rounded corners; the right end of the *Send* and the *+* button is no longer cut off. The send field can shrink below its intrinsic width on phones. Alert toasts sit below the header, node switcher and tab bar on small screens (they used to cover the navigation) and keep clear of the notch.
- **Hint for an empty telemetry target** – under *Telemetry* a note says that an empty target sends native telemetry (extudp) only – then no text message is sent, not even via *Send Telemetry Now* (#24).

### Bugfixes
- **Nodes at the same location on the map** – stations at identical coordinates are spread on a small pixel circle, so each marker stays clickable; recomputed on update and zoom (#31).
- **Stale routing after a direct reception** – a packet received directly by radio (no relay path, not via UDP) now resets the hop count and the last relay path and removes relay paths last seen more than an hour before (#31).
- **MySQL monitor storage no longer floods the log** – with an unreachable database every incoming message started its own connect attempt (about 15 s) and logged a full error. After a failed write the storage now pauses for 60 seconds: the first failure is logged once (and says that messages in the pause are not stored), repeated failures only as a short warning, the first success logs how many messages were skipped. Saving the settings (e.g. a corrected connection string) ends the pause at once.
- **`install.sh` update over a running service** – copying the binary failed with *Text file busy*; the service is stopped first if it is active (#18).
- **No scary error at every start** – a browser carrying an antiforgery cookie from another instance (the cookie is shared by every port on `localhost`) made WebDesk log *key was not found in the key ring* with a long stack trace right after the start, although the request succeeded. That one harmless message is hidden now.
- **Monitor could not be collapsed or resized in some Firefox browsers** – where Firefox blocks site storage (blocked cookies/site data, strict tracking or fingerprinting protection, *delete cookies on close*), reading or writing `localStorage` threw an error: the ▼/▲ toggle did nothing and the divider could not be dragged. All storage access in `chat.js` is now guarded and falls back to memory, so both work; the setting is just not kept after a reload in such a browser.

---

## [1.18.2] – 2026-11-23

### Improvements
- **Optimized license key request** – the coffee dialog and the About page now have a small form (name, callsign, *PayPal already donated* or *request payment via Wero*, *Request a license key*) that opens a prefilled e-mail to the author in the interface language, followed by the German text. The e-mail is only offered once name and payment option are filled in; for a license key the callsign is required as well. Wero and PayPal only – the bank transfer option is gone. Texts in German, English, Spanish, French and Italian.
- **Settings: category tabs, search and a fixed Save bar** – the 29 sections are grouped into five tabs (*Connection*, *Sending & automation*, *Chat & display*, *Integrations*, *System*). A search field filters the sections by title and keywords, and the *Save* button stays at the bottom edge of the window instead of at the very end of the page.
- **One "Nodes" section** – *Connection* and *Additional Nodes* are merged. The shared UDP receive settings (*Listen IP* / *Listen Port*) appear once, followed by one card per node with the same layout, the primary node first. KISS/TCP, node password and console log sit under *Advanced*. The *Listen IP/Port* fields of the additional nodes are gone – the UDP socket is opened once from the global values. A local hub on port 1798 gets a *Bluetooth hub* badge. Nodes can be added with the setup wizard or manually.
- **Setup wizard** – it starts with *MeshCom node on WiFi/LAN*; the node search shows a spinner, a progress bar and a highlighted frame while it runs; buttons and selection list have one height; the node's fields are hidden while the wizard runs, and after *Apply to form* the wizard closes and the card reminds you to save. A node that still has its default name ("Node 2") is named after its callsign.

### Bugfixes
- **Docker update waits for the new image** – the update page reported a newer dev build as soon as the commit was on GitHub, but the image is only published by the CI about three minutes later; updating in that window pulled the old image again and changed nothing. The check now also asks the registry which commit the published image carries: while it lags behind, the page says the image is still being built, the *Update now* button is disabled and the banner stays hidden. If the registry cannot be read, nothing is blocked.
- **Backup restore lost settings** – restoring a backup reset the appearance (themes and custom themes), the quick texts, the frequency and the system margin to their defaults. They are restored now.
- **"Max. messages per tab" was not saved** – the value never reached the settings file and fell back to 500 after a restart.
- **Connection check texts named a field that no longer exists** – three messages told you to change *Own Callsign* under Settings → Connection, and one to look in the *Connection section*. They now point to **Connection → Nodes** and the card's *Callsign* field (*Receiving (UDP)* for Listen IP / Listen Port).

### Docs
- **Current screenshots** – the README screenshots show WebDesk v1.18.2 instead of v1.11.1: chat with monitor, MH list, live map (a 274 KB JPEG instead of a 5.7 MB PNG), the phone view with the one-row tab bar, the Console Command Helper and the AI search dialog. Names and places from QRZ, positions and locators are blurred or masked. The outdated terminal banner screenshot (v1.6.11) is gone; the *Startup* section still describes the banner.
- **Node connection and Docker update guides** – the node guides (de/en/es/it) and the README describe the merged *Nodes* section, the wizard and the card layout; the Docker update guides explain the *image is still being built* check.

---

## [1.18.1] – 2026-11-22

### Features
- **Bot command `>rx`** – ask a neighbour station running WebDesk how it receives you: `>rx` answers *direct* or *via RELAY-12 (1 hop)* together with RSSI/SNR, e.g. `RX DL2BBB-2: via RELAY-12 (1 hop) | heard from RELAY-12: RSSI -101 dBm, SNR -3.5 dB | 11:54:25`. The answer says whose signal the values are (always the last radio hop, i.e. the relay that was heard); packets that came in via the gateway/server have no radio value. Like `>ping` it is answered even with the bot switched off. German, English, Spanish, French and Italian.
- **Bot commands only with `>`** – the bot now reacts only to direct messages that start with `>` and a letter (`>ping`, `>version`, `>help`, `>time`, …). `--…` belongs to the node firmware's own console commands, and a bare `ping`, `--ping` or the em dash form are ordinary chat text and are no longer answered. With the bot switched off (default) `>ping`, `>version` and `>help` still answer. WebDesk's own ping (and its round-trip time display) uses `>ping`; other apps or older versions that still send `ping`/`--ping` get no reply any more. Settings texts, the `>help` output and the README are adjusted (de/en/es/fr/it).
- **Easier to grab divider on touch screens** – the divider between chat and monitor is only 6 px high; on touch devices it now has an invisible touch area of about 20 px, so resizing the monitor with a finger no longer needs a precise hit. The look and the layout are unchanged.
- **Tab bar on phones takes one row** – on screens up to 600 px wide the tabs sit in a single swipeable row instead of wrapping onto several rows (with 15 open tabs the bar was about 260 px high, now about 33 px). The tapped or newly active tab scrolls into view, the search buttons and *+* stay in reach, and dragging tabs to reorder them (long press) works as before. Wide screens are unchanged.
- **Show/hide the monitor on every screen size** – the ▼/▲ button in the monitor title bar, until now only on phones and small displays, is now available everywhere. With the monitor hidden only the title bar stays and the chat uses the freed height; the choice is remembered per browser.
- **Chat list updates only what changed** – chat rows are keyed, so with a full tab (500 messages) a new message no longer rewrites every row (about 8000 DOM changes for 4 messages before, about 150 now). Following the end of the list now only stops when *you* scroll (mouse wheel, touch, keys, scrollbar), not when the browser adjusts the scroll position itself, and the *N New Messages* button counts correctly even when the tab buffer is full.
- **Faster switch back to Chat, lighter monitor** – the monitor now builds only its newest 200 rows (a *Show older entries* button adds 200 more; the filter still searches all entries) and its rows are keyed, so a new message inserts one row instead of rewriting the whole list. Switching from e.g. MH back to Chat with a full monitor takes about half the time (about 1 s of blocked browser instead of up to 3 s).
- **"N new messages" button in the chat** – while you read older messages (scrolled up) and new ones arrive, a *↓ N New Messages* button appears at the bottom of the list; one click jumps to the end, scrolling down yourself dismisses it.

### Bugfixes
- **Identical messages were swallowed as "duplicates"** – besides the message id, WebDesk also treated two messages with the same sender, destination and text within 30 minutes as one, even when their ids differed. A second `>ping`, `73` or `ok` to the same station was dropped. A message that carries an id is now identified by the id alone (retries of the same message keep their id); the text comparison remains for copies without an id and, for 60 seconds, for the same packet arriving once with and once without an id (node and LoRa copy). ACKs keep the old rule.
- **`>ping` route counts only the relays** – the route in the `>ping` reply started with the sender itself and counted it as a hop (a path `YOU,RELAY-12` was shown as *2 hops*). It now lists only the relay stations and counts them, the same way `>rx` and the MH list do.
- **Decimal separator follows the language** – SNR in `>ping`/`>rx` replies and the values in `>weather` use a decimal comma (de/es/fr/it) or a point (en) according to the configured language instead of the server's operating-system setting.
- **Monitor hidden after the toggle became available everywhere** – a stale *hidden* setting from an earlier phone-sized window, harmless on a big screen until now, hid the monitor on the normal screen. The setting is stored under a new key, so the monitor is visible by default again.
- **No unwanted zoom on the iPhone** – iOS Safari zoomed into a text field with a font smaller than 16 px (the send field had 14 px) and stayed zoomed, so the page became wider than the screen and *Send* was hard to hit. On touch devices all text fields now use at least 16 px, and double-tap zoom is switched off. Pinch zoom with two fingers still works.
- **Chat and monitor jumped when switching pages** – going from e.g. MH back to Chat built the page with default sizes and only afterwards applied the saved monitor height / visibility, so the monitor and the message input visibly jumped (twice on a big screen, once in compact mode with the monitor open). The saved size and visibility are now applied before the first paint, and the resize animation only runs when you toggle the monitor yourself.
- **Setup assistant asked although a node was set up** – a saved single-node connection (no node profile) with your own callsign was treated as "not set up" as long as the node had not delivered data yet, so the first-start prompt and banner reappeared on every start. They now only appear for the placeholder callsigns (`NOCALL…`, `DH1FR-2`) and not at all once messages from the node exist.
- **Chat jumped to the end on every new message** – the message list was forced to the bottom on each refresh, so scrolling up to read was constantly interrupted. It now only follows the end while you are at the end; switching tabs and sending your own message still scroll to the end.

### Docs
- **Bluetooth hub linked** – the README (intro) and the node connection guides (de/en/es/it) point to the [MeshCom UDP Bluetooth Hub](https://github.com/DH1FR/MeshComUDPBluetoothHub) for nodes without WiFi (e.g. Heltec T114). The Features sections of the README now describe the current scrolling, the monitor (show/hide on every screen size, newest 200 rows), the one-row tab bar on phones and the deduplication (message id first, 30 minutes); the firmware note says the source of v4.40a.11.22 was checked.

---

## [1.18.0] – 2026-11-21

### Features
- **Connection check** (Settings → Connection → *Check settings*) – checks the current, even unsaved, values and explains what does not fit and what to change: IP/port format, whether *Listen IP* belongs to this PC (typical mistake: the node's IP instead of `0.0.0.0`), the real bind error, ping, port conflicts, Bluetooth hub, KISS reachability, nodes that share an IP or callsign, and whether callsign + SSID match the node. Nothing is changed automatically.
- **Setup wizard** (*Setup wizard*, also per additional node) – five steps: node kind (WiFi/LAN node, Bluetooth hub on this PC or another machine), automatic or manual configuration, node and PC data with a **node search in the local network** (hostname/mDNS, packets already received, scan for the node's web page) and a selection list for the node IP, node setup, check. Values reach the form only on *Apply to form*; saving stays with you.
- **First-start prompt** – if no node is set up and no data arrives, WebDesk asks right at startup whether to start the wizard (once per browser tab; *Later* leaves a banner, *Do not ask again* hides both).
- **Read and correct the node over the net console** – the check reads `--info` (read-only) and compares ext UDP, target IP, the node's IP, KISS switches, `--nopmother` and the callsign with the WebDesk configuration. A button at the end of each finding corrects it on the node – only after your click and confirmation. Only `--extudpip`, `--extudp on`, `--kiss on|tx on|meta on` and `--setcall` can be sent; `--extudpip` always goes first (the firmware refuses `--extudp on` without a target IP) and the node's reply is shown.
- **Callsign on either side** – on a mismatch take over the node's callsign into WebDesk, or set the node to the WebDesk callsign (`--setcall`, with a warning that the node's identity changes and it may restart).
- **KISS button** – with KISS/TCP switched on in Settings, *Activate KISS on the node via the net console* switches KISS, TX and RxMeta on at the node (after confirmation).
- **Status bar** – a red/yellow UDP or KISS badge opens the check when clicked; a new *Callsign?* badge appears when the node returns a sent message under a different callsign.
- **One-click Docker update** – on the update page of a Docker installation, *Update now* pulls the newer image and restarts WebDesk (the page reloads itself). A second container, Watchtower, does the Docker work, so WebDesk gets no access to Docker. Two update channels: **`latest`** (releases, recommended) and **`dev`** (every push to the dev branch, built by GitHub as `ghcr.io/dh1fr/meshcomwebdesk:dev`, amd64). A banner announces a newer build of the channel you use. New `docker-compose.image.yml`, `.env.example` and `scripts/update-docker.sh` (`--image` or built from source); guide: `docs/docker-update-en.md`.
- **Check now** – the update page has a *Check now* button that asks GitHub immediately (release or dev channel) and shows when it last checked; it also works for installs that update by swapping files.
- **QR code for phone/tablet** – a 📱 button in the navigation bar (wide screens only) shows, on request, a QR code with the address under which WebDesk can be opened on another device in the same network. https addresses come first, the address can be set in Settings → *Access from other devices* (Docker / reverse proxy), and the dialog warns that WebDesk has no access protection.
- **Bluetooth hub** – recognised by the check and the wizard (hub running? port conflict? nodes on the same IP). The hub's `--info` now also reports callsign, ext UDP and node values in the firmware's wording (hub update included in its own repository). With the current hub the check also compares the hub's **UDP port** and the **port it sends to** with the WebDesk settings and checks that WebDesk listens on the address the hub sends to.

### Bugfixes
- **Bind errors were invisible** – a failed UDP bind was only written to the log; the red status badge now shows the reason in its tooltip.
- **Cancelled JS calls** (reload, navigation, hot reload) no longer end as an unhandled exception in `OnAfterRenderAsync`.

### Docs
- **Node connection guides** (de/en/es/it) describe the check, the wizard, the node search, correcting settings over the net console, the callsign handling, KISS activation and the Bluetooth hub. All new texts are available in German, English, Spanish, French and Italian.

---

## [1.17.4] – 2026-11-15

### Features
- **Donate via Wero or bank transfer** – the coffee dialog, the About page and the README now point out that a donation also works via Wero or SEPA bank transfer: a short e-mail with a prefilled subject is enough, the bank details are sent back (or the amount is requested via Wero). Texts in German, English, Spanish, French and Italian.
- **Windows setup in five languages** – all setup texts (tasks, shortcuts, status messages, service description) are now translated; Spanish, French and Italian are added as wizard languages next to German and English. The setup script also got a UTF-8 BOM so umlauts and accents are shown correctly.

### Docs
- **Italian translation improved** – thanks to giovanni69 (pull request #30).

---

## [1.17.3] – 2026-11-15

### Features
- **One-click update** – the new page **/update** (linked from the update banner and from About) downloads the matching release, verifies its SHA-256 checksum, backs up the program files **and your data**, swaps the files and restarts WebDesk. If the new version does not become healthy (3 starts without a stable minute), it is **rolled back automatically**; any backup can also be restored manually. Supports the Windows service, systemd and manually started installations (Windows, Linux, Raspberry Pi, macOS); Docker and development runs are detected and not updated. Starting an update is only possible from the machine itself (localhost). The release now ships `.sha256` files and a self-contained Windows ZIP for installer-based installations. *The first version with this feature has to be installed manually once.*
- **MQTT: live subscriber/prefix changes** – enabling the send-topic subscriber or changing the topic prefix now takes effect immediately, no restart needed.

### Bugfixes
- **Ping on group/broadcast tabs** – the node firmware (4.40a.10+) only accepts a callsign as ping target. A ping on a group or broadcast tab is now blocked with a hint instead of being sent (and never answered).

### Docs
- **Firmware 4.40a.10+: ext-udp target** – the node refuses broadcast/multicast/own-IP as UDP target (`--extudpip`). The node-connection guides (de/en/es/it) now say to enter the specific IP of the WebDesk PC.
- **Translations** – all new texts plus a few previously missing ones are available in Spanish, French and Italian.

---

## [1.17.2] – 2026-11-09

### Features
- **Adjustable UDP ports** – Listen Port and Device Port (Settings → Connection and per additional node) are editable now (default 1799), so WebDesk can talk to a UDP hub on another port, e.g. [MeshComUDPBluetoothHub](https://github.com/DH1FR/MeshComUDPBluetoothHub). Before they were read-only.

---

## [1.17.1] – 2026-11-09

### Features
- **Compact display mode for tiny screens (e.g. 480×320 touch displays)** – slim icon-only header, single-row tabs, non-wrapping status badges, finger-sized send bar, slimmer node switcher and update banner. The monitor is hidden on first visit, and the header/status stay out of the way while typing. A compact MH list shows only callsign, name, last heard, distance, RSSI and SNR; the multi-node button bar is replaced by a header node dropdown; map controls form one scrollable row with larger zoom buttons; Settings uses a single column with finger-sized inputs. Compact mode is auto-detected for very small viewports or chosen in Settings → Appearance → display mode (auto / normal / compact, stored per browser). `?display=compact|normal|auto` forces it for the current browser tab only. Compact mode now survives Blazor page navigation.

### Bugfixes
- **CQ detection: false positives** – a message addressed to one station (`@DH1FR …`) is no longer treated as a CQ call, and neither is "CQ" glued to `/` or `-` (e.g. the magazine "CQ/DL"). Normal calls such as `CQ de OE6TZD` or `IY6GM CQ 144300` are still detected.
- **Compact mode** – the monitor toggle stays reachable when collapsed, tabs and send bar stay visible with an open monitor, the saved monitor height is ignored when collapsed, and the header stays visible while the send bar has focus.

### Security
- **MySqlConnector 2.5.0 → 2.6.1** (GHSA-473q-m89c-ghf8): with `SslMode=VerifyCA`/`VerifyFull` and no `SslCa`, the DB password could be sent in clear text to a man-in-the-middle before the certificate was verified. The default `Preferred` mode and local connections were not affected.

---

## [1.17.0] – 2026-11-01

### Features
- **Online indicator on direct chat tabs** – a coloured dot on every direct tab shows whether the station is probably reachable: green (recently active), yellow (uncertain), grey (offline); 📡 means it was heard directly by radio. Based on the dashboard's `nodes.html` (server last-seen, refreshed every 5 minutes) and the local MH list. Settings → Chat & Monitor: on/off and the two thresholds (default 45 / 120 minutes).
- **Clickable Maidenhead locators** – a locator in chat or monitor (e.g. `JO41sb`) links to the map and highlights its square; hovering it shows a small preview map with a corner label.
- **Map legend collapsed by default.**
- **Node delivery status (firmware 4.40a)** – the node's JSON `{"type":"ack","msg_id":…,"status":…}` datagram is now evaluated. It is matched to your outgoing message by the `msg_id` of the node echo: status 1/2 (gateway / destination ACK) sets the delivery ticks, status 3 shows ❌ "delivery failed" once the node's retransmit ladder gave up, status 4 shows the 📬 mailbox marker with the holding node. Status 0 (heard by a neighbour) only confirms transmission. Unknown `msg_id`s (sent from another client) are ignored.
- **Station card: modulation, hop budget, APRS symbol** – the MHeard station card shows the LoRa modulation ID (`lora_mod`), the remaining hop budget (`max_hop`) and the APRS symbol (`aprs_symbol`/`aprs_symbol_group`, with a glyph for common symbols).
- **Gateway presets HB and SP** – Settings → Gateway Source now offers 🇨🇭 HB (meshcom.emcomm.ch) and 🇵🇱 SP (sp.meshcom.pl).

### Bugfixes
- **Online indicator / locator preview** – the online-indicator settings were not saved to the appsettings override, and the locator hover preview was lost when Blazor re-rendered the link or navigated away; both fixed.
- **DL gateway dashboard returned 404** – the DL preset pointed to `/meshcom/rakgw.html`; the page is at `http://meshcom.hamnet.network/rakgw.html`. Stored custom sources with the old URL are repaired automatically.

---

## [1.16.0] – 2026-10-19

### Features
- **MQTT unread alert** – a direct message to your own callsign that nobody has looked at within `UnreadAlertSeconds` (default 60 s) is published to `{prefix}/unread/{callsign}` (sender, count, latest text, RSSI/SNR, relay path); once the conversation is looked at, `{prefix}/read/{callsign}` follows. Meant as the trigger for a phone notification (e.g. Home Assistant) that only fires for messages you did *not* see yourself. New settings `Mqtt.UnreadAlertEnabled`, `UnreadAlertSeconds`, `UnreadActiveSeconds` (Settings → MQTT). See `docs/homeassistant-unread-alert.md` for payloads and an automation example.
- **"Really looking" detection** – a conversation counts as read only while the chat page is in a visible browser tab, that conversation is the active tab and there was mouse/keyboard/touch activity within `UnreadActiveSeconds` (default 30 s). Before, the active tab was cleared on every UI refresh. Bot commands never raise an alert.
- **Unread badge per node** – the node switcher shows the unread direct messages per node (groups and broadcast are not counted).
- **Calendar beacon: several weekdays** – a weekly entry accepts any combination of weekdays (checkboxes in Settings → Calendar Beacon); lead times apply to each selected day. Existing entries keep their weekday (new field `EventDaysOfWeek`, falls back to `EventDayOfWeek`).

### Improvements
- Italian, Spanish and French translations completed for the new texts and the MHeard age/role/neighbour and mailbox-notice texts that were still missing.

---

## [1.15.4] – 2026-10-11

### Bugfixes
- **Direct messages to other stations opened a fake group tab** – a message addressed to a callsign that is not yours (e.g. a station heard on the mesh/RF, `To=DL6WAB`) was taken for a group and opened a tab `#DL6WAB` whenever the group filter was off (the default). Group numbers are purely numeric, so a callsign-like destination is never a group any more: such messages appear **only in the monitor** (no tab, no CQ alert). Before, this only worked for the callsigns of your own configured nodes.
- **Group labels missing on a fresh installation** – the group tabs did not show their short names (DACH, EU, …) because the label list started empty and the official MeshCom list was only available via the "restore defaults" button. A fresh installation (no saved settings yet) is now pre-filled with the official list again; once you have saved settings, an emptied list stays empty.
- **Windows installer: generic icon** – the executable had no icon, so the desktop/start-menu/autostart shortcuts and the entry in "Apps & features" showed the Windows default. The WebDesk icon is now embedded in the exe and used by the installer shortcuts.
- **Header: licensed callsign wrapped awkwardly** – when the header line was full, "Licensed for" stayed on the first line and the callsign jumped to the start of the title line. The license badge is now its own block, the callsign stays together and wraps below the badge text.

---

## [1.15.3] – 2026-10-04

### Features
- **Blacklist** – new **Settings → 🚫 Blacklist** (callsign list, one per line). Messages from these stations appear **only in the monitor** – no chat or group tab, no direct-message/watchlist/CQ/bot handling, no webhook/MQTT. `DH1FR` or `DH1FR-*` blocks every SSID of that callsign, `DH1FR-55` only exactly that one. The MH list and the map are still updated.
- **Translations as language files** – the UI languages Italian, Spanish and French are no longer compiled in but plain JSON files (`MeshcomWebDesk/Languages/*.json`, English text → translation). Anyone can **add a language or improve a translation** without touching code: drop a `xx.json` into `<DataPath>/languages/` (Docker: `./data/languages/`) – a file with the code of a built-in language overrides single strings, a new code adds a new language that appears in **Settings → Language** (a "Reload language files" button avoids a restart). Missing strings fall back to English. `python scripts/check_translations.py` reports missing/unused texts and `--write xx` creates a template; see `docs/translations.md`.
- **Firmware 4.40a: `--mheard` window** – the node now answers `--mheard` with `[MH] key=value` lines instead of an ASCII table. The MHeard popup (Telnet console and Command Helper) understands the new format (the old table still works) and shows the new columns **Age**, **Role** (N = node, R = relay), **NB** (bidirectional neighbours) and **GW**.
- **Mailbox custody notice (store-and-forward, firmware 4.40a)** – a `:stoNNN` text from a mailbox node is no longer shown as a chat message: it appears in the monitor as `STO` and the matching outgoing DM gets a **📬** tick ("held by mailbox node X – delivered once the station is reachable"). The real ACK still turns it into ✓✓.
- **Map: role, neighbours, gateway (firmware 4.40a)** – after a `--mheard` answer (MHeard popup) the map popup of the listed stations shows **📡 Relay / Node**, the number of **bidirectional neighbours** and a **GW** badge for gateways. ext-udp does not carry this data, so it is refreshed whenever you open the MHeard popup.

### Improvements
- **Translations completed** – the Italian and Spanish dictionaries were missing about 560 texts and French about 220 (mostly newer features such as KISS, Weather API, Web view, watchlist groups, Settings hints); all are translated now. Texts with values ("3 min ago", "Close tab "X"?", …) were not translatable at all and now use placeholders (`TF`), several hard-coded German/English labels (MH list, Command Helper, Reload) are localised too.
- **Doc links** – the node-connection guide link now points to an existing language (de/en/es/it, everything else → en) instead of a 404 for French.
- **Monitor: long texts no longer cut off** – long messages in the monitor wrap onto further lines instead of ending with an ellipsis.

### Bugfixes
- **Message retries (firmware 4.35u+)** – the node re-sends an unacknowledged DM up to 3×, encoding the attempt in bits 10–11 of the `msg_id`. These copies are now recognised as the same message (the dedup key ignores those bits) instead of relying on the text fallback alone.
- **ACK ticks missing / wrong message ticked** – MeshCom message sequence numbers only run 0–999 and are reused (also across restarts), so a new outgoing message could carry the same number as an older one. An incoming ACK was always applied to the *oldest* message with that number, which was usually already acknowledged, so the new message never got its ✓✓. The ACK is now applied to the newest still-unacknowledged message with that number – preferably the one addressed to the ACK sender.
- **Sending impossible with KISS enabled and an SSID > 15** – with KISS/TCP active every message went out over KISS, and AX.25 cannot carry an SSID above 15 (e.g. `DH1FR-99`), so nothing was sent at all ("KISS TX: cannot encode AX.25 frame"). For such a callsign WebDesk now sends over ext-udp instead (which stays active alongside KISS), so the node's echo – including the via path when `--via on` is set – arrives again.

---

## [1.15.2] – 2026-10-01

### Features
- **Web view** – new **🌐 Web** tab right next to the map that embeds any number of web pages (e.g. `https://meshmap.oevsv.at/`, `https://meshcom.oevsv.at/`) in a sandboxed iframe, with a selector for the configured pages, an "Open in new tab" button and a remembered last selection. The pages are managed in the new **Settings → 🌐 Web** section (name, URL, enabled; http/https only, invalid URLs are rejected on save; "Insert examples" adds the two OE pages). The tab is shown only while at least one enabled page exists. Pages that forbid embedding (`X-Frame-Options` / CSP `frame-ancestors`) stay blank – use "Open in new tab" for those.
- **Watchlist: groups** – the Watchlist can now also follow **groups**, e.g. a quiet group like `26261` (Hessen) that you still want to keep an eye on. Add group numbers (one per line, with or without `#`) under **Settings → 📻 Watchlist → Group List**. Every new text message in such a group raises a toast (👥 sender + group, e.g. `DH1FR #26261`), the alert tone and – if voice is enabled – an announcement ("New message in group 2 6 2 6 1 from …", in all five languages). Works independently of the group filter and of whether the group tab is open. Own messages (any SSID of your own callsigns/nodes) are ignored; the voice announcement is throttled to once per 5 minutes per group (messages in quick succession only sound the tone); ACK/POS/TEL packets do not trigger group alerts.

### Bugfixes
- **KISS without "Additional Nodes"** – KISS/TCP can now be enabled directly under **Settings → Connection** (toggle, status, node password for `--kiss auth on`), so a single node no longer has to be configured as an "additional node" first. The primary node profile is created automatically; if its own password is empty, the global console password is used for KISS authentication.
- **Node switcher shown for a single node** – the bar above the chat (and the node selector on the NET Console page) now only appears when **more than one** node is enabled.
- **MH list, map and chat tabs empty after adding the first node** – adding a node profile moved the app from the legacy single-node state to a new per-node state, and the old data was only carried over if it contained tabs/messages and the new state was still untouched, so the MH list/map (and sometimes the tabs) appeared empty. The carry-over now always runs, merges without duplicates, and also recovers data of deleted/re-created node profiles when at most one node is configured. Deleting the node no longer "brings the data back" – it was never lost.

---

## [1.15.1] – 2026-09-27

### Features
- **Map: neighbour count & beacon comment** – for stations heard over KISS/TCP the Live Map popup now shows the `/N` neighbour count (`👥 N`) and the operator's beacon comment (machine extensions like `/B= /A= /R=` stripped). A well-meshed station (`/N` ≥ 6) gets a slightly larger marker dot so hubs stand out; new legend entry.
- **MeshcomLookup – new hardware IDs** – added `hw_id` 58 (HELTEC-E213 / Heltec Vision Master E213), 59 (ESP32-LORAPRS-E22) and 60 (ESP32-LORAPRS-RA01) from the current MeshCom-Firmware `dev` branch; also documented the previously-added `hw_id` 61 (T-WATCH-S3) in the README table.

### Bugfixes
- **Monitor layout on narrow windows / phones** – a KISS position row's APRS comment was wrapped character-by-character into a tall thin column, blowing up the row height and leaving large gaps around the other fields. Monitor rows now wrap cleanly onto a second/third line and the comment sits on its own line, truncated with an ellipsis (full text in the tooltip). Regression from v1.15.0.
- **Absurd air pressure in the monitor / on the map for some weather stations** – a heard station's ext-udp telemetry (`type:"tele"`, `src_type:"lora"`) carries the APRS `/F=` field under the `qfe` key, which the firmware fills with the barometric *altitude in metres*, not the station pressure – so a node with a BME680 (e.g. `DM3KS-13`) showed values like `191 hPa`. WebDesk now ignores `qfe` for heard stations (the real `/P=` value is not forwarded in the tele JSON) and range-checks every pressure to a plausible 540–1080 hPa before displaying, storing or publishing it. The node's own telemetry (`src_type:"node"`), where `qfe` really is a pressure, is unaffected. Upstream firmware bug.
- **Chat ACK/delivery tooltip not localized** – the tooltip explaining a message's delivery state (delivered via LoRa/gateway, waiting for ACK, no node echo, …) was hardcoded in German, so ES/FR/IT users always saw German text there. It now goes through the normal translation system, with ES/FR/IT strings added. The status bar for a KISS-primary node also now shows the **ext-udp** badge before **KISS** (previously the other way round).

---

## [1.15.0] – 2026-09-03

### Features
- **KISS/TCP as an optional per-node add-on** – each node can now *additionally* be connected over its **KISS/TCP** interface (TCP port 8001; requires a MeshCom firmware with the KISS/TCP interface), on top of the always-on ext-udp base – enabled with a checkbox per node in Settings. Over KISS the monitor shows what ext-udp cannot: the **full APRS position comment**, the **digipeater path**, the **`/R=` relay-node list** and **`/N` neighbour count**, and **RSSI/SNR per frame**. Sending works over KISS too, with a per-send delivery result (accepted + `msg_id` / rejected + reason) read from the node's `0xF0` frame. Optional **HMAC-SHA256 authentication** (`--kiss auth on` on the node) reuses the node password, identical to the NET Console scheme.
- **KISS hub** – WebDesk can hold the single KISS connection to a node and re-serve it as its own KISS/TCP listener, so **Direwolf, YAAC, APRSdroid** and other KISS clients connect *through* WebDesk instead of competing for the node's one connection slot. Configurable port, target node and localhost/LAN binding under Settings → 🔀 KISS Hub. Received RF frames fan out to all connected clients; a client's transmit is injected via the node and its `0xF0` result routed back to that client.
- **SrcInfo frame (KISS `0x20`)** – MeshCom SSIDs above 15 (`-16`…`-99`) do not fit the 4-bit AX.25 address field and are clamped to `-15` on the wire. When that happens the firmware now sends the full origin callsign in a separate frame; WebDesk uses it as the real sender for the monitor **and the reply addressee**, so a reply to a two-digit-SSID station is addressed correctly.
- **KISS and ext-udp shown as separate status indicators** – for a KISS-primary node the status bar shows a **KISS** and an **ext-udp** dot side by side. The paths are complementary: KISS carries foreign traffic, monitor detail and the TX result; ext-udp carries the node's own position, the telemetry panel and firmware/HW. A yellow ext-udp dot (with a hint) flags when the node's own data is not arriving.
- **Per-node password** – the node password field is now per node and feeds both the NET Console (HMAC) and, with `--kiss auth on`, KISS authentication. The unused "TLS certificate fingerprint" field was removed.
- **KISS console commands** – `--kiss`, `--kiss tx`, `--kiss meta` added to the Console Command Helper (Network group).

### Bugfixes
- **Bare `ackNNN` / `rejNNN` acknowledgements** are now recognised (previously only the `CALL:ackNNN` inline form was), so delivery checkmarks are set for ACKs from standard APRS clients such as PinPoint.
- **MeshCom time-sync broadcasts** (`{CET}2026-…`) are kept out of the chat over KISS, matching the ext-udp behaviour (monitor only).
- A **hub client's ACK** is no longer misattributed to WebDesk's own outgoing chat messages when they share a base callsign.
- KISS info fields are decoded as **UTF-8 with a Latin-1 fallback** (Dire Wolf / PinPoint send CP1252).
- A **KISS connect timeout** now shows as a clean "node unreachable" status instead of a raw stack trace.
- **KISS auth detection** no longer stalls on a quiet node that has no authentication configured.

---

## [1.14.3] – 2026-08-30

### Features
- **Custom gateway sources** – the *Gateway Source* setting now offers the Italian dashboard (`meshcom.dig-italia.it`) as a built-in preset alongside OE and DL, plus an "OE + DL" and a "None" option. Below it, an arbitrary number of additional dashboards can be added by URL (each must point to a MeshCom dashboard `rakgw.html` page); callsigns from every enabled source are merged. Source changes now take effect immediately instead of after the next 15-minute refresh.

### Bugfixes
- **Gateway list empty (OE/DL)** – the MeshCom dashboards moved their gateway page from `gateways.html` to `rakgw.html`; the OE URL had started returning 404, so the default gateway highlight list was empty. All preset URLs updated.
- **Map popup/tooltip text localized** – marker popups and tooltips on the live map showed hardcoded German strings regardless of the selected UI language; they now follow the language setting.
- **Own-position altitude unit localized** – the altitude unit next to the own position in the MH window was not translated.
- **Quick text insertion** – picking a quick text now inserts it at the cursor position instead of overwriting whatever is already in the input field.
- **MH header spacing** – added the missing space between the station count and its label in the MH monitor header.

---

## [1.14.2] – 2026-08-08

### Features
- **New hardware ID** – added `hw_id` 61 (T-WATCH-S3) to the hardware name lookup.
- **New console command `--setlog on/off`** – shows incoming LoRa packets (Message/Position/Hey/ACK) in an overview, without needing to enable the other debug outputs; available in the Console Command Helper's Debug group.
- **Hardware-type icons** – the hardware badge in the MH monitor and the multi-node switcher buttons now shows a small icon for hardware with a distinctive form factor (⌚ T-WATCH-S3, ⌨️ T-DECK family, 🔌 T-ETH-ELITE); generic LoRa boards stay text-only. Hidden on small screens in the node switcher to preserve the existing mobile layout.

---

## [1.14.1] – 2026-08-02

### Features
- **Map connection view rework** – relay links are now aggregated per hop segment instead of per full path, using a shared LoRa signal-quality scale (RSSI/SNR) across the map, MH list and chat monitor. Adds a time filter (15 min/1 h/6 h/all) and a minimum-usage filter for relay segments, direction arrows, a focus mode that dims unrelated links while a marker popup is open, and diff-based marker updates so open popups survive live updates.
- **Ping & ACK round-trip time** – when a direct `ping`/`--ping`/`>ping` gets a `Pong!` reply from the same station within 5 minutes, the chat bubble now shows the round-trip time (⏱ ms/s) next to the reply text, alongside the ACK round-trip time.
- **UDP receive diagnostics** – a ❓ button next to the UDP status badge (shown once it falls back to yellow after 15 minutes without a new packet) opens a popover with the node's local IP addresses and a troubleshooting checklist.
- **Battery level as a fill-proportional icon** – the static 🔋 emoji next to node battery readings is now a small icon whose fill bar reflects the charge percentage, colour-coded ok/warn/low. Used consistently in the chat status bar, node switcher, monitor list, MH table and callsign popup, and now shown for every configured node instead of only the primary one.

### Bugfixes
- **Service worker**: no longer throws an invalid `Response` on a failed fetch, which could leave the browser tab hanging after the laptop resumes from sleep.
- **Chrome tab crash**: switching chat tabs or sending a message could crash the page in Chrome (never Firefox), caused by Chrome's automatic page translation rewriting the DOM behind Blazor's back; the app now opts out of translation.

---

## [1.14.0] – 2026-07-24

### Features
- **Appearance settings with themes** – New 🎨 *Appearance* section in Settings: choose between four built-in themes (**MeshCom Dark** – the classic look and default, **Midnight (OLED)**, **Light**, **High Contrast**) or create your own. Custom themes are edited in a grouped colour editor (backgrounds, accents, buttons, text, links, status colours, messages, monitor), applied live as a preview and saved under a name. Themes can be **exported/imported as `.mctheme.json` files** so users can share them. Technically the entire UI stylesheet was refactored to semantic CSS custom properties; the default theme renders identical to previous releases.
- **Native extudp telemetry** – Selected telemetry values (temp, humidity, pressure, temp 2, QNH, gas resistance, CO2) can now be sent directly to the node as a native `"type":"tele"` UDP telegram instead of only as chat text, using the fixed field names the node's firmware expects. Sends happen on value change rather than on a fixed schedule. WebDesk now also checks whether the node's firmware actually applies the values (by watching for its own telemetry echo) and automatically disables the feature if it doesn't, showing the confirmation status in Settings.
- **Additional nodes can be disabled** – Each node under *Additional Nodes* now has an enable/disable checkbox so a node can be taken out of active use (registration, sending, chat switcher, telnet console) temporarily without deleting its configuration. The primary node's connection fields (callsign, device/listen IP + port) are now read-only there and mirror the *Connection* section above, so they no longer need to be entered twice; promoting a different node to primary moves its connection data up into that section instead.
- **NET Console**: button to open a node's default web interface directly.
- **Toolbar**: *Connect* button shown when disconnected, not just *Disconnect*.
- IT/ES/FR translations added for the extudp telemetry UI.

### Bugfixes
- Own position/telemetry beacons now shown in the monitor, not just other stations'.
- Duplicate `WeatherRole` assignments in the telemetry mapping table are cleared automatically.
- Extudp telemetry now logs why a send was skipped instead of failing silently.
- `TelemetryExtUdpEnabled` and the extudp slot are now persisted correctly on save.
- Spectrum chart no longer accumulates points from previous scans.
- Own-message callsign and chip contrast (Console Command Helper etc.) fixed in the light theme.

---

## [1.12.4] – 2026-06-14

### Features
- **Settings: path writability check** – DataPath and LogPath probed on page load and after save; amber warnings shown above the Save button on failure.
- **Settings: inline path syntax validation** – invalid paths flagged in red below the input field; Save button disabled until corrected; resolved absolute path shown below each field.
- **Console Command Helper**: `--setcont` toggle added to Debug group.
- **`--gateway` command**: `srv OE` and `srv DL` gateway server options added.

### Bugfixes
- `--weather` command returns full telemetry data correctly when the Weather API provider is disabled.
- MH / Help popup: data visible when the telnet line ring-buffer is at the 500-entry cap or wraps around.
- Message deduplication: window extended to 30 minutes; cross-format detection added; dedup keys global across all configured nodes.
- Bot commands: `--ping` and `--version` available without BotEnabled (v1.12.3 behaviour restored); `--help` available with bot disabled.
- Console Command Helper: state reset correctly on node disconnect.
- CallsignPopup: name fields reset correctly when the displayed callsign changes.

---

## [1.12.3] – 2026-06-07

### Features
- **AI Search**: Smarter token management – messages trimmed by token estimate; warning + "Search in previous period" button when older messages are excluded.
- **AI Search**: Bot commands and JSON system messages excluded from AI search/summary context.
- **AI Search**: Date inputs replaced with a reusable DatePicker component.
- **Console Command Helper**: MH list and help popup added.
- **NET Console**: Renamed from TLS Console; TLS option removed from settings.
- **Hardware IDs 54–57**: HELTEC-T114, T3-S3-V1.3, T-CONNECT-PRO, HELTEC-WPAPER added to MeshcomLookup.

### Bugfixes
- Echo-timeout warning cleared correctly on sibling-node relay echo.
- Console lines processed correctly when the telnet line buffer wraps around.

---

## [1.11.0] – released

### Features
- **Weather API (Wetter-API)**: Live Wetterdaten können als Telemetrie-Felder direkt in das Telemetrie-System eingespeist werden.
  - **Provider**: AWEKAS (`https://api.awekas.at/current.php?key=...`) und Weather Underground (`api.weather.com/v2/pws/observations/current`) werden unterstützt.
  - **Simulations-Provider**: Offline-Testbetrieb ohne API-Key via virtueller Wetterstation (Datei-basiert oder zufällige Testwerte).
  - **Bot-Befehl `--weather`**: Zeigt Provider, letzten Messwert und Zeitstempel.
  - **Einstellungen**: Eigener Bereich in den Einstellungen mit Provider-Auswahl, API-Key/Station-ID und Poll-Intervall.
- **Neue Nachrichten – Trennlinie**: Im Chat-Tab wird eine sichtbare Trennlinie mit dem Text „Neue Nachrichten" / „New messages" eingefügt, sobald neue Nachrichten seit dem letzten Lesen eingehen (mehrsprachig: DE/EN).
- **Spendenoptionen**: Neben PayPal wird jetzt auch **Buy Me a Coffee** als Spendenoption angeboten – in der About-Seite und im Willkommensdialog.
- **TLS Console / Serial Console**: Die Konsolen-Seite unterstützt jetzt entweder eine TLS-Verbindung (bisheriges Verhalten) oder direkten USB-Seriell-Zugriff (115200 Baud). Umschaltbar unter **Einstellungen → 🖥️ Console → Serial Console**.
- **OTA-Update über Konsole**: Der Befehl `--ota-update` startet den OTA-Modus mit einem 5-Sekunden-Countdown-Dialog; die Verbindung wird nach dem Öffnen der OTA-Seite automatisch getrennt.
- **Neustart über Konsole**: Der Befehl `--reboot` zeigt einen Bestätigungsdialog; nach dem Senden wird die Verbindung mit kurzem Delay getrennt.
- **Beacon-Intervall Minimum**: Das Beacon-Intervall kann nicht mehr unter 8 Stunden gesetzt werden; bestehende Werte < 8 h werden beim Laden automatisch auf 8 h korrigiert.
- **Telemetrie-Mapping Limit**: Maximal 3 Telemetrie-Mapping-Einträge erlaubt; der Hinzufügen-Button wird deaktiviert, wenn das Limit erreicht ist.
- **Docker – Serielles Interface**: Dokumentation für die Durchreichung von USB/TTY-Geräten in `docker-compose.yml` ergänzt (siehe README → *Serial Console (USB) in Docker*).

### Bugfixes
- **Weather API – AWEKAS API-Key URL-Kodierung**: AWEKAS zeigt den Key im Portal URL-kodiert an (`%2B`, `%2F`, `%3D`); wird jetzt automatisch via `Uri.UnescapeDataString` vor dem API-Aufruf dekodiert.
- **Weather API – Einstellungen Speichern/Laden**: Der `WeatherApi`-Block fehlte in der Serialisierung von `SettingsService.cs`; Einstellungen wurden nicht persistiert. Behoben.
- **Weather API – API-Key Entschlüsselung**: `WeatherApi.ApiKey` wurde beim Speichern verschlüsselt, beim Laden aber nicht entschlüsselt. `DecryptMeshcomSettingsPostConfigure` korrigiert.
- **Doppelverschlüsselung verhindert**: `SettingsProtector.Encrypt` und `SettingsService.Encrypt` prüfen jetzt auf `aes:`/`dp:`-Prefix und verhindern eine doppelte Verschlüsselung bereits verschlüsselter Werte.
- **API-Key-Feld nie vorausgefüllt**: Passwort- und Key-Felder in der Settings-UI werden beim Laden leer angezeigt; beim Speichern mit leerem Feld bleibt der bestehende verschlüsselte Wert in der Datei erhalten (`EncryptOrKeepExisting`).
- **Build überschreibt Runtime-Daten nicht mehr**: `data/**` wurde bisher bei jedem Build nach `bin/Debug/net10.0/` kopiert und überschrieb die zur Laufzeit gespeicherten Einstellungen; jetzt `CopyToOutputDirectory=Never`.
- **Lautsprecher-Icon**: Das Lautsprecher-Icon in der Statusleiste bleibt nach einem Chat-Seiten-Reload erhalten (Zustand wird wie das Glocken-Icon gespeichert).

---

## [1.9.5] – released

### Features
- **MsgId in monitor**: Incoming messages now show the message ID (`msg_id`) in the monitor.
- **Toast label**: Toast notifications for watchlist and CQ detection now use "received" instead of "heard".
- **Own messages left-aligned**: New option `OwnMessagesAlignLeft` – own sent messages can optionally be left-aligned (instead of right-aligned); configurable in settings.
- **Watchlist TTS**: Voice announcement for watchlist matches is triggered at most once every 5 minutes per callsign (previously: on every packet).

### Bugfixes
- **{last-qso} showed current instead of previous QSO**: `GetLastQsoTimeDbOnlyAsync`, `GetLastQsoTimeAsync` and `GetLastQsoTimeInternalAsync` accept an optional `before` parameter (`AND timestamp < @before`). `ExpandVariablesAsync` passes `DateTime.Now` (auto-reply) or `message.Timestamp` (bot). No previous QSO → output `"no QSO"` instead of empty.
- **Bot: `---===` incorrectly recognised as command**: `BotCommandService.IsCommand()` now checks whether a letter follows `--` or an em-dash (`char.IsLetter`). Decoration strings like `---===` (WebDesk ident auto-reply of other stations) are no longer treated as bot commands.
- **Direct tab without voice not visible**: `HandleNewDirectTab` in `Chat.razor` only called `StateHasChanged` when voice was active – the newly created tab did not appear in the UI. Fix: `StateHasChanged` is now always called; TTS announcement only when voice is active.
- **QRZ race condition (up to 9 parallel requests)**: `_inflightLookups` (`ConcurrentDictionary<string, Task<QrzInfo?>>`) deduplicates in-flight requests – all parallel `LookupAsync` calls for the same callsign now share a single `Task`.

---

## [1.9.4] – released

### Features
- **Variable {last-qso}**: New template variable with date and time of the last direct QSO with the current callsign (DB-first + in-memory fallback). Available in auto-reply, bot, beacon and quick texts.
- **Copy message to clipboard**: In the direct message tab a 📋 button appears on hover to copy the message text to the clipboard (JS Clipboard API).
- **Station / RF parameters** (new settings section):
  - TX power (dBm), cable type, cable length, antenna gain (dBi), **antenna type** (free text, e.g. dipole, 3-el. Yagi), antenna height, frequency and system margin (dB)
  - **15 coax cable types** (all 50 Ω) in three attenuation groups: LMR-600, LMR-400, H-2000 Flex, Ecoflex 15, CFD-400, Ecoflex 10, Aircell 7, LMR-240, H-155, LMR-200, RG-213, RG-8/U, RG-8X, RG-58, RG-174
  - **Manual attenuation input**: Selecting "Enter manually …" shows an additional field for attenuation in dB/10 m (any cable)
  - Live display of **EIRP** (P_TX − cable attenuation + antenna gain) and **theoretical free-space range** (system margin configurable, default 30 dB)
  - All parameters are saved in the backup and are backwards-compatible
- **FSPL range circle** on the map: when the coverage layer is activated an additional yellow circle with the theoretical free-space range is shown (EIRP + frequency + system margin); legend distinguishes "Measured (Convex Hull)" and "FSPL range (theor.)"
- **Station variables** – new template variables for station/RF data, available everywhere (auto-reply, bot, beacon, quick texts, send bar):
  - `{my-tx-power}` – TX power (e.g. 22 dBm)
  - `{my-eirp}` – calculated EIRP (e.g. 23.50 dBm)
  - `{my-antenna}` – antenna gain (e.g. 2.5 dBi)
  - `{my-antenna-type}` – antenna type (e.g. dipole)
  - `{my-antenna-height}` – antenna height (e.g. 10 m)
  - `{my-freq}` – operating frequency (e.g. 433.175 MHz)
- **CQ detection**: Incoming group messages are automatically checked for CQ calls (case-insensitive regex, no false positives for words like "FREQUENCY"):
  - Own callsign is suppressed; only groups from the active group filter are evaluated
  - **Toast notification** (yellow, similar to watchlist toast) with callsign, group and age; disappears automatically after 60 seconds
  - **CQ beep**: Morse pattern **CQ CQ** in CW style (700 Hz, 80 ms unit, correct dit/dah/word-space timing); only when audio is active
  - **TTS announcement**: e.g. "C Q C Q from Delta Hotel One Foxtrot Romeo in group 2 6 2" – only when voice announcements are active; follows the app language (DE/EN)
- **Toast stacking**: Watchlist and CQ toasts are stacked vertically in a shared container so both are visible simultaneously (previously overlapping)
- **OpenAI usage link**: Additional link to `https://platform.openai.com/usage` added in the AI section.

### Bugfixes
- **OpenAI balance link**: Migrated from deprecated dashboard endpoints to `/v1/organization/costs`.
- **CQ beep timing**: Correct Morse timing (inter-element 1u, inter-character 3u, word space 7u) without double gaps.
- **FSPL circle**: Contrast increased; circle is now also redrawn in `UpdateMarkersAsync` (previously only in `ToggleCoverageAsync`).
- **Station/RF fields in backup**: `TxPowerDbm`, `CableType`, `CableLengthM`, `AntennaGainDbi`, `AntennaHeightM`, `FrequencyMhz` were missing from the backup serialisation.

---

## [1.9.3] – released

### Features
- **Variable {telemetry}**: New template variable for the current telemetry string of the own station; available in auto-reply, bot, beacon and quick texts.
- **Maidenhead locator lowercase fix**: QTH locator is now output in normalised form (e.g. `JN48qn` instead of `JN48QN`).
- **@-Mention**: An `@` button appears next to every callsign in the monitor and group/broadcast messages; clicking inserts `@CALLSIGN` into the text input field.
- **Global search button**: New 🔎 button in the tab bar opens an AI search across all direct QSOs simultaneously (cross-channel).
- **Status bar 3-level adaptive**: Three layout levels (iPhone / iPad / Desktop) with `ResizeObserver` + `MutationObserver`; `getBoundingClientRect` for reliable overflow detection including Safari/iOS.
- **Node firmware/HW persistent**: `NodeHwId` and `NodeFirmware` are stored across restarts and displayed in the status bar.
- **Variables `{node-firmware}` / `{node-hw}`**: New template variables for the firmware version and hardware type of the connected MeshCom node; available in bot, quick texts and send bar.
- **Sequence number in monitor**: Outgoing messages show the assigned sequence number as soon as the node confirms it.

### Bugfixes
- **Status bar overflow loop**: `ResizeObserver` callback updates with a 120 ms delay (`setTimeout`) – prevents layout feedback loops on iOS/iPad.
- **iOS/Safari AudioContext**: Unlock on `touchstart`; TTS is skipped on iOS and only the AudioContext beep is used.
- **iOS/Safari TTS**: Speech synthesis is released on first touch; race condition between `cancel()` and `speak()` fixed.
- **ACK fallback time window**: ACK fallback for snapshot messages limited to a maximum of 10 minutes – prevents old messages from consuming new ACKs.
- **Range cloud (multiple fixes)**:
  - Cloud only shows directly heard stations (HopCount == 0) up to max. 500 km; if fewer than 3 direct connections, falls back to all GPS stations.
  - Legend rectangle was not displayed (missing `display:inline-block`).
- **`hw_id` parsing**: More robust evaluation (number + string); `NodeHwId` is set independently of `NodeFirmware`.

---

## [1.9.2] – released

### Performance
- **Settings**: Section contents are only rendered when the section is open (`@if (IsOpen(...))` guards for all 18 sections). On first load only section headers are rendered instead of all ~149 bindings → noticeably faster loading.
- **MH list & map**: New `OnMhChange` event in `ChatService` – MH list and map now only react to MH-relevant updates instead of every incoming packet.
- **Map**: Marker redraw is debounced by 400 ms to avoid multiple redraws on rapid incoming packets.
- **MH list**: QRZ.com lookups are only triggered for callsigns not yet in the cache.

### Features
- **MH list max. age**: Input changed from days to **hours** (`MhMaxAgeHours`). Existing values are automatically migrated (days × 24).
- **MH cleanup on save**: After saving settings, outdated MH entries are deleted immediately (not at the next interval).
- **MH cleanup on startup**: On application startup, outdated MH entries from the saved snapshot are cleaned up immediately.
- **Responsive status bar**: The status bar adapts dynamically to the available width. Elements are progressively hidden when space is insufficient (`ResizeObserver` + `MutationObserver`).

### Bugfixes
- **MH max. age**: The value `MhMaxAgeHours` was reset to 0 after a page change – bug in `SettingsService` fixed; the value is now correctly saved to `appsettings.override.json`.
- **Map – range cloud**: The range cloud (convex hull) was not recalculated after an MH update or MH purge and remained empty. `UpdateMarkersAsync()` now automatically re-invokes `setCoverage` when the display is active.

---

## [1.9.1] – released

### Features
- TTS announcement "New message from" at most once per callsign within 5 minutes.
- Voice announcement "New message from" takes priority over watchlist TTS.
- Welcome dialog revised.
- Beta label removed from database and MQTT.

---

## [1.9.0] – released

### Features
- First release of this major version.