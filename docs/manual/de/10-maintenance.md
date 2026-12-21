# Sicherung, Wartung und Fehlersuche

## Wo WebDesk seine Daten ablegt

| Was | Wo |
|---|---|
| Einstellungen, die du in der Oberfläche speicherst | `<DataPath>/appsettings.override.json` |
| Chats, MH-Liste und Monitor | im Ordner `<DataPath>` (WebDesk speichert beim Beenden und alle 5 Minuten) |
| Zugriffsschutz-Passwort (Hash) | `<DataPath>/access.json` |
| Schlüssel | `<DataPath>/keys` |
| Logdateien | im Ordner `logs` (einstellbar mit `LogPath`) |
| Zusätzliche Sprachdateien | `<DataPath>/languages/` |

Ohne eigene Einstellung liegen `data/`, `logs/` und die Schlüssel **neben dem Programm**. Unter Docker sind es die Ordner
`./data`, `./logs` und `./keys` neben der `docker-compose.yml`. Beim Beenden speichert WebDesk den Zustand und stellt ihn beim
Start wieder her. Einstellungen, die du in der Oberfläche änderst, schreibt WebDesk in die Datei `appsettings.override.json`.
Die mitgelieferte `appsettings.json` bleibt unverändert (unter Docker darf sie schreibgeschützt sein).

## Einstellungen sichern und wiederherstellen

Unter **Einstellungen → System → Datensicherung** (ganz unten) sicherst du **alle Einstellungen** in eine verschlüsselte Datei:

- Du vergibst ein **Passwort**. Die Datei heißt `MeshComWebDesk-settings.enc`, den Namen kannst du vor dem Export ändern.
- Sie enthält auch Passwörter und Schlüssel (QRZ.com, MQTT, KI, Datenbank …), verschlüsselt mit **AES-256**. Sie lässt sich auf
  einem anderen Rechner oder Betriebssystem wiederherstellen.
- **Wiederherstellen:** Datei auswählen, Passwort eingeben, WebDesk prüft sie, speichert die Einstellungen und lädt die Seite
  neu. Bei falschem Passwort, beschädigter Datei oder fehlenden Angaben erscheint eine klare Fehlermeldung.

> ⚠️ **Das Passwort wird nirgends gespeichert.** Geht es verloren, lässt sich die Datei nicht mehr öffnen.

Nicht in dieser Sicherung enthalten ist das Passwort des Zugriffsschutzes (`access.json`, siehe
[Sicherheit](09-security.md)).

## Aktualisieren

Das Aktualisieren steht im Kapitel [Schnellstart und Installation](01-install.md). Ohne Docker aktualisiert sich WebDesk
auf der Seite **Über → Aktualisieren / Sicherungen** selbst und legt vorher eine Sicherung an.

## Daten löschen

Die Seite **Löschen** entfernt **alle gespeicherten Chats, Monitor-Einträge und die MH-Liste**. Das lässt sich nicht
rückgängig machen, WebDesk fragt vorher nach. Deine Einstellungen bleiben unverändert.

## Konsole: Node direkt bedienen

Die Seite **Console** (`/telnet`) gibt dir die Kommandozeile des Nodes im Browser. Sie erscheint in der Menüleiste, sobald
du die Konsole unter **Einstellungen → Verbindung → Console** einschaltest. Dort wählst du auch den Weg:

- **TLS-Konsole:** über das Netzwerk, verschlüsselt. Praktisch, wenn der Node nicht per USB erreichbar ist (z. B. im
  Freien). Sie braucht Firmware **ab v4.35p.05.13**. Am Node schaltest du sie mit `--tlsconsole on` ein und setzt ein Passwort mit
  `--passwd <Passwort>`. In WebDesk trägst du die Device-IP und das Passwort ein. Beim ersten Verbinden zeigt WebDesk das
  Zertifikat des Nodes an, mit **Trust & Save** übernimmst du es.
- **Serielle Konsole (USB):** direkt am USB-Anschluss des Nodes. Du wählst Port und Baudrate. Unter Windows nimmst du den
  einfachen Namen (`COM3`), unter Linux und Docker reichst du das Gerät (`/dev/ttyUSB0`) in den Container durch.

