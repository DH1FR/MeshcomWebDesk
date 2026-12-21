# Backup, maintenance and troubleshooting

## Where WebDesk keeps its data

| What | Where |
|---|---|
| Settings you save in the interface | `<DataPath>/appsettings.override.json` |
| Chats, MH list and monitor | in the folder `<DataPath>` (WebDesk saves on exit and every 5 minutes) |
| Access protection password (hash) | `<DataPath>/access.json` |
| Keys | `<DataPath>/keys` |
| Log files | in the folder `logs` (adjustable with `LogPath`) |
| Additional language files | `<DataPath>/languages/` |

Without your own setting `data/`, `logs/` and the keys are **next to the program**. With Docker they are the folders `./data`,
`./logs` and `./keys` next to `docker-compose.yml`. On exit WebDesk saves its state and restores it at the next start.
Settings you change in the interface are written to the file `appsettings.override.json`. The supplied `appsettings.json`
stays unchanged (with Docker it may be read-only).

## Backing up and restoring settings

Under **Settings → System → Backup & Restore** (at the very bottom) you back up **all settings** into an encrypted file:

- You choose a **password**. The file is called `MeshComWebDesk-settings.enc`; you can change the name before the export.
- It also contains passwords and keys (QRZ.com, MQTT, AI, database …), encrypted with **AES-256**. It can be restored on
  another computer or operating system.
- **Restoring:** pick the file, enter the password, WebDesk checks it, saves the settings and reloads the page. A wrong
  password, a damaged file or missing details produce a clear error message.

> ⚠️ **The password is not stored anywhere.** If it is lost, the file can no longer be opened.

The access protection password (`access.json`, see [Security](09-security.md)) is not part of this backup.

## Updating

Updating is covered in the chapter [Quick start and installation](01-install.md). Without Docker WebDesk updates itself on the
page **About → Update / backups** and creates a backup first.

## Deleting data

The **Clear** page removes **all stored chats, monitor entries and the MH list**. This cannot be undone; WebDesk asks first.
Your settings stay unchanged.

## Console: operating the node directly

The **Console** page (`/telnet`) gives you the node's command line in the browser. It appears in the menu bar once you
switch the console on under **Settings → Connection → Console**. There you also choose the way:

- **TLS console:** over the network, encrypted. Handy when the node cannot be reached over USB (e.g. outdoors). It needs firmware
  **v4.35p.05.13 or newer**. On the node you switch it on with `--tlsconsole on` and set a password with `--passwd <password>`.
  In WebDesk you enter the device IP and the password. On the first connect WebDesk shows the node's certificate; you accept it
  with **Trust & Save**.
- **Serial console (USB):** directly on the node's USB port. You choose port and baud rate. On Windows you use the plain name
  (`COM3`), on Linux and Docker you pass the device (`/dev/ttyUSB0`) through to the container.

The console has buttons to **pause** the display, **clear** the display, for an **OTA update** of the node (with a
countdown) and to **reboot** the node (with a confirmation). The **command helper** helps you find the node's commands.

**Command history:** With **↑** and **↓** in the input field you bring back the commands you sent before, like in a terminal.
If you go past the newest command, what you had just typed comes back. WebDesk remembers the last 100 commands in the browser,
so they survive a page reload. The same command sent twice in a row is listed once. Commands that set a password (`--passwd`,
`--password`, `--pwd`) are never stored.

### Command helper

The **Commands** button in the console opens the **command helper**. It shows the node's commands as cards, grouped by topic
(LoRa, identity, display & sound, GPS, mesh & routing, WLAN & IP, services, sensors and more). This way you change values without knowing the commands by heart. To find what you need among the many commands:

- **Search field:** type part of the name or description (e.g. `kiss`, `wifi`, `bl`). Only the matching commands remain and the groups with hits open.
- **Groups** are collapsed and show how many commands they hold. A click on the group bar at the top jumps to the group; the browser remembers which ones are open. **Expand all / Collapse all** acts on all groups.
- **Favorites:** the **☆** on a card pins the command in the **Favorites** block at the very top (click again to remove it). The browser remembers them, so they apply per browser and computer.
- **Only what the node reports** hides every command whose value the node has not reported yet.
- **Queries & actions** (e.g. `info`, `lora`, `wifistat`) are buttons at the top. Rarely needed debug and telemetry-format commands are in the **Debug & expert** group.

