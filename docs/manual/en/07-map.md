# Map and range

The **Map** page shows all stations whose position WebDesk knows on an **OpenStreetMap** map. It updates continuously as new
position packets arrive.

## Markers

- Each station is a **dot with its callsign**. The colour shows the signal strength: 🟢 better than −105 dBm, 🟡 better than
  −115 dBm, 🔴 weaker. The SNR counts as well (🟢 above 0 dB, 🟡 above −10 dB); the **worse** of the two values decides.
- **Gateways** appear on the map and in the MH list with a 🌐 symbol and their own colour. WebDesk fetches the list of
  gateways every 15 minutes from the MeshCom dashboards (OE, DL, IT, HB, SP). You switch this on and off and choose the source
  under **Settings → Chat & display → Chat & Monitor** (**Gateway Highlight**, **Gateway Source**).
- Your **own position** appears as a golden diamond ◆.
- A click on a marker opens a **window** with callsign, first name and place (if the QRZ.com integration is on), last
  message, signal strength, battery level, altitude, QTH locator, coordinates (link to OpenStreetMap) and a link to
  **aprs.fi**.
- If the node has sent telemetry, the window also shows temperature (plus 🌡️₂ for a second probe), air pressure and humidity. Values of sensors the node does not have (reported as “0”) are left out.

## Searching and remembering

- The search field 🔍 jumps to a station and opens its window. With several hits a list appears, with none a message.
- On the **first visit** the map zooms to a radius of **50 km** around your station as soon as your position is known. The buttons **📍 100 km**, **📍 50 km** and **📍 25 km** in the map's bar do the same at any time with the radius shown.
- Your browser remembers the map's position and zoom and restores them on your next visit.
- A compact line at the bottom shows the number of stations and your callsign.

## Live view ⚡

With the **⚡ Live** button in the map's bar you see **from where to where** a packet went: as soon as a message, position, telemetry or acknowledgement arrives, its path is highlighted for a few seconds – from the sender over the relays to your node – with a label such as `DL1AAA-1 → * · MSG`, and a dot runs along the line. The colour shows the type: blue message, green position, purple telemetry, gold acknowledgement.

> ℹ️ The dot moves for a **fixed time** and is only a visual aid. WebDesk knows when a packet arrived at your node, not how long it needed on each hop. Only packets that reach **your** node are shown, and only hops whose position is known are drawn.

The button switches the view off again (your browser remembers it). It works only while the map page is open and shows at most 20 paths at a time.

## Range 📶

With the **📶** button in the map's bar you show the **range**:

- The **blue polygon** is the **measured range**. It encloses all stations heard directly (without a relay) and your own
  position.
- The **yellow circle** is the **theoretical free-space range**. It appears once you have entered power, antenna, frequency
  and system margin under **Station / RF Parameters** (see [Automation](06-automation.md)).
- The legend tells the two areas apart. The calculation runs anew each time you toggle the button.

## AI description of a station 🤖

If the AI integration is set up (see [Integrations](08-integrations.md)), each station's window has a 🤖 button. It sends
the station's data (callsign, signal, battery, firmware, path, QRZ data) to the AI and shows a short description right in
the window.

Continue with [Integrations](08-integrations.md).
