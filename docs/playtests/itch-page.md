# Página pública de itch.io

La [demo gratuita de The Awakening of Cthulhu](https://shamanllamagames.itch.io/the-awakening-of-cthulhu)
está abierta sin sesión ni contraseña desde el 24 de noviembre de 2026. La ficha está en inglés.

## Publicación del 30 de diciembre de 2026

- **0.15.1** · commit `71fa529` · Unity 6000.3.25f1 · WebGL gzip · `alignment-13`.
- **Upload jugable** `22255707` · `the-awakening-0.15.1-pilot.zip` · SHA-256 `264af1ce680079eedf6b05d2af395cb194055844965fccdd2a734a09f88b71c6`.
- [Ronda pública de GTC](https://www.gametimecontinuum.gg/playtests/review/projects/6480c996-eeae-4c0f-be57-a7fecf5734fe/rounds/842986f8-9220-47ca-acc6-b9411a9ff462/) · build `7d7fe668-b3f3-480a-8cc5-562d976f9bf7` · adaptador `awakening-8`. Cierra el 13 de enero de 2027 a las 12:00 de Ecuador continental (17:00 UTC). El receptor admite envíos tardíos hasta el 20 de enero a la misma hora.
- La exportación activa la participación opcional solo en la copia de compilación. El repositorio conserva `playtest-config.json` desactivado.
- Para volver a la 0.15.0, marcar `22039438` como jugable, ocultar `22255707` y restaurar el texto de la ficha desde el historial de este archivo. Su ronda está cerrada, así que solo admite envíos tardíos hasta el 6 de enero. Sin GTC, usar `22036415`.
- La 0.12.0 quedó como [preparación histórica](itch-0.12.0.md). Nunca sustituyó a la 0.11.0.

## Verificación

Pasaron 463 pruebas de .NET, la integración de interfaz y las 60 combinaciones de pantalla, escala y controles.
En Chromium local, **Play without sharing** llegó a la guía sin solicitudes a GTC y **Join the playtest & play** intentó
enviar un lote, que se bloqueó.

Desde la URL de itch.io la portada arrancó sin errores y sin solicitudes a GTC. Los seis archivos coincidieron
con la exportación; los tres `.unityweb`, al descomprimir gzip. La única diferencia en `index.html` es el script
`htmlgame.js` que añade itch.io. Con la ronda en pausa, un lote real desde esa URL recibió
`503 collection_paused`. No se probó en un teléfono físico ni se continuó en itch.io una partida guardada en 0.15.0.

## Descripción corta

Build hidden cults, prepare forbidden rites and awaken Cthulhu before the world finds out. Free browser demo.

## Descripción de la página

## Free browser demo · v0.15.1 · 15–30 minutes

Lead a secret cult of Cthulhu from 1908 to 1926. Grow followers across eight world regions, turn them into Influence and Dread, prepare three ritual sites and complete the final rite when the stars align, before the world finds out what you are.

This is a free demo of a strategy game in development by Shaman Llama Games.

**New in 0.15.1** · The archive has been redrawn. An engraved sea chart, brass, paper and lamplight, with plates by Sidney Sime (1865–1941). Every order now tells you what it brings, what it costs and what you lose before you confirm it. Answers to threats and story decisions do the same.

If the final rite halts, each altar says why and what will restore it, and the clock stops the first time so you can react. Text and buttons are easier to use on a phone. The rules are the same as in 0.15.0.

**Save compatibility** · Runs from 0.15.0 continue. If your last run was in 0.11.0 or earlier, start a new one. Your settings carry over.

**How to play:** choose a difficulty and a starting region (the archive seed is optional). Click a region to act there: **Clandestine gathering** recruits followers, **Seed a hidden cell** spreads the cult to a neighbouring region, **Efface the traces** lowers Exposure and **Fund an altar** starts a ritual site. Effacing the traces lowers world awareness only once every 6 months; **Bury the dossier** lowers it more, at a rising price. Open **Talents** (T key) when a seal is unbroken. The three basic responses to threats are **Obstruct** with Influence, **Scatter** (the cell stops recruiting and its site stalls for 8 months) or **Silence** with Dread at the cost of more awareness. Pause with Space or the controls at the top; you can act while paused. Open **Deep** in a region’s file to use the powers your prepared altars unlock. At month 200 the stars align. **Begin the Final Rite** for 100 Dread and hold three sites for 12 months. Every follower earns Influence but raises world awareness; at 100% you lose. Actions that add awareness show it in red under their price. Sites cost Influence every month, and the world hunts them at the end, so keep a reserve.

**Phone:** play sideways in full screen and pick an interface size of 160% or 200% on the start screen (also in the menu). Tap a power to read what it does and why it is unavailable, then use the button below it to perform it. Pinch the map to zoom and drag to move it.

**Optional playtest** · The round runs through January 13, 2027 at 17:00 UTC. When you first select **Begin**, choose **Play without sharing** or **Join the playtest & play**. Both start the game. If you join, GTC Playtest Lab receives your difficulty, world seed, story options shown and which you can afford, choices, resources, progress, session times and any end-of-run comment. GTC uses a random ID for this round and collects no name or email. Detailed records are kept for six months. Keep personal details out of your seed and comments.

Change your choice on this device under **Menu → GTC Playtest Lab**. Stopping clears unsent records from the active save. It does not delete records GTC already received. If you play without sharing, the game sends no playtest data for that run.

**Feedback** · What made you win or lose, and did you see it coming? Leave a comment below or, if you joined the playtest, at the end of your run.

### Earlier updates

**New in 0.15.0** · Oceania needs 75 followers to keep its altar working. Sacrifice 40 out of 110 and the altar stalls. Wait until you have 120 and it keeps going. Open **Rites** to see the result before you commit, or press **G** to compare all eight regions.

When the census clerk comes looking for forty names, another congregation can hand over its own list. That cell takes the risk of exposure. Watch the dispatches for upcoming decisions, including a patron’s offer of steady income and a captain’s offer of passage overseas.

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