- **Switches** (on/off), **number fields** with unit and limits, **drop-down lists**, **text fields** and **actions** that do
  something right away. Dangerous actions such as reboot or OTA ask first.
- When you open it for the first time with a connected console, WebDesk reads the node's state once on its own (`--info`).
  **Refresh** reads it again at any time. Where the firmware does not report a value, the card shows the value sent last.
- If the node answers with an error message, WebDesk leaves the displayed value unchanged and tells you.

The helper also knows the newer commands of the firmware, for example:

- **Network:** `--setnet` (gateway network *auto*, *inet* or *hamnet*; replaces `--sethamnet` and `--setinet`), `--mtu`,
  `--setudpcall`, `--blockcall` (blocked callsigns), `--remotemgmt` and `--rmstrictsecurity` (remote management over LoRa) and
  the APRS-IS weather report (`--aprswx`, `--aprswxint`, `--aprswxcall`, `--sendaprswx`).
- **System:** `--autoupdate`, `--updchan` and `--update` (firmware update, ESP32 only), `--settz` (time zone), `--id`, `--stor`,
  `--gpiocontrol`, `--charge led` and the display commands of the T-Deck (`--bl`, `--bl auto`, `--bl mode`, `--theme`,
  `--chatfont`).
- **Sensors:** `--uv`, `--wind`, `--windpin`, `--windcal`.

> **Careful:** `--update` with *install* or *apply* starts a firmware update and reboots the node – without further
> confirmation. Not every node knows every command; some exist only on certain boards (e.g. T-Deck or ESP32). A command that is
> not supported is answered with an error message from the node.

## Log files

WebDesk writes daily log files into the folder `logs` (how long they are kept you set under **Settings → System → Logging**).
Optionally there is a log of the UDP traffic for analysis. On Linux with systemd `journalctl -u meshcom-webdesk -f` shows the
running log.

You can also read the log files in the browser: **Settings → System → Logging** lists them with size and date. A click on a
name shows the last entries (choose 200 to 2000); warnings are yellow, errors red, and a stack trace stays with its entry.
Filter by text or by level (*Warnings and errors*, *Errors only*), or tick *Auto refresh* to follow the running log. The **⬇**
button downloads the whole file – your operating system opens it in your default editor. That is also the way to read a log
of WebDesk on a server (Docker) without logging in there. **↗ Own window** opens the selected file in a separate browser
window that is all log – ideal for a second screen while you work in WebDesk.

## Troubleshooting

### No messages arrive

Look at the **UDP indicator** in the status bar and go through the list in the chapter
[Connecting the node](02-connect-node.md) (section "Checking that it works"). The most common causes:

- Target IP on the node wrong or a broadcast address (no longer allowed from firmware 4.40a.10)
- UDP port 1799 blocked in the firewall
- The **SSID** in the callsign does not match the node (warning **⚠️ Callsign?**)
- Node and computer not in the same network
- A second program occupies the port (🔴 *No socket*)
- Right after booting or waking from standby the network adapter may not have its IP yet: WebDesk then retries opening the socket every 5 seconds and turns green by itself, no restart needed

The button **🔍 Check** on the node card names concrete errors.

### I cannot reach WebDesk from my phone

- The computer and the phone must be in the **same network**, and the address is `http://<IP-of-the-computer>:5162`.
- Check whether a firewall blocks port **5162**.
- With access protection switched on you have to log in ([Security](09-security.md)).

### The app cannot be installed, desktop notifications do not appear

Both need a **secure connection** (HTTPS or `localhost`), see [Security](09-security.md). On a phone the certificate must also
be installed as trusted.

### A telemetry value does not reach the node

The node only takes over values if it has **no real sensors** and the firmware supports it. WebDesk suspends sending if no
matching echo comes from the node within 20 seconds. The setting is kept, though. More in [Automation](06-automation.md).

### Forgot the password

See [Security](09-security.md) (`--reset-password`).

### Something does not work and I do not know why

1. Open the **monitor** and check whether packets from the node arrive at all.
2. Look into the log file (see above).
3. If you report a problem on GitHub, include the **WebDesk version** (**About** page), the node's **firmware version** and your
   settings.

Continue with the [Reference](11-reference.md).
