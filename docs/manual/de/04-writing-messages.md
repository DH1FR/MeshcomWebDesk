# Nachrichten schreiben

Unten im Chat steht die **Sendeleiste**. Du wählst oben den Tab des Empfängers (Rufzeichen, Gruppe oder **All**), tippst
die Nachricht und sendest sie mit **Senden** oder der Eingabetaste.

## Länge der Nachricht

Eine LoRa-Nachricht darf höchstens **149 Zeichen** lang sein. Neben dem Eingabefeld zählt ein Zähler **X/149** mit:
grau, ab 130 gelb und ab 145 rot und fett. Längeres Tippen lässt das Feld nicht zu. Antworten des Bots und Baken-Texte,
die länger sind, teilt WebDesk selbst auf mehrere Pakete auf (mit zwei Sekunden Pause dazwischen).

## Variablen: `{}`

In Texten kannst du **Variablen** in geschweiften Klammern verwenden, die WebDesk beim Senden durch den aktuellen Wert
ersetzt. Der Knopf **`{}`** in der Sendeleiste öffnet eine scrollbare Tabelle mit allen Variablen und einer kurzen
Beschreibung. Ein Klick fügt die Variable an der Cursor-Position ein. Werte, die etwas länger zum Ermitteln brauchen,
werden erst beim Öffnen geladen.

Du kannst Variablen auch direkt tippen, zum Beispiel `{date}`. Mit der Taste **Tab** siehst du vorab, was daraus wird.
Beim Senden werden alle Variablen in jedem Fall ersetzt.

| Variable | Wert |
|---|---|
| `{mycall}` | Eigenes Rufzeichen |
| `{callsign}` | Rufzeichen des Gesprächspartners |
| `{dest-name}` / `{dest-loc}` | Vorname / Standort des Partners (aus QRZ.com) |
| `{mylocator}` / `{locator}` | Eigener QTH-Locator / QTH-Locator des Partners |
| `{rssi}` / `{snr}` | Signalstärke des letzten Empfangs |
| `{hw}` | Hardware-Typ des Partners |
| `{route}` / `{hops}` | Relay-Weg / Anzahl der Relay-Hops |
| `{date}` / `{time}` | Aktuelles Datum / Uhrzeit |
| `{hour}`, `{minute}`, `{weekday}`, `{day}`, `{month}` | Stunde (00–23), Minute (00–59), Wochentag (1 = Montag … 7 = Sonntag), Tag im Monat, Monat – gedacht für Bedingungen (siehe „Bedingungen in Texten“ unten) |
| `{last-qso}` | Datum und Uhrzeit des **vorigen** Kontakts mit diesem Rufzeichen (`kein QSO`, wenn es keinen gab) |
| `{telemetry}` | Telemetrie-Text |
| `{tele:Label}` | Ein einzelner Telemetrie-Wert mit Einheit, z. B. `{tele:temp.out}` → `22.5°C` (Label aus dem Telemetrie-Mapping) |
| `{temp}`, `{humidity}`, `{pressure}`, `{temp2}`, `{qnh}`, `{gasres}`, `{co2}` | Kurzform für den Telemetrie-Wert mit der jeweiligen **Rolle** im Mapping |
| `{node-temp}`, `{node-temp2}`, `{node-hum}`, `{node-press}`, `{node-batt}`, `{node-alt}` | Messwerte, die dein **Haupt-Node** selbst meldet: Temperatur, Temperatur 2 (OneWire), Luftfeuchte, Luftdruck, Akkustand, Höhe |
| `{dest-temp}`, `{dest-temp2}`, `{dest-hum}`, `{dest-press}`, `{dest-batt}` | Messwerte, die der **Gesprächspartner** gemeldet hat |
| `{node-firmware}` / `{node-hw}` | Firmware / Hardware deines Nodes |
| `{version}` | Version von WebDesk |
| `{my-tx-power}`, `{my-eirp}`, `{my-antenna}`, `{my-antenna-type}`, `{my-antenna-height}`, `{my-freq}` | Angaben zu deiner Station (aus den Einstellungen) |

Die Node-Messwerte (`{node-…}`, `{dest-…}`) kommen aus den Telemetrie-Paketen der Nodes und sind unabhängig von deiner Telemetrie-Datei. Sind sie älter als 2 Stunden oder nie gemeldet worden, bleiben sie leer.