Die Konsole hat Knöpfe zum **Anhalten** der Anzeige, **Löschen** der Anzeige, für ein **OTA-Update** des Nodes (mit
Countdown) und zum **Neustart** des Nodes (mit Rückfrage). Der **Befehlshelfer** hilft, die Befehle des Nodes zu finden.

**Befehlshistorie:** Mit **↑** und **↓** im Eingabefeld holst du die zuletzt gesendeten Befehle zurück, wie in einem
Terminal. Blätterst du über den neuesten Befehl hinaus, kommt zurück, was du gerade getippt hattest. WebDesk merkt sich die
letzten 100 Befehle im Browser, sie bleiben also nach dem Neuladen der Seite erhalten. Zweimal derselbe Befehl in Folge steht
nur einmal in der Liste. Befehle, die ein Passwort setzen (`--passwd`, `--password`, `--pwd`), werden nie gespeichert.

### Befehlshelfer

Mit dem Knopf **Befehle** in der Konsole öffnest du den **Befehlshelfer**. Er zeigt die Befehle des Nodes als Karten, nach
Themen gruppiert (LoRa, Identität, Anzeige & Ton, GPS, Mesh & Routing, WLAN & IP, Dienste, Sensoren u. a.). So stellst du
Werte ein, ohne die Befehle auswendig zu kennen. Damit du bei den vielen Befehlen schnell findest, was du suchst:

- **Suchfeld:** Tippe einen Teil des Namens oder der Beschreibung (z. B. `kiss`, `wifi`, `bl`). Es bleiben nur die passenden Befehle stehen, die Gruppen mit Treffern öffnen sich.
- **Gruppen** sind eingeklappt und zeigen die Anzahl ihrer Befehle. Ein Klick auf die Gruppenleiste oben springt zur Gruppe; welche offen sind, merkt sich der Browser. **Alle aufklappen/zuklappen** wirkt auf alle Gruppen.
- **Favoriten:** Mit dem **☆** an einer Karte pinnst du einen Befehl in den Block **Favoriten** ganz oben (erneut klicken entfernt ihn wieder). Die Favoriten merkt sich der Browser, sie gelten also pro Browser und Rechner.
- **Nur was der Node meldet** blendet alle Befehle aus, deren Wert der Node noch nicht gemeldet hat.
- **Abfragen & Aktionen** (z. B. `info`, `lora`, `wifistat`) stehen oben als Knöpfe. Selten gebrauchte Debug- und Telemetrie-Formatbefehle liegen in der Gruppe **Debug & Experten**.

- **Schalter** (an/aus), **Zahlenfelder** mit Einheit und Grenzen, **Auswahllisten**, **Textfelder** und **Aktionen**, die
  sofort etwas auslösen. Gefährliche Aktionen wie Neustart oder OTA fragen vorher nach.
- Beim ersten Öffnen mit verbundener Konsole liest WebDesk den Zustand des Nodes einmal selbst aus (`--info`). Mit **Status abrufen**
  liest du ihn jederzeit neu. Wo die Firmware keinen Wert zurückmeldet, zeigt die Karte den zuletzt gesendeten Wert.
- Antwortet der Node mit einer Fehlermeldung, ändert WebDesk den angezeigten Wert nicht und weist darauf hin.

Der Helfer kennt auch die neueren Befehle der Firmware, zum Beispiel:

- **Netzwerk:** `--setnet` (Gateway-Netz *auto*, *inet* oder *hamnet*; ersetzt `--sethamnet` und `--setinet`), `--mtu`,
  `--setudpcall`, `--blockcall` (gesperrte Rufzeichen), `--remotemgmt` und `--rmstrictsecurity` (Fernwartung per LoRa) sowie
  der APRS-IS-Wetterbericht (`--aprswx`, `--aprswxint`, `--aprswxcall`, `--sendaprswx`).
- **System:** `--autoupdate`, `--updchan` und `--update` (Firmware-Update, nur ESP32), `--settz` (Zeitzone), `--id`, `--stor`,
  `--gpiocontrol`, `--charge led` sowie die Anzeige-Befehle des T-Deck (`--bl`, `--bl auto`, `--bl mode`, `--theme`,
  `--chatfont`).
- **Sensoren:** `--uv`, `--wind`, `--windpin`, `--windcal`.

