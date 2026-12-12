# Writing messages

At the bottom of the chat is the **send bar**. You pick the recipient's tab at the top (callsign, group or **All**), type
the message and send it with **Send** or the Enter key.

## Message length

A LoRa message may be at most **149 characters** long. A counter **X/149** next to the input field counts along: grey,
yellow from 130 and red and bold from 145. The field does not accept more. Replies of the bot and beacon texts that are
longer are split into several packets by WebDesk itself (with a two-second pause in between).

## Variables: `{}`

In texts you can use **variables** in curly braces, which WebDesk replaces with the current value when sending. The
**`{}`** button in the send bar opens a scrollable table of all variables with a short description. A click inserts the
variable at the cursor position. Values that take a moment to determine are loaded only when you open the table.

You can also type variables directly, for example `{date}`. With the **Tab** key you see in advance what it becomes.
When sending, all variables are replaced in any case.

| Variable | Value |
|---|---|
| `{mycall}` | Own callsign |
| `{callsign}` | Callsign of the chat partner |
| `{dest-name}` / `{dest-loc}` | First name / location of the partner (from QRZ.com) |
| `{mylocator}` / `{locator}` | Own QTH locator / QTH locator of the partner |
| `{rssi}` / `{snr}` | Signal strength of the last reception |
| `{hw}` | Hardware type of the partner |
| `{route}` / `{hops}` | Relay path / number of relay hops |
| `{date}` / `{time}` | Current date / time |
| `{hour}`, `{minute}`, `{weekday}`, `{day}`, `{month}` | Hour (00–23), minute (00–59), weekday (1 = Monday … 7 = Sunday), day of month, month – meant for conditions (see “Conditions in texts” below) |
| `{last-qso}` | Date and time of the **previous** contact with this callsign (`no QSO` if there was none) |
| `{telemetry}` | Telemetry text |
| `{tele:Label}` | A single telemetry value with its unit, e.g. `{tele:temp.out}` → `22.5°C` (label from the telemetry mapping) |
| `{temp}`, `{humidity}`, `{pressure}`, `{temp2}`, `{qnh}`, `{gasres}`, `{co2}` | Short form for the telemetry value that has this **role** in the mapping |
| `{node-temp}`, `{node-temp2}`, `{node-hum}`, `{node-press}`, `{node-batt}`, `{node-alt}` | Values that your **main node** reports itself: temperature, temperature 2 (OneWire), humidity, air pressure, battery level, altitude |
| `{dest-temp}`, `{dest-temp2}`, `{dest-hum}`, `{dest-press}`, `{dest-batt}` | Values that the **chat partner** has reported |
| `{node-firmware}` / `{node-hw}` | Firmware / hardware of your node |
| `{version}` | WebDesk version |
| `{my-tx-power}`, `{my-eirp}`, `{my-antenna}`, `{my-antenna-type}`, `{my-antenna-height}`, `{my-freq}` | Details of your station (from the settings) |

The node values (`{node-…}`, `{dest-…}`) come from the telemetry packets of the nodes and are independent of your telemetry file. If they are older than 2 hours or were never reported, they stay empty.

The single telemetry values exist only if they are set up in the telemetry mapping **and** a value is currently available; otherwise the variable stays empty. The **{}** picker in the send bar and the variable tables in the settings show only the values that are available right now.

The same variables work in quick texts, auto-reply, bot commands and beacons. Which values WebDesk has depends on what
is known: without the QRZ.com integration, for example, there is no first name of the partner.

## Conditions in texts: `{= … }`

A text can decide by itself what to say. A block that starts with `{=` and ends with `}` is **calculated**; the result
takes its place in the text:

```
{=if({tele:Rain} > 0, 'it is raining', 'dry')}
{=if({node-temp} < 3, 'black ice', '')}
{=if({dest-batt} < 20, 'battery of {callsign} is low', '')}
{=if({hour} >= 22 or {hour} < 6, 'QRT time', 'on air')}
```

The first one gives *it is raining* as long as the telemetry value *Rain* is above 0, otherwise *dry*. It works everywhere
variables work: beacon, calendar beacon, auto-reply, bot commands, quick texts, send bar.