Die Telemetrie-Einzelwerte gibt es nur, wenn sie im Telemetrie-Mapping eingerichtet sind **und** gerade ein Wert vorliegt; sonst bleibt die Variable leer. Die Auswahl **{}** in der Sendeleiste und die Variablentabellen in den Einstellungen zeigen nur die Werte, die gerade verfügbar sind.

Dieselben Variablen gelten auch in Schnelltexten, Auto-Reply, Bot-Befehlen und Baken. Welche Werte WebDesk hat, hängt
davon ab, was bekannt ist: Ohne QRZ.com-Anbindung gibt es zum Beispiel keinen Vornamen des Partners.

## Bedingungen in Texten: `{= … }`

Ein Text kann selbst entscheiden, was er sagt. Ein Block, der mit `{=` beginnt und mit `}` endet, wird **berechnet**; das
Ergebnis steht dann an seiner Stelle im Text:

```
{=if({tele:Regen} > 0, 'es regnet', 'trocken')}
{=if({node-temp} < 3, 'Glatteisgefahr', '')}
{=if({dest-batt} < 20, 'Akku von {callsign} schwach', '')}
{=if({hour} >= 22 or {hour} < 6, 'QRT-Zeit', 'QRV')}
```

Der erste liefert *es regnet*, solange der Telemetrie-Wert *Regen* über 0 liegt, sonst *trocken*. Das funktioniert überall,
wo Variablen funktionieren: Bake, Termin-Bake, Auto-Reply, Bot-Befehle, Schnelltexte, Sendeleiste.

- **Variablen** schreibst du im Block wie gewohnt in geschweiften Klammern: `{node-temp}`. Ein **Messwert ist im Block nur
  die Zahl** – `{node-temp}` ist `22.5`, nicht `22.5°C`. Text-Variablen wie `{callsign}` bleiben Text. Außerhalb eines Blocks ändert sich nichts.
- **Texte** stehen in einfachen Anführungszeichen: `'trocken'`. Variablen innerhalb der Anführungszeichen werden danach
  eingesetzt, `'Akku von {callsign} schwach'` funktioniert also. Soll eine Variable vor oder hinter einem Text stehen, setze sie
  **in** die Anführungszeichen – ein `+` zwischen Text und Zahl geht nicht.
- **Fehlende Werte:** Ein Messwert, der nicht vorliegt (Node hat ihn nie gemeldet, älter als 2 Stunden, Telemetrie-Datei
  fehlt), zählt als *leer*. Ein Vergleich mit einem leeren Wert ist *falsch*. `has({node-temp})` fragt, ob ein Wert da ist:
  `{=if(has({node-temp}), 'es hat {node-temp}', 'keine Temperatur')}`.
- **Vergleichen:** `<`, `>`, `<=`, `>=`, `=`, `!=`; verknüpfen: `and`, `or`, `not`. Text vergleichst du mit `=`:
  `{=if({callsign} = 'OE1KBC-1', 'schön, dass du wieder da bist', '')}`.
- **Mehrere Zweige:** `ifs(Bedingung1, Text1, Bedingung2, Text2, …, sonst)`, z. B.
  `{=ifs({hour} < 6, 'Nacht', {hour} < 12, 'Morgen', 'Tag')}`.