> **Vorsicht:** `--update` mit *install* oder *apply* startet ein Firmware-Update und startet den Node neu – ohne weitere
> Rückfrage. Nicht jeder Node kennt jeden Befehl; manche gibt es nur auf bestimmten Boards (z. B. T-Deck oder ESP32). Ein
> nicht unterstützter Befehl wird mit einer Fehlermeldung des Nodes quittiert.

## Logdateien

WebDesk schreibt tägliche Logdateien in den Ordner `logs` (wie lange sie aufbewahrt werden, stellst du unter
**Einstellungen → System → Logging** ein). Optional gibt es ein Protokoll des UDP-Verkehrs für die Analyse. Unter Linux mit
systemd zeigt `journalctl -u meshcom-webdesk -f` das laufende Log.

Die Logdateien kannst du auch im Browser lesen: **Einstellungen → System → Logging** listet sie mit Größe und Datum auf. Ein
Klick auf den Namen zeigt die letzten Einträge (200 bis 2000 wählbar); Warnungen sind gelb, Fehler rot, ein Stacktrace bleibt
bei seinem Eintrag. Du kannst nach Text oder Stufe filtern (*Warnungen und Fehler*, *Nur Fehler*) oder *Automatisch* anhaken, um
dem laufenden Log zu folgen. Mit **⬇** lädst du die ganze Datei herunter – dein Betriebssystem öffnet sie im Standard-Editor.
So liest du auch das Log eines WebDesk auf einem Server (Docker), ohne dich dort anzumelden. **↗ Eigenes Fenster** öffnet die
gewählte Datei in einem separaten Browserfenster, das ganz dem Log gehört – ideal für einen zweiten Bildschirm, während du in
WebDesk arbeitest.

## Fehlersuche

### Es kommen keine Nachrichten an

Schau auf den **UDP-Indikator** in der Statusleiste und gehe die Liste im Kapitel
[Node verbinden](02-connect-node.md) (Abschnitt „Prüfen, ob es funktioniert“) durch. Die häufigsten Ursachen:

- Ziel-IP am Node falsch oder eine Broadcast-Adresse (ab Firmware 4.40a.10 nicht mehr erlaubt)
- UDP-Port 1799 in der Firewall blockiert
- Die **SSID** im Rufzeichen passt nicht zum Node (Warnung **⚠️ Rufzeichen?**)
- Node und Rechner nicht im selben Netz
- Ein zweites Programm belegt den Port (🔴 *Kein Socket*)
- Direkt nach dem Hochfahren oder Aufwachen hat der Netzwerkadapter eventuell noch keine IP: WebDesk versucht dann alle 5 Sekunden erneut, den Socket zu öffnen, und wird von selbst grün, ein Neustart ist nicht nötig

Der Knopf **🔍 Prüfen** an der Node-Karte nennt konkrete Fehler.

### Ich komme vom Handy nicht auf WebDesk

- Der Rechner und das Handy müssen im **selben Netz** sein, und die Adresse lautet `http://<IP-des-Rechners>:5162`.
- Prüfe, ob eine Firewall den Port **5162** blockiert.
- Bei eingeschaltetem Zugriffsschutz musst du dich anmelden ([Sicherheit](09-security.md)).

### Die App lässt sich nicht installieren, Desktop-Meldungen kommen nicht

Beides braucht eine **sichere Verbindung** (HTTPS oder `localhost`), siehe [Sicherheit](09-security.md). Beim Handy muss
außerdem das Zertifikat vertrauenswürdig installiert sein.

### Ein Telemetrie-Wert kommt nicht beim Node an

Der Node übernimmt Werte nur, wenn er **keine echten Sensoren** hat und die Firmware das unterstützt. WebDesk setzt das
Senden aus, wenn innerhalb von 20 Sekunden kein passendes Echo vom Node kommt. Die Einstellung bleibt aber erhalten.
Mehr dazu in [Automatik](06-automation.md).

### Passwort vergessen

Siehe [Sicherheit](09-security.md) (`--reset-password`).

### Etwas funktioniert nicht und ich weiß nicht warum

1. Öffne den **Monitor** und sieh nach, ob überhaupt Pakete des Nodes ankommen.
2. Schau in die Logdatei (siehe oben).
3. Gib in einer Fehlermeldung die **WebDesk-Version** (Seite **Über**), die **Firmware-Version** des Nodes und deine
   Einstellungen an, wenn du auf GitHub ein Problem meldest.

Weiter mit der [Referenz](11-reference.md).