- **Variables** are written inside the block as usual, in braces: `{node-temp}`. In a block, a **measured value is just the
  number** – `{node-temp}` is `22.5`, not `22.5°C`. Text variables such as `{callsign}` stay text. Outside a block nothing changes.
- **Texts** go between single quotes: `'dry'`. Variables inside the quotes are filled in afterwards, so
  `'battery of {callsign} is low'` works. To put a variable in front of or behind text, put it **inside** the quotes
  – a `+` between text and number does not work.
- **Missing values:** a measurement that is not available (node never reported it, older than 2 hours, telemetry file
  missing) counts as *empty*. A comparison with an empty value is *false*. `has({node-temp})` asks whether there is a
  value: `{=if(has({node-temp}), 'it is {node-temp}', 'no temperature')}`.
- **Comparing:** `<`, `>`, `<=`, `>=`, `=`, `!=`; combining: `and`, `or`, `not`. Text is compared with `=`:
  `{=if({callsign} = 'OE1KBC-1', 'welcome back', '')}`.
- **Several branches:** `ifs(condition1, text1, condition2, text2, …, otherwise)`, e.g.
  `{=ifs({hour} < 6, 'night', {hour} < 12, 'morning', 'day')}`.
- **Calculating:** `+ - * /` and functions such as `Round(x, 1)`, `Min`, `Max`, `Abs`, `Floor`, `Ceiling`, `Sqrt`, `Pow`. Decimals are written with a **point**: `0.5`.
- **Language:** the expressions are evaluated by the small **NCalc** library – no script, no access to files or the system, only to the
  variables of the text. All operators and functions (`if`, `ifs`, `in`, `Round`, `Min`, `Max`, `Abs`, `Floor`, `Pow` …) and the syntax are described in the
  [NCalc documentation](https://ncalc.github.io/ncalc/) (project: <https://github.com/ncalc/ncalc>). Unlike there, variables are written as `{name}` instead of `[name]`;
  `has()` is an addition of MeshCom WebDesk.
- **Calendar beacon:** `{days_until}` and `{hours_until}` are numbers in a block, `{title}`, `{event_date}` and `{event_time}` are text.
- Not available in a block: `{last-qso}` (it needs a database query).

- **Writing over several lines:** for longer conditions the text may span several lines in Settings (quick texts and bot responses are
  multi-line fields). Line breaks and indentation are only for readability: when sending, each line break becomes one blank. The
  **{=} Format** button next to the text field lays a long expression out over several lines by itself (one argument per line, indented by
  nesting). The sent text stays the same; text in quotes and variables are left unchanged.

**A complete example** – a beacon with a greeting by time of day, the temperature and, depending on the weather, an addition:

```
{=if({hour} < 11, 'Guten Morgen', if({hour} < 18, 'Guten Tag', 'Guten Abend'))} aus Neustadt/Hessen ({mylocator}) bei {tele:temp}{=if({tele:rain} > 0, ', Regen {tele:rain}', '')}{=if({tele:wind} > 5, ', Wind {tele:wind}', '')} 73 de Ralf, DH1FR
```

- At 9 a.m., dry and calm: *Guten Morgen aus Neustadt/Hessen (JO40aa) bei 12.5°C 73 de Ralf, DH1FR*
- At 2 p.m., 0.4 rain and wind 8: *Guten Tag aus Neustadt/Hessen (JO40aa) bei 12.5°C, Regen 0.4 mm, Wind 8 km/h 73 de Ralf, DH1FR*

The three blocks work independently: the first picks the greeting, the other two give a text only when their condition is true,
otherwise nothing is left. `{mylocator}` and `{tele:temp}` are **outside** the blocks and are filled in as usual. The names after
`tele:` are the labels from your telemetry mapping (here *temp*, *rain*, *wind*). The unit (°C, mm, km/h) comes from the mapping and is inserted too. If a measurement is missing, the comparison is false
and the addition is left out.

That is hard to read as one line. In Settings, **{=} Format** spreads the first block over several lines:

```
{=
  if(
    {hour} < 11,
    'Guten Morgen',
    if({hour} < 18, 'Guten Tag', 'Guten Abend')
  )
} aus Neustadt/Hessen ({mylocator}) bei {tele:temp}{= if({tele:rain} > 0, ', Regen {tele:rain}', '') }{= if({tele:wind} > 5, ', Wind {tele:wind}', '') } 73 de Ralf, DH1FR
```

Both versions send the same text.

A block that does not work (typo, unknown variable) gives an **empty text**, and the reason is written to the log. In
**Settings**, a line below the text field shows a **preview** of the finished text (without a chat partner, so
`{callsign}` and `{dest-…}` are empty there) – or says what is wrong in which block. The length counter shows the length of the *finished* text,
not of the formula.

## Quick texts ⚡

Quick texts are buttons in the send bar with prepared texts. A click **loads the text into the input field**. You can
still adjust it before sending. Variables are allowed.

- You set up the buttons under **Settings → Quick Texts**. In the ⚡ menu you can reorder them by **drag & drop**; the
  new order is saved immediately.
- With **Export** and **Import** you back up the list in a file (`MeshComWebDesk-quick-texts.json`) or share it with other
  operators. An import replaces the existing list.

## Emoji picker: 😀

If your computer has no emoji keyboard (remote desktop, Windows Server, some Linux desktops, Raspberry Pi), the **😀** button next to
**{}** opens a picker. The tabs on top switch the group (🕘 recently used, faces, gestures, **ham radio**, tech, weather, places,
food, symbols); a click inserts the emoji at the cursor position. The picker stays open, so you can add several in a row.

- The tooltip shows the **shortcode** (e.g. `:heart:`, `:coffee:`, `:73:`) and the **bytes** the emoji costs in the radio packet.
  An emoji usually takes 12 bytes; a packet has about 200 bytes, so roughly 16 emoji fit into one message. The **X/149** counter
  takes this into account.
- The **Ham radio** group has pictures with a radio connection: 📡 antenna, 📻 radio, 🗼 mast or relay, 🎙️ voice, 🌐 DX, 🌌 moonbounce, 🚨 emergency, 📬 QSL, ⛰️ SOTA, ⛺ field day. Unicode has no emoji of its own for amateur radio. In addition there are `:73:` (👋), `:88:` (😘) and `:pota:` (🌳).
- You can also type the shortcodes: `:heart:` becomes ❤️ after the space (same setting as the emoticons, see below).
- On phones and tablets the button is not shown, because the device has its own emoji keyboard. The picker only contains simple
  emoji without skin tones, which older systems can draw as well.
- **Linux:** if your system shows boxes ☐ instead of emoji, the font is missing. Install it with
  `sudo apt install fonts-noto-color-emoji` and restart the browser.

## Emoticons become emoji

WebDesk converts texts such as `;-)`, `:D`, `<3` or the shortcodes of the emoji picker (`:heart:`) into emoji: while you type, as soon as you press the space bar, and for
the last word when sending. This is on by default and can be switched off under
**Settings → Chat & display → Chat & Monitor** with **Convert emoticons to emoji**. It also works on the iPhone keyboard.

## Addressing others

- With the **@** button next to a callsign (in the chat or in the monitor) you insert `@CALLSIGN` at the cursor position.
  This is handy when you want to address somebody in a group.
- A click on a callsign opens that station's tab, so you do not have to search for it.
- With **+** you open a tab for a callsign or a group, e.g. `OE1KBC`, `#group` or `*`.
- If a message starts like a bot command (`--cmd` or `>cmd`) and is about to go into a **group or broadcast tab**, WebDesk asks for confirmation first, because everybody there sees it and bots may answer in public. *Cancel* puts the text back into the input field.

## Copying a message

If you hover over a message in a direct chat, a 📋 button appears. It copies the text to the clipboard.

## Spelling

The input field uses your **browser's spell checker**. Misspelled words are underlined if spell checking is switched on in
the browser settings.

Continue with [Notifications](05-notifications.md).