- **Rechnen:** `+ - * /` und Funktionen wie `Round(x, 1)`, `Min`, `Max`, `Abs`, `Floor`, `Ceiling`, `Sqrt`, `Pow`. Dezimalzahlen schreibt man mit **Punkt**: `0.5`.
- **Sprache:** Die Ausdrücke wertet die kleine Bibliothek **NCalc** aus – kein Skript, kein Zugriff auf Dateien oder das System, nur auf die Variablen
  des Textes. Alle Operatoren und Funktionen (`if`, `ifs`, `in`, `Round`, `Min`, `Max`, `Abs`, `Floor`, `Pow` … ) und die Schreibweise stehen in der
  [NCalc-Dokumentation](https://ncalc.github.io/ncalc/) (Projekt: <https://github.com/ncalc/ncalc>). Anders als dort schreibst du Variablen als `{name}` statt `[name]`;
  `has()` ist eine Ergänzung von MeshCom WebDesk.
- **Termin-Bake:** `{days_until}` und `{hours_until}` sind im Block Zahlen, `{title}`, `{event_date}` und `{event_time}` Text.
- Im Block nicht verfügbar: `{last-qso}` (braucht eine Datenbankabfrage).

- **Mehrzeilig schreiben:** Bei längeren Bedingungen darf der Text in den Einstellungen über mehrere Zeilen gehen (Schnelltexte und Bot-Antworten
  sind mehrzeilige Felder). Zeilenumbrüche und Einrückungen dienen nur der Lesbarkeit: Beim Senden wird jeder Zeilenumbruch zu einem Leerzeichen.
  Der Knopf **{=} Formatieren** neben dem Textfeld verteilt einen langen Ausdruck selbst auf mehrere Zeilen (ein Argument pro Zeile, nach
  Verschachtelung eingerückt). Der gesendete Text bleibt dabei gleich; Text in Anführungszeichen und Variablen bleiben unverändert.

**Ein vollständiges Beispiel** – eine Bake mit Gruß nach Tageszeit, Temperatur und je nach Wetter einem Zusatz:

```
{=if({hour} < 11, 'Guten Morgen', if({hour} < 18, 'Guten Tag', 'Guten Abend'))} aus Neustadt/Hessen ({mylocator}) bei {tele:temp}{=if({tele:rain} > 0, ', Regen {tele:rain}', '')}{=if({tele:wind} > 5, ', Wind {tele:wind}', '')} 73 de Ralf, DH1FR
```

- Um 9 Uhr, trocken und windstill: *Guten Morgen aus Neustadt/Hessen (JO40aa) bei 12.5°C 73 de Ralf, DH1FR*
- Um 14 Uhr, 0.4 Regen und Wind 8: *Guten Tag aus Neustadt/Hessen (JO40aa) bei 12.5°C, Regen 0.4 mm, Wind 8 km/h 73 de Ralf, DH1FR*

Die drei Blöcke arbeiten unabhängig: Der erste wählt den Gruß, die beiden anderen liefern nur dann einen Text, wenn die Bedingung stimmt,
sonst bleibt nichts stehen. `{mylocator}` und `{tele:temp}` stehen **außerhalb** der Blöcke und werden wie gewohnt eingesetzt. Die Namen hinter
`tele:` sind die Bezeichnungen aus deiner Telemetrie-Zuordnung (hier *temp*, *rain*, *wind*). Die Einheit (°C, mm, km/h) stammt aus der Zuordnung und wird mit eingesetzt. Fehlt ein Messwert, ist der Vergleich falsch,
und der Zusatz entfällt.

So lang lässt sich das kaum lesen. In den Einstellungen verteilt **{=} Formatieren** den ersten Block auf mehrere Zeilen:

```
{=
  if(
    {hour} < 11,
    'Guten Morgen',
    if({hour} < 18, 'Guten Tag', 'Guten Abend')
  )
} aus Neustadt/Hessen ({mylocator}) bei {tele:temp}{= if({tele:rain} > 0, ', Regen {tele:rain}', '') }{= if({tele:wind} > 5, ', Wind {tele:wind}', '') } 73 de Ralf, DH1FR
```

Gesendet wird in beiden Fällen derselbe Text.

Ein Block, der nicht funktioniert (Tippfehler, unbekannte Variable), ergibt einen **leeren Text**, der Grund steht im Log. In den
**Einstellungen** zeigt eine Zeile unter dem Textfeld eine **Vorschau** des fertigen Textes (ohne Gesprächspartner, daher sind
`{callsign}` und `{dest-…}` dort leer) – oder sagt, was in welchem Block falsch ist. Der Längenzähler zeigt die Länge des *fertigen* Textes,
nicht die der Formel.

## Schnelltexte ⚡

Schnelltexte sind Knöpfe in der Sendeleiste mit vorbereiteten Texten. Ein Klick **lädt den Text in das Eingabefeld**.
Du kannst ihn vor dem Senden noch anpassen. Variablen sind erlaubt.

- Die Knöpfe richtest du unter **Einstellungen → Schnelltexte** ein. Im Menü ⚡ lassen sie sich per **Drag & Drop**
  umsortieren; die neue Reihenfolge wird sofort gespeichert.
- Mit **Export** und **Import** sicherst du die Liste in einer Datei (`MeshComWebDesk-quick-texts.json`) oder gibst sie an
  andere Funkamateure weiter. Ein Import ersetzt die vorhandene Liste.

## Emoji-Auswahl: 😀

Fehlt deinem Rechner eine Emoji-Tastatur (Remote-Desktop, Windows Server, manche Linux-Desktops, Raspberry Pi), öffnest du mit dem
Knopf **😀** neben **{}** eine Auswahl. Oben wechselst du die Gruppe (🕘 zuletzt benutzt, Gesichter, Gesten, **Amateurfunk**, Technik,
Wetter, Orte, Essen, Symbole), ein Klick fügt das Emoji an der Cursor-Position ein. Die Auswahl bleibt offen, so setzt du mehrere hintereinander.

- Der Tooltip zeigt den **Kurzcode** (z. B. `:heart:`, `:coffee:`, `:73:`) und die **Bytes**, die das Emoji im Funkpaket kostet.
  Ein Emoji braucht meist 12 Bytes; im Paket stehen etwa 200 Bytes zur Verfügung, rund 16 Emojis passen also in eine Nachricht.
  Der Zähler **X/149** rechnet das mit.
- Die Gruppe **Amateurfunk** hat Bilder mit Funk-Bezug: 📡 Antenne, 📻 Funkgerät, 🗼 Mast oder Relais, 🎙️ Sprechfunk, 🌐 DX, 🌌 Moonbounce, 🚨 Notfunk, 📬 QSL, ⛰️ SOTA, ⛺ Fieldday. Ein eigenes Amateurfunk-Emoji gibt es in Unicode nicht. Zusätzlich gibt es `:73:` (👋), `:88:` (😘) und `:pota:` (🌳).
- Die Kurzcodes kannst du auch tippen: `:heart:` wird nach dem Leerzeichen zu ❤️ (gleiche Einstellung wie die Emoticons, siehe unten).
- Auf Handy und Tablet fehlt der Knopf, dort gibt es die Emoji-Tastatur des Geräts. Die Auswahl enthält nur einfache Emojis
  ohne Hautfarben, die auch ältere Systeme darstellen.
- **Linux:** Zeigt dein System Kästchen ☐ statt Emojis, fehlt die Schrift. Installiere sie mit `sudo apt install fonts-noto-color-emoji`
  und starte den Browser neu.

## Emoticons werden zu Emojis

Texte wie `;-)`, `:D`, `<3` oder die Kurzcodes aus der Emoji-Auswahl (`:heart:`) wandelt WebDesk in Emojis um: schon beim Tippen, sobald du ein Leerzeichen setzt, und beim
Senden für das letzte Wort. Das ist standardmäßig an und lässt sich unter **Einstellungen → Chat & Anzeige → Chat & Monitor** mit
**Emoticons in Emojis umwandeln** ausschalten. Es funktioniert auch auf der iPhone-Tastatur.

## Andere ansprechen

- Mit dem **@**-Knopf neben einem Rufzeichen (im Chat oder im Monitor) fügst du `@RUFZEICHEN` an der Cursor-Position ein.
  Das ist praktisch, wenn du in einer Gruppe jemanden ansprechen willst.
- Ein Klick auf ein Rufzeichen öffnet den Tab dieser Station, ohne dass du suchen musst.
- Mit **+** öffnest du einen Tab für ein Rufzeichen oder eine Gruppe, z. B. `OE1KBC`, `#gruppe` oder `*`.
- Beginnt eine Nachricht wie ein Bot-Befehl (`--cmd` oder `>cmd`) und soll in einen **Gruppen- oder Broadcast-Tab** gehen, fragt WebDesk vorher nach, weil dort alle mitlesen und Bots öffentlich antworten können. *Abbrechen* legt den Text zurück ins Eingabefeld.

## Nachricht kopieren

Fährst du in einem Direkt-Chat über eine Nachricht, erscheint ein Knopf 📋. Er kopiert den Text in die Zwischenablage.

## Rechtschreibung

Das Eingabefeld nutzt die **Rechtschreibprüfung deines Browsers**. Falsch geschriebene Wörter werden unterstrichen, wenn
die Prüfung in den Browser-Einstellungen eingeschaltet ist.

Weiter mit [Benachrichtigungen](05-notifications.md).
