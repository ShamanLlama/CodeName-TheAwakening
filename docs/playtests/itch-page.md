# Página pública de itch.io

La [demo gratuita de The Awakening of Cthulhu](https://shamanllamagames.itch.io/the-awakening-of-cthulhu)
está abierta sin sesión ni contraseña desde el 24 de noviembre de 2026. La ficha está en inglés.

## Publicación del 27 de diciembre de 2026

- **0.15.0** · commit `2a8ec18` · Unity 6000.3.25f1 · WebGL gzip · `alignment-13`.
- **Upload jugable** `22039438` · `the-awakening-0.15.0-pilot.zip` · SHA-256 `03d576cf932bc336056e0243b73823f27c2b4c98da7f9896f314d326965af3fd`.
- [Ronda pública de GTC](https://www.gametimecontinuum.gg/playtests/review/projects/6480c996-eeae-4c0f-be57-a7fecf5734fe/rounds/a2020451-ca62-464a-8e3e-b7b5a848a141/) · build `b188a212-eaa7-4766-9fc4-e62512fa148a` · adaptador `awakening-8`. Abrió el 27 de diciembre a las 12:22 y cierra el 10 de enero de 2027 a las 12:25 de Ecuador continental (17:25 UTC). El receptor admite envíos tardíos hasta el 17 de enero a la misma hora.
- La exportación activa la participación opcional solo en la copia de compilación. El repositorio conserva `playtest-config.json` desactivado. La primera exportación del día, sin GTC, queda oculta como respaldo (`22036415`, `the-awakening-0.15.0-web.zip`, SHA-256 `126fe6150b1345070c4e39dd708502da84e46adf99cd8fa3d848ed42adfe8326`).
- Para volver a la demo sin GTC, pausar la ronda, marcar `22036415` como jugable, ocultar `22039438`, quitar el aviso de participación y verificar **Run game** sin sesión. La 0.11.0 (`21330434`) sigue oculta.
- La 0.12.0 quedó como [preparación histórica](itch-0.12.0.md). Nunca sustituyó a la 0.11.0.

## Verificación

Pasaron 463 pruebas de .NET, 20 de Unity EditMode y las pruebas de almacenamiento de Chromium.
En Chromium local se fundó la primera célula sin compartir y no hubo solicitudes a GTC.
Al aceptar, la exportación generó tres eventos iniciales. Se interceptó el lote y se validó
contra el contrato. El [registro de versiones](versiones.md) detalla la prueba de recepción en producción.

Desde una sesión privada en itch.io, **Run game** abrió
`https://html-classic.itch.zone/html/22039438/index.html`. La portada mostró **v0.15.0**
y reconoció la partida de la primera exportación del día. Al empezar otra, **Play without sharing**
apareció seleccionada por defecto y permitió llegar al mapa. La ronda pública siguió sin partidas.

Los seis archivos respondieron con HTTP 200. Los SHA-256 del icono y el cargador coincidieron
directamente con el ZIP. Los tres archivos `.unityweb` coincidieron al descomprimir gzip.
La única diferencia en `index.html` fue la inclusión de `https://static.itch.io/htmlgame.js`.

## Descripción corta

Build hidden cults, prepare forbidden rites and awaken Cthulhu before the world finds out. Free browser demo.

## Descripción de la página

## Free browser demo · v0.15.0 · 15–30 minutes

Lead a secret cult of Cthulhu from 1908 to 1926. Grow followers across eight world regions, turn them into Influence and Dread, prepare three ritual sites and complete the final rite when the stars align, before the world finds out what you are.

This is a free demo of a strategy game in development by Shaman Llama Games.

**New in 0.15.0** · Oceania needs 75 followers to keep its altar working. Sacrifice 40 out of 110 and the altar stalls. Wait until you have 120 and it keeps going. Open **Rites** to see the result before you commit, or press **G** to compare all eight regions.

When the census clerk comes looking for forty names, another congregation can hand over its own list. That cell takes the risk of exposure. Watch the dispatches for upcoming decisions, including a patron’s offer of steady income and a captain’s offer of passage overseas.

**Save compatibility** · If you played the previous public demo (0.11.0), start a new run. Your settings carry over.

**How to play:** choose a difficulty and a starting region (the archive seed is optional). Click a region to act there: **Clandestine gathering** recruits followers, **Seed a hidden cell** spreads the cult to a neighbouring region, **Efface the traces** lowers Exposure and **Consecrate a ritual site** starts a site. Effacing the traces lowers world awareness only once every 6 months; **Bury the dossier** lowers it more, at a rising price. Open **Talents** (T key) when a seal is unbroken. The three basic responses to threats are **Stifle the inquiry** with Influence, **Disperse the flock** (the cell stops recruiting and its site stalls for 8 months) or **Silence the witnesses** with Dread at the cost of more awareness. Pause with Space or the controls at the top; you can act while paused. Open **Deep** in a region’s file to use the powers your prepared altars unlock. At month 200 the stars align. **Begin the Final Rite** for 100 Dread and hold three sites for 12 months. Every follower earns Influence but raises world awareness; at 100% you lose. Actions that add awareness show it in red under their price. Sites cost Influence every month, and the world hunts them at the end, so keep a reserve.

**Phone:** play sideways in full screen and pick an interface size of 160% or 200% on the start screen (also in the menu). Tap a power to read what it does and why it is unavailable, then use the button below it to perform it. Pinch the map to zoom and drag to move it.

**Optional playtest** · The round runs through January 10, 2027 at 17:25 UTC. When you first select **Begin**, choose **Play without sharing** or **Join the playtest & play**. Both start the game. If you join, GTC Playtest Lab receives your difficulty, world seed, story options shown and which you can afford, choices, resources, progress, session times and any end-of-run comment. GTC uses a random ID for this round and collects no name or email. Detailed records are kept for six months. Keep personal details out of your seed and comments.

Change your choice on this device under **Menu → GTC Playtest Lab**. Stopping clears unsent records from the active save. It does not delete records GTC already received. If you play without sharing, the game sends no playtest data for that run.

**Feedback** · Which congregation gave up its followers, and why did you choose it? Leave a comment below or, if you joined the playtest, at the end of your run.

### Earlier updates

**New in 0.11.0** · Prepare an altar to unlock the first of five powers. Send a dream across the ocean, lead Inspector Vale down a false trail, and decide what to sacrifice in the final rite. Each region now has its own advantage. Your choices in the painter’s story return to haunt you.

**New in 0.9.6:** All game text is rewritten in the voice of a secret archive from 1908–1926. Some actions carry new names (Efface the traces, Stifle the inquiry, Disperse the flock, Silence the witnesses, Bury the dossier), but they do the same things. Gameplay, balance and saves are unchanged.

**New in 0.9.5:** Text fields keep every key you type. Spaces and some letters were lost in the world seed and in the end-of-run comment. Gameplay, balance and saves are unchanged.

**New in 0.9.4:** A clearer screen with less on it at once. The top bar now counts the months left to fund your ritual sites, with a timetable of the rite underneath. Threat clippings fold to one line and open with a click; urgent ones stay open. Region files show only what matters for each action, and first-run goals point at the action to take. Gameplay, balance and saves are unchanged.

**New in 0.9.3:** The threat clippings on the left no longer flicker as the months pass, and their buttons stay steady under the pointer. Gameplay, balance and saves are unchanged.

**New in 0.9.2:** Easier-to-read text. Darker ink on paper and brighter ink on the dark desk, no text smaller than 12 px, unavailable actions marked in italics instead of faded, and region names, follower counts and threat deadlines on paper labels on the map. Gameplay, balance and saves are unchanged.

**New in 0.9.1:** The map region is now named South America. Existing 0.9.0 saves remain compatible; gameplay and balance are unchanged.

**New in 0.9.0:** **Madness** is now a resource. Manifestations and sacrifices raise it in their region; every month it yields Dread and speeds up that region's ritual site, but it draws occultists and, from 50%, the world notices. **Dreams of R'lyeh** spreads it to neighbouring regions and, during the rite, each sacrifice where Madness runs high carries it two months forward. After you obstruct or silence a threat, the region stays quiet for 5 months. Talents cost less, and on Easy sites take 20 months instead of 24. Capstones, the talent tree, burying the record and restoring sites remain. Unfinished runs from versions before 0.9.0 do not continue.

## Mensaje para compartir

> **The Awakening of Cthulhu** is a free browser strategy demo by Lucid Labworks Studio. Lead a hidden cult, prepare forbidden rites and awaken Cthulhu before the world discovers you.
>
> Play in English: https://shamanllamagames.itch.io/the-awakening-of-cthulhu
>
> Allow 15–30 minutes. Joining the GTC playtest is optional. You can play without sharing.
