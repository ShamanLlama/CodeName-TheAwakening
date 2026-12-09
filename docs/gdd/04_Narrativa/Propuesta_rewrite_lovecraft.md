# Inventario de textos del juego y propuesta de rewrite en tono Lovecraft

**Proyecto:** *The Awakening of Cthulhu* (Unity `0.9.4`, `alignment-7`)  
**Alcance:** Todos los textos visibles al jugador en `unity/Assets/Awakening/` (motor, UI, crónica, diálogos, tooltips y avisos).  
**Idioma de los textos del juego:** Inglés (archivo secreto de 1908–1926). Las notas editoriales y técnicas de este documento están en español.

---

## 1. Criterio de voz: Lovecraft real vs. cliché de IA

El juego ya acierta en su marco estético (D09): un escritorio nocturno de **1908–1926** con carta náutica, expedientes, recortes de prensa, telegramas y libro mayor. La reescritura busca alinear la prosa con la voz real de *The Call of Cthulhu* (1926) —los papeles del profesor Angell, el expediente policial del inspector Legrasse, la bitácora de Gustaf Johansen—, no con una parodia barroca.

- **Sí:** prosa de archivo de principios del siglo XX, austera, inquietante y precisa (*queer dreams*, *unwholesome*, *sunken*, *nameless*, *clerks and harbor-masters*, *efface the traces*, *drift out of reckoning*, *the dead priest*).
- **No:** abuso de adjetivos cliché (*eldritch*, *non-Euclidean*, *cyclopean madness beyond mortal comprehension*) ni párrafos largos que rompan la poda de legibilidad de la versión `0.9.4`.
- **Regla de claridad mecánica (D09 + `0.9.4`):** se conservan intactos los nombres de recursos y estados del sistema (`Influence`, `Dread`, `Awareness`, `Exposure`, `Madness`, `Followers`, `Believers`, `Deniers`, `Unaware`, `Ritual sites`) para no oscurecer la estrategia.
- **Límite de espacio:** en chips, badges, botones y cabecera del HUD se mantiene una longitud equivalente a la actual para no romper `layout-check.sh` en escritorio ni en compacto/móvil.
- **Honestidad editorial:** varias líneas actuales del juego ya tienen excelente tono lovecraftiano (por ejemplo, *"The stars will pass without you"* o *"The world has not yet heard your name."*). Cuando una línea ya funciona, se señala explícitamente y se ofrece una variante solo si suma matiz.

---

## 2. Advertencia técnica: textos acoplados por coincidencia exacta en código

Antes de aplicar cualquier cambio de la sección de motor/crónica/bloqueos, hay que actualizar los sitios donde el código busca subcadenas literales en inglés:

| Dependencia | Archivo y método | Cadenas exactas que compara |
| --- | --- | --- |
| Clasificación de toasts, colores y SFX | `UI/GameController.cs` → `Classify()` | Prefijos de `GameData.ThreatNames`, `GameData.OpportunityNames`, `" loses "`, `" followers to "`, `" passes in "`, `"is prepared"`, `"lies dormant"`, `"The world senses the coming alignment"`, `"The stars align"`, `"The final rite begins"`, `"The Great Procession begins"`, `"The world forgets:"`, `"Three surviving"`, `"The world knows"`, `"The alignment has passed"`, `"The cult lets the stars pass"` |
| Detección de inicio del rito y hecho fechado | `UI/Text/Notes.cs` → `IsRiteStartLog()`, `DatedFact()` | `"The final rite begins."`, `"The Great Procession begins:"`, `"Silence the witnesses · "`, `"Prepare a ritual site · "`, `"Ritual support is interrupted."`, `"The cell and any ritual site are destroyed."`, `"lies dormant"`, `"Ritual loses "` |
| Aviso de rito detenido en previews | `UI/Text/Notes.cs` → `RiskHaltsRite()`, `SplitRiteHaltRisk()` | `"The final rite halts"` |
| Abreviatura de bloqueos | `UI/Text/Notes.cs` → `ShortReason()`, `ThreatOptionReason()` y `RegionPanel.cs` → `Shortfall()` | `"Available in "`, `"Need ... Influence."`, `"Need ... Dread."`, `"Need ... local followers."`, `"The flock is scattered for "`, `"Maintain at least"`, más la tabla de 20 subcadenas en `Notes.ShortReason` |
| Estado visual de nodos del árbol | `UI/Screens/Dialogs.cs` → `BuildTalentNode()` | `reason.StartsWith("Need ")`, `"The next seal"`, `"Every seal"` |
| Título de derrota por awareness | `UI/Screens/Dialogs.cs` → `End()` | `ResultReason.StartsWith("The world knows")` |
| Pluralización de pronóstico | `UI/Text/Format.cs` → `ForecastCopy()` | Regex `(\d+)( more ritual | )site\(s\)` |
| Pruebas y trazas golden | `core-tests/Tests/` y `core-tests/golden/` | Los mensajes del motor (`Core/Rules/`) forman parte del `Log` serializado; cambiar textos en `Core/Rules/` exigirá revisar pruebas/goldens. Cambiar solo `UI/` no altera el motor. |

---

## 3. Portada, dificultad y orientación móvil

**Fuentes:** `UI/Screens/StartScreen.cs`, `Core/Rules/GameData.cs` (`Difficulties`), `UI/GameController.cs` (`ShowRotateHint`).

| Clave / Lugar | Texto actual | Propuesta Lovecraft | Nota |
| --- | --- | --- | --- |
| Frontispiece eyebrow | `BEING A CHRONICLE OF THE YEARS 1908 – 1926` | `BEING A SECRET CHRONICLE OF THE YEARS 1908 – 1926` *(o mantener actual)* | Ya tiene excelente voz de frontispicio 1920s. |
| Título | `The Awakening` / `of Cthulhu` | *(Mantener)* | Título del juego. |
| Tagline | `Build the cult. Feed the rite. Wake the god.` | `Bind the cult. Feed the rite. Wake the sleeper.` | Mismo ritmo de 9 palabras, más ominoso. |
| Subtítulo numérico | `{200} months to prepare  ·  3 ritual sites  ·  1 sleeping god` | `{200} months till alignment  ·  3 unhallowed sites  ·  1 dreaming god` | Reemplaza "sleeping" por "dreaming" (más canónico). |
| Sesión activa | `Run in progress` | `Chronicle in progress` | En sintonía con el archivo. |
| Botón continuar | `Continue` | `Resume the Chronicle` *(o `Continue`)* | Si el botón es estrecho, dejar `Continue`. |
| Nueva partida | `New awakening` | *(Mantener)* | Ya es claro y temático. |
| Dificultades | `Easy` / `Normal` / `Hard` | *(Mantener nombres)* | Claridad de UI ante todo. |
| Subtítulo `easy` | `FASTER GROWTH · LIGHTER PRESSURE` | `SWIFTER CONVERTS · SLOWER SCRUTINY` | Mantiene brevedad y tono de época. |
| Subtítulo `normal` | `STANDARD GROWTH AND PRESSURE` | `MEASURED GROWTH · WATCHFUL WORLD` | — |
| Subtítulo `hard` | `SLOWER GROWTH · HEAVIER PRESSURE` | `SKEPTICAL WORLD · RELENTLESS HUNTERS` | — |
| Regla de dificultad (`GameData.Difficulty`) | `Sites prepare in {4} months. {0} talent seals; talents cost {5} Influence, {6} more for each one taken. An ignored occult society costs a site {1} months. Each burial costs {2} Influence more. Concealment's world effect rests {3} months.` | `Sites consecrate in {4} months. {0} seals open; each talent costs {5} Influence, rising by {6} per choice. An answered-by-none occult lodge strips {1} months from a site. Each buried dossier costs {2} Influence more. Effacing world awareness rests {3} months.` | Versión más limpia sin enredar: *"Sites consecrate in {4} months. {0} seals open; talents begin at {5} Influence (+{6} each). Unchecked occultists strip {1} months from a site. Each buried dossier adds {2} Influence. World concealment rests {3} months."* |
| Campo semilla | `World seed (optional)` | `World cipher / seed (optional)` *(o `Archive seed (optional)`)* | — |
| Botón iniciar | `Begin` | `Begin the Chronicle` *(o `Begin`)* | — |
| Aviso sobreescritura | `Beginning anew replaces the run in progress.` | `Opening a new chronicle seals away the one in progress.` | — |
| Último resultado | `Last run: {awakened/failed} in {Date} · seed {seed}` | `Prior chronicle: {awakened / silenced} in {Date} · seed {seed}` | — |
| Giro móvil (título) | `Turn your phone sideways` | `Turn the chart sideways` | — |
| Giro móvil (subtítulo) | `The chart needs the long side of the screen.` | `The survey chart demands the wider span of your glass.` *(o mantener actual)* | En móvil conviene máxima claridad. |

---

## 4. Mapa, regiones y colocación inicial

**Fuentes:** `Core/Rules/GameData.cs` (`Regions`), `UI/Text/Notes.cs` (`ShortRegions`), `UI/Map/WorldMap.cs`, `UI/Screens/GameScreen.cs` (`_prompt`).

| Clave / Lugar | Texto actual | Propuesta Lovecraft | Nota |
| --- | --- | --- | --- |
| Nombres de regiones | `North America`, `South America`, `Europe`, `Africa`, `West Asia`, `South Asia`, `East Asia`, `Oceania` | *(Mantener)* | Geografía de carta náutica real; no conviene cambiarla. |
| Mapa: R'lyeh | `R'lyeh` / `47°9′S 126°43′W` | *(Mantener)* | Coordenadas canónicas exactas de Johansen. |
| Etiqueta Madness en mapa | `MAD {n}%` | *(Mantener)* | Crítico para espacio en mapa. |
| Prompt inicial (título) | `Choose where the dream takes root` | `Choose where the dream first takes root` | Muy buena ya; cambio mínimo. |
| Prompt inicial (subtítulo) | `Pick a region on the map · populous regions recruit well; small regions hold sites cheaply` | `Mark a shore upon the chart · populous lands yield swift converts; smaller realms sustain a site with fewer souls` | Preserva la enseñanza estratégica exacta de `0.6.0`. |
| Botón reset vista | `Whole world` / tooltip `Show the whole chart  (R)` | `Full chart` / `Restore the whole chart  (R)` | — |
| Botón colocar (`RegionPanel.FillProfile`) | `Begin Here` | `Plant the First Cell` *(o `Begin Here`)* | — |
| Vecinos (`FillProfile`) | `Spreads to {borders}.` | `Whispers carry to {borders}.` | — |

---

## 5. HUD superior, libro mayor, pronóstico y franja del rito

**Fuentes:** `UI/Screens/GameScreen.cs`, `UI/Text/Notes.cs`, `Core/Rules/Forecast.cs`, `Core/Rules/Derived.cs`.

### 5.1 Barra superior y libro mayor (Ledger)

| Clave / Lugar | Texto actual | Propuesta Lovecraft | Nota |
| --- | --- | --- | --- |
| Reloj: `placing` | `FUND 3 RITUAL SITES · {m} MONTHS` | `CONSECRATE 3 SITES · {m} MONTHS` *(o mantener `FUND`)* | `FUND` es muy claro con el verbo económico; evaluar. |
| Reloj: faltan sitios | `FUND {N} MORE SITES · {M} MONTHS LEFT` | `RAISE {N} MORE SITES · {M} MONTHS LEFT` | Breve y más ritual que *fund*. |
| Reloj: tarde para sitios | `FUND {N} MORE SITES · LATE, NEEDS ACCELERATION` | `RAISE {N} MORE SITES · LATE, HASTEN BY OMEN` | — |
| Reloj: hacia alineación | `{M} MONTHS TO THE ALIGNMENT` | `{M} MONTHS TILL THE STARS ALIGN` | Misma longitud, mucho más evocador. |
| Reloj: alineación abierta | `THE STARS ARE RIGHT · {M} MONTHS LEFT` | *(Mantener)* | Cita directa de Lovecraft; perfecta. |
| Reloj: rito no cabe | `THE RITE NO LONGER FITS` | `THE ALIGNMENT SLIPS BEYOND REACH` *(compacto: `TOO LATE FOR THE RITE`)* | — |
| Reloj: ganado / perdido | `CTHULHU AWAKENS` / `THE RUN HAS ENDED` | `CTHULHU AWAKENS` / `THE ARCHIVE CLOSES` | — |
| Tooltip reloj | `The alignment opens in {Date} and closes in {Date}. Every site takes {Months} to prepare, so they must be funded first.` | `The stars align from {Date} to {Date}. Each unhallowed site requires {Months} of preparation and must be consecrated beforehand.` | — |
| Tooltip `Influence` | `Earned each month by your followers[, minus X for site upkeep].\nSpent on every cult action. Keep a reserve for the alignment.` | `Tribute gathered each month by your faithful[, less X for site upkeep].\nSpent on every worldly design. Keep a reserve for when the stars align.` | — |
| Tooltip `Dread` | `Power for the rites. Gained by sacrifice, regional Madness (Madness/20/month), and omens.\nSites cost 60, 100 and 160. The final rite costs 100.` | `The dark currency of the rites, distilled from sacrifice, regional Madness (Madness/20/month), and omens.\nSites demand 60, 100, and 160 Dread. The final rite demands 100.` | — |
| Tooltip `Followers` | `Living members of the cult, in every region.` | `Living devotees sworn to the dreamer across every realm.` | — |
| Tooltip `Awareness` | `How much of the world knows. It climbs with the share of humanity that follows you, with public worship and with ritual sites.\nIt slows income and recruitment. At 100% the run is lost.` | `How far waking humanity suspects the truth. It rises with your share of mankind, with open worship, and with consecrated sites.\nIt chokes tribute and recruitment. At 100% the network is hunted to extinction.` | — |
| Ticker inicial | `The world sleeps. Choose where the dream begins.` | `The waking world sleeps untroubled. Choose where the dream first stirs.` | — |
| Botón `Final Rite` (no listo) | `Final Rite · not ready` | `Final Rite · unready` | — |
| Botón `Final Rite` (listo) | `Begin the Final Rite` / `Begin Procession · {m} mo` | `Begin the Final Rite` / `Lead the Procession · {m} mo` | — |
| Tooltip `RiteTimeline` | `Ritual timetable. Green: months left to fund the missing sites. Amber: sites still preparing. Violet: the alignment, when the final rite can run.` | `The celestial timetable. Verdigris: months left to raise the missing sites. Amber: sites under consecration. Violet: the alignment, when the deep may be unsealed.` | Usa *verdigris*, que coincide con la paleta real del juego. |

### 5.2 Franja del margen del rito y pronóstico (`Notes.cs` + `Forecast.cs`)

| Clave / Lugar | Texto actual | Propuesta Lovecraft | Nota |
| --- | --- | --- | --- |
| `RiteDoomedHeadline` | `The stars will pass without you` | *(Mantener)* | Excelente tal cual. |
| `ForecastHeadline`: upkeep | `Upkeep exceeds income` | `The altars drain the coffers` *(o `Upkeep exceeds tribute`)* | — |
| `ForecastHeadline`: aceleración | `Rite needs acceleration` | `The rites must be hastened` | — |
| `ForecastHeadline`: sitio caído | `{n} site(s) stopped counting` | `{n} altar(s) fell silent` *(o `{n} site(s) no longer hold`)* | — |
| `ForecastHeadline`: margen corto | `Tight rite margin · {m}` | `Narrow reckoning · {m} left` | — |
| `ForecastHeadline`: muy tarde | `Too late for new sites without help` | `Too late for fresh altars without an omen` | — |
| `RiteDoomedCause` (pasado el corte) | `Only {left} remain before {Date}; the final rite needs {m} months and can no longer finish.` | `Only {left} remain before {Date}; the final rite demands {m} months and can no longer be completed before the stars part.` | — |
| `RiteDoomedCause` (faltan sitios) | `Only {n} of 3 ritual sites are funded; a new site cannot be prepared before the {Date} cutoff.` | `Only {n} of 3 sites stand consecrated; no fresh altar can be readied before the {Date} reckoning.` | — |
| `RiteDoomedCause` (tercer sitio disperso) | `The flock in {Region} is scattered; the third site misses the {Date} cutoff by {late}.` | `The flock in {Region} lies scattered in hiding; the third altar misses the {Date} reckoning by {late}.` | — |
| `RiteDoomedCause` (tercer sitio lento) | `The third site needs {m} more preparation, missing the {Date} cutoff by {late} with no acceleration left.` | `The third altar requires {m} more consecration, missing the {Date} reckoning by {late} with no omen left to hasten it.` | — |
| `RiteHaltedText` (fallback) | `RITE HALTED — restore three supported sites to resume.` | `RITE HALTED — sustain three prepared sites to resume the chant.` | — |
| `RiteBlockerReason` | `scattered` / `unsupported` / `dormant (unpaid upkeep)` / `destroyed` / `unprepared` | `dispersed` / `lacks faithful` / `dormant (unpaid tribute)` / `razed` / `unconsecrated` | Opcional: mantener cortas para chips compactos. |
| `SiteLabel` (`Derived.cs`) | `No ritual site` / `Dormant · upkeep unpaid` / `Stalled · the flock is scattered` / `Interrupted · needs {N} followers` / `Ritual prepared` / `Preparing · {p}/{m} months` | `No consecrated site` / `Dormant · tribute unpaid` / `Stalled · flock dispersed` / `Broken · needs {N} followers` / `Altar consecrated` / `Consecrating · {p}/{m} months` | — |
| `UnfundedSiteDetail` | `Site {n} of 3 is unfunded. Small regions need fewer followers; {when}.` | `Altar {n} of 3 stands unconsecrated. Smaller realms demand fewer faithful; raise it {when}.` | — |
| `Forecast.Ritual` (caza activa) | `The world hunts ritual sites; keep Influence and Dread to answer it.` | `Waking eyes now scour the earth for your altars; keep Influence and Dread close at hand.` | — |
| `Forecast.Ritual` (aviso previo) | `Threats against ritual sites intensify in {m} months.` | `In {m} months the world's hunters will close upon your ritual sites.` | — |
| `Forecast.Timetable` (tarde) | `Preparation is too late: these sites need {0} months, then the final rite needs {2}. Accelerate preparation or the window closes {1} months too soon.` | `The reckoning turns against you: these sites require {0} months, and the final rite {2}. Hasten them by Madness, eclipse, or an unmasked servant, or the stars part {1} months too soon.` | — |

---

## 6. Acciones del expediente regional (CULT, RITES, OMENS)

**Fuentes:** `Core/Rules/GameData.cs` (`Actions`), `Core/Rules/GameEngine.cs` (`PreviewAction`), `UI/Screens/RegionPanel.cs`, `UI/Text/Notes.cs` (`TabDescriptions`).

### 6.1 Pestañas del expediente

| Pestaña | Tooltip actual | Propuesta Lovecraft |
| --- | --- | --- |
| `CULT` | `Grow cells, conceal or bury evidence, and answer threats.` | `Expand hidden cells, efface the paper trail, and answer encroaching threats.` |
| `RITES` | `Sacrifice for Dread, manifestations for Madness, and ritual sites.` | `Feed the altars for Dread, rend sanity with manifestations, and consecrate ritual sites.` |
| `OMENS` | `Passing nightmares, eclipses, and prominent figures.` | `Fleeting plagues of dreams, black eclipses, and mortals of note.` |

### 6.2 Las 16 acciones (Nombre + Descripción + Effect / Risk)

> **Nota sobre nombres de acción:** los nombres de `Actions` aparecen en la fila del expediente y en la Crónica (`Action.Name + " · " + Region`). Se propone elevar la dicción sin perder el verbo mecánico inmediato.

| ID | Nombre actual → Propuesta | Descripción actual | Propuesta Lovecraft (Descripción + notas de `PreviewAction`) |
| --- | --- | --- | --- |
| `recruit` | `Secret gathering` → **`Clandestine gathering`** *(o mantener `Secret gathering`)* | `Recruit up to 35 unaware people or believers.` | `Draw up to 35 of the unaware or the credulous into the nocturnal fold.` |
| `expand` | `Establish a cell` → **`Seed a hidden cell`** *(o mantener)* | `Send the dream to an adjacent region. Rebuild anywhere if all cells are lost.` | `Carry the dream into a bordering realm. Should every cell perish, begin anew on any shore.` |
| `sacrifice` | `Sacrifice followers` → *(Mantener nombre; muy claro)* | `Consume 40 followers for 25 Dread and +10 Madness here. Their future income is lost.` | `Give 40 devotees to the altar for 25 Dread and +10 Madness here. Their monthly tribute ceases forever.`<br>*Risk (si detiene rito):* `The final rite halts until this altar again commands {N} followers.` *(respetar subcadena `"The final rite halts"`)*<br>*Risk (Dreams sin avance):* `The dream cannot carry: three supported altars must endure past the knife.` |
| `reveal` | `Begin public worship` → **`Preach in the open`** *(o mantener)* | `Double ongoing recruitment. Invite scrutiny and backlash. The world notices the first time.` | `Double monthly recruitment, yet invite scrutiny and civic revulsion. The waking world takes note the first time.`<br>*Risk:* `+18 Exposure[, +X world awareness]; six months of frightened recoil before open growth peaks.` |
| `hide` | `Return underground` → **`Retreat into shadow`** | `End public recruitment. Existing evidence and rituals remain visible.` | `Withdraw from the streets. Yet paper trails and consecrated altars do not vanish with the chant.` |
| `conceal` | `Conceal the evidence` → **`Efface the traces`** *(o mantener `Conceal the evidence`)* | `Remove up to 25 Exposure. Once every {0} months ({1} on Hard) it also removes 3 world awareness, adding half the world awareness to the 20 Influence cost.` | `Strip away up to 25 Exposure. Once every {0} months ({1} on Hard) it also dims 3 world awareness, adding half that awareness to the 20 Influence cost.`<br>*Risk:* `The world-wide veil then rests for {0} months across every realm.` |
| `manifest` | `Impossible manifestation` → **`Impossible manifestation`** *(ya es genial)* | `Turn deniers and unaware people into believers and leave +20 Madness. Belief also fuels resistance.` | `Shatter disbelief in deniers and the unaware alike, leaving +20 Madness. Yet terrified witness breeds resistance as readily as faith.`<br>*Risk:* `+15 Exposure and +X awareness. Shaken believers may steel the resistance. Madness draws occultists.` |
| `prepare` | `Prepare a ritual site` → **`Consecrate a ritual site`** | `Commit Dread and 40 Influence, then pay 1 Influence/month and keep local support for {0} months ({1} on Easy). Each further site costs more.` | `Commit Dread and 40 Influence, sustain 1 Influence/month in tribute, and hold local support for {0} months ({1} on Easy). Each further altar demands a steeper toll.`<br>*Risk:* `Upkeep 1 Influence/month while consecrated; missed tribute leaves the altar dormant. The site stays exposed even in shadow, and occultists take the scent.` |
| `counter` | `Obstruct the investigation` → **`Stifle the inquiry`** | `Burn your local connections to neutralize this region's threat. They take 12 months to rebuild.` | `Spend your local patrons and bribed clerks to choke this region's threat. Those ties take 12 months to mend.`<br>*Risk:* `No further obstruction here for 12 months. The hunters stay blind here for 5 months.` |
| `scatter` | `Scatter the flock` → **`Disperse the flock`** | `The cell goes to ground and the threat finds nobody. For 8 months it neither recruits nor earns, and cannot carry a ritual site.` | `The faithful melt into cellars and back lanes; the hunters find only dust. For 8 months the cell neither recruits nor earns, and cannot sustain an altar.`<br>*Effect:* `The hunters find empty rooms. −X Exposure.` |
| `silence` | `Silence the witnesses` → *(Mantener nombre)* | `Spend Dread to end this region's threat. The disappearances are noticed.` | `Spend Dread to end this threat before dawn. Empty beds and hushed harbors never go unremarked.`<br>*Effect:* `The threat dies tonight. No fresh inquiry rises here for 5 months.`<br>*Risk:* `+X world awareness, +14 Exposure. Whispered disappearances draw waking eyes.` |
| `exploit` | `Exploit the omen` → **`Seize the omen`** | `Claim a shared nightmare's Dread or accelerate a ritual during an eclipse.` | `Distill Dread from a plague of shared dreams, or hasten an altar beneath a lightless eclipse.`<br>*Effect:* `+30 Dread once, up to the cap.` / `+8 months of site consecration once.` |
| `convert` | `Convert a prominent figure` → **`Claim a person of note`** | `A hidden celebrity earns Influence; a politician slows investigations.` | `Bind a celebrated artist for monthly Influence, or a quiet minister to delay approaching inquiries.` |
| `reveal_figure` | `Reveal their allegiance` → **`Unmask their allegiance`** | `Recruit up to 60 people and advance the local site by 8 months once. Ends the secret benefit.` | `Draw up to 60 souls into the fold and drive the local altar 8 months forward in one stroke. Their quiet service ends.`<br>*Risk:* `+25 Exposure, +8 awareness; 12 months of public scandal slow recruitment. Secret benefits end.` |
| `bury` | `Bury the record` → **`Bury the dossier`** | `Editors, coroners and archivists lose the file. Remove {0} world awareness for {1} Influence, more for every earlier burial. The bribes leave traces here: +{2} Exposure.` | `Editors, coroners, and museum archivists mislay the papers. Erase {0} world awareness for {1} Influence, dearer with every dossier buried. Bribed ink leaves stains here: +{2} Exposure.` |
| `restore` | `Restore the site` → **`Mend the defaced altar`** *(o `Restore the site`)* | `Redraw what the occultists defaced. Recover half the preparation months they took, rounded up, at {0} Influence a month. +{1} Exposure.` | `Carve anew the sigils the occultists scarred. Recover half the stolen months, rounded up, at {0} Influence each. +{1} Exposure.` |

### 6.3 Cabecera, estados, estadísticas, Mysticism, Madness y tarjetas del expediente (`RegionPanel.cs`, `Derived.cs`, `GameEngine.cs`)

| Elemento | Texto actual | Propuesta Lovecraft |
| --- | --- | --- |
| Etiqueta expediente | `CASE FILE No. {N}` | `DOSSIER No. {N}` *(o mantener `CASE FILE No. {N}`)* |
| Estados de célula | `NO CULT PRESENCE` / `HIDDEN CELL` / `PUBLIC CONGREGATION` / `SCATTERED · {N} MO` / `BACKLASH {N} MO` | `UNTOUCHED REALM` / `CLANDESTINE CELL` / `OPEN CONGREGATION` / `DISPERSED · {N} MO` / `SCANDAL {N} MO` *(o mantener `HIDDEN CELL` por brevedad)* |
| Respiro (`_grace`) | `Quiet for {Months}` / tooltip `After obstructing or silencing a threat, no new threats roll in this region while the grace lasts.` | `Hushed for {Months}` / `Having stifled or silenced a threat here, waking hunters pass this realm over while the hush endures.` |
| Nota sin célula | `No cell here. Other actions open once a cell is established.` / `No cell here. Establish one from the Cult tab first.` | `No faithful gather here yet. Seed a cell first to unlock further designs.` / `No faithful gather here yet. Seed a cell from the Cult tab first.` |
| Stats: `Followers` tooltip | `Cult members here. They earn {rate} Influence a month.` | `Sworn devotees in this realm. They yield {rate} Influence each month.` |
| Stats: `Exposure` tooltip | `Evidence of the cult here. Raises threat severity. Public worship keeps it above 20%, a ritual site above 40%.` | `Rumors, clippings, and physical traces here. Deepens threat severity. Open worship holds it above 20%, a ritual site above 40%.` |
| Stats: `Site needs` tooltip | `Followers a ritual site here must keep: a quarter of the region's people.` | `Devotees required to sustain an altar here: a quarter of the realm's souls.` |
| Barra de población | `People · followers in green` / tooltip `...Unaware and believers can be recruited; deniers need a manifestation first.` | `Souls · faithful in verdigris` / `...The unaware and credulous may be recruited; hardened deniers must first be broken by a manifestation.` |
| `MysticismShort` | `Mystical · manifestations here convert more and draw less notice` / `Skeptical · ...` / `Wavering · ...` | `Superstitious · manifestations turn more minds here and stir less alarm` / `Skeptical · manifestations turn fewer minds here and draw sharp scrutiny` / `Wavering · manifestations take hold as usual` |
| `MysticismNote` (`Derived.cs`) | `{Label}: a manifestation here draws {1} world awareness[, not 6,] and turns up to {3} deniers and {4} unaware into believers.` | `{Label}: an unnatural manifestation here stirs {1} world awareness[, not 6,] and breaks up to {3} deniers and {4} unaware into belief.` |
| `Profile` hints (`Skepticism` / `Institutions` / `Mysticism`) | `Share of people who deny the dream outright.` / `How hard the authorities push back.` / `Openness to the impossible.` | `Share of mortals who dismiss the dreams as mere fever.` / `How fiercely constables, press, and scholars close ranks.` / `How thin the veil hangs over local minds.` |
| `MadnessText` (`GameEngine.cs`) | `+{n} Dread/month · [site prepares {p}% faster · ]draws occultists[ · +0.05 world awareness/month]` | `+{n} Dread/month · [altar hastens +{p}% · ]draws occultists[ · +0.05 world awareness/month]` |
| Tarjeta de sitio (acelerado) | `Quickened by Madness (+{haste}% preparation speed).` | `Fevered by Madness (+{haste}% consecration speed).` |
| Tarjeta de sitio (estados) | `Dormant. Upkeep of 1 Influence a month is unpaid; it does not count for the rite.` / `Stalled. The flock is scattered for {n} more months.` / `Stalled. Needs {N} followers here.` / `Ready for the final rite.` | `Dormant. Monthly tribute of 1 Influence went unpaid; the altar lies silent.` / `Stalled. The faithful remain dispersed for {n} more months.` / `Stalled. The altar demands {N} living followers here.` / `Consecrated and waiting for the stars.` |
| Tarjeta de figura | `Secret celebrity` / `Public celebrity` / `+0.6 Influence each month.`<br>`Secret politician` / `Public politician` / `New threats here arrive 2 months later.` | `Hidden artist` / `Unmasked artist` / `+0.6 Influence each month from salons and patronage.`<br>`Hidden minister` / `Unmasked minister` / `Approaching inquiries are delayed by 2 months.` |
| Sitio recuperable | `{N} lost to occultists; {M} can be restored.` | `{N} scarred away by occultists; {M} may yet be restored.` |

---

## 7. Amenazas y Presagios

**Fuentes:** `Core/Rules/GameData.cs` (`ThreatNames`, `OpportunityNames`), `UI/Screens/GameScreen.cs` (`KindName`), `UI/Text/Notes.cs` (`ThreatTag`, `ThreatCorneredLabel`, `ResponseStamp`, `ResponseNote`, `ThreatEffects`), `Core/Rules/Threats.cs`.

| Clave | Texto actual | Propuesta Lovecraft | Nota |
| --- | --- | --- | --- |
| `ThreatNames["investigation"]` | `Investigators follow the dream` | `Inquirers trace the queer dreams` | Acoplado en `GameController.Classify()`. |
| `ThreatNames["raid"]` | `Authorities prepare a raid` | `Constables prepare a nocturnal raid` | Acoplado en `GameController.Classify()`. |
| `ThreatNames["occult"]` | `An occult society targets the rite` | `A rival lodge hunts the ritual site` *(o `Antiquarian hunters move against the rite`)* | Acoplado en `GameController.Classify()`. |
| `KindName` (recorte izq.) | `Investigation` / `Police Raid` / `Occult Hunters` | `Inquiry` / `Nocturnal Raid` / `Occult Lodge` *(o mantener `Occult Hunters`)* | Corto y de prensa 1920s. |
| `ThreatTag` (mapa) | `INQUIRY` / `RAID` / `HUNTERS` | *(Mantener)* | Ya es óptimo en mapa. |
| `OpportunityNames["nightmare"]` | `A shared nightmare` | `A plague of sunken dreams` | Acoplado en `GameController.Classify()`. |
| `OpportunityNames["eclipse"]` | `A lightless eclipse` | `A sickly, lightless eclipse` *(o mantener actual)* | Ya suena muy bien. |
| `OpportunityNames["celebrity"]` | `A celebrated artist seeks the truth` | `A fevered artist dreams of sunken stone` | Guiño directo a Henry Anthony Wilcox (*The Call of Cthulhu*). |
| `OpportunityNames["politician"]` | `A minister studies forbidden texts` | `A minister pores over forbidden folios` | — |
| `ThreatCorneredLabel` | `CORNERED · ONLY SCATTER OR ENDURE` / `CORNERED · NO ANSWER READY` | `HEMMED IN · DISPERSE OR ENDURE` / `HEMMED IN · NO RECOURSE` *(o mantener `CORNERED`)* | `CORNERED` se lee en 0.2 s; puede mantenerse. |
| `ThreatEffects` | `Kills {N} followers` / `Destroys the cell[ and its site]` / `Site loses {N} months` / `Site stops counting for the rite` | `Claims {N} faithful` / `Razes the cell[ and its altar]` / `Scars {N} months from the site` / `Breaks the site's hold on the rite` | — |
| `Threats.Describe` | `Lose {N} followers · income −{x} Influence/month · ritual −{m} preparation months · cell and ritual site destroyed · site cannot support the final rite · Exposure +{e}.` | `Lose {N} faithful · tribute −{x} Influence/month · altar loses {m} months · cell and site razed · altar silenced for the final rite · Exposure +{e}.` | — |

---

## 8. Árbol de talentos y remates (Capstones)

**Fuentes:** `Core/Rules/GameData.cs` (`Branches`, `Talents`), `UI/Text/Notes.cs` (`TalentEffect`), `UI/Screens/Dialogs.cs` (`Talents`, `CapstoneFacts`, `InvokeConfirm`), `Core/Rules/GameEngine.cs` (`TalentYieldText`, `TalentReason`, `InvokeReason`, `InvokeRisk`).

> Esta es la zona donde el tono lovecraftiano más recompensa al jugador: el árbol ya usa la metáfora de **sellos que se rompen** (`seals`), ramas filosóficas del culto y tres remates muy distintos.

### 8.1 Ramas

| ID | Nombre | Descripción actual | Propuesta Lovecraft |
| --- | --- | --- | --- |
| `congregation` | `Congregation` | `Grow, and worship where the world can see.` | `Multiply in the open streets, and let the waking cities hear the chant.` |
| `hidden_hand` | `Hidden hand` | `Stay unseen, and bend the inquiry that hunts you.` | `Keep to locked parlors, and rot every inquiry from within.` |
| `harbinger` | `Harbinger` | `Terror, Dread and the knife.` | `Madness, Dread, and the sacrificial blade.` |

### 8.2 Los 12 talentos (descripción completa del tooltip + línea corta en tarjeta)

| ID | Nombre | Descripción actual (`GameData.Talents`) | Propuesta Lovecraft (tooltip completo) | Propuesta línea corta (`Notes.TalentEffect`) |
| --- | --- | --- | --- | --- |
| `swelling_flock` | `Swelling flock` | `The whisper passes from hearth to hearth. Automatic recruitment +25%.` | `The whisper passes from tenement to harbor, from sleeper to sleeper. Automatic recruitment +25%.` | `Automatic recruitment +25%.` *(mantener precisión)* |
| `open_worship` | `Open worship` | `Let them sing in the streets: one more creed among many. Public cells recruit ×3 instead of ×2, world awareness no longer slows them, and the world stops counting their followers: they add nothing to world awareness month by month.` | `Let them chant in the thoroughfares — merely one queer sect among a hundred. Public cells recruit ×3 instead of ×2, world awareness no longer slows them, and waking eyes cease to count their numbers toward monthly awareness.` | `Open cells recruit faster and no longer stir monthly world awareness.` |
| `martyrs` | `Martyrs` | `Every believer the hunters take goes gladly into the dark. Followers lost to a threat yield 1 Dread for every 10.` | `Every devotee the constables drag away goes smiling into the black. Followers lost to a threat yield 1 Dread for every 10.` | `Faithful lost to threats feed Dread (1 per 10).` |
| `great_procession` | `The Great Procession` | `Let the whole world watch them walk. If 5 or more regions worship in public when the final rite begins, it needs 8 months, not 12. While it lasts, each public region adds +1.5 world awareness a month, and no procession turns back underground.` | `Let the whole waking earth watch them march. If 5 or more regions worship in the open when the final rite begins, it requires 8 months, not 12. While it endures, each open realm adds +1.5 world awareness a month, and no procession retreats into shadow.` | `With 5+ open realms, the final rite needs only 8 months.` |
| `quiet_friends` | `Quiet friends` | `Clerks and constables owe you favours. Threats arrive 2 months later; obstructing them costs a third less.` | `Magistrates, clerks, and harbor-masters owe favours they dare not name. Threats arrive 2 months later; stifling them costs a third less.` | `Threats arrive 2 months later; stifling them costs less.` |
| `sleeper_cells` | `Sleeper cells` | `The flock knows how to vanish and how to return. A scattered cell gathers again after 4 months, not 8.` | `The faithful know the cellars and the silent signs that call them back. A dispersed cell gathers anew after 4 months, not 8.` | `Dispersed cells reassemble after 4 months.` |
| `contingency` | `Contingency` | `Copies of every rite are kept elsewhere. Restoring a site recovers every lost month, not half, and leaves no new trace.` | `Rubbings and ciphered notebooks of every rite lie locked in distant vaults. Mending a site recovers every stolen month, not half, and leaves no fresh trace.` | `Mending a site recovers every lost month without trace.` |
| `world_forgets` | `The world forgets` | `Invoke once per run. Files burn, witnesses doubt their own eyes: −25 world awareness and every threat dissolves. Every cell goes to ground for 6 months: no recruits, no income, no site progress, and a final rite under way halts.` | `Invoke once per chronicle. Archives turn to ash, witnesses distrust their own waking minds: −25 world awareness and every active threat dissolves. Every cell vanishes into hiding for 6 months: no recruits, no tribute, no site progress, and any final rite under way halts.` | `Once per chronicle: −25 world awareness and every threat dissolves.` |
| `red_altars` | `Red altars` | `Fear is a harvest. Sacrifices yield 35 Dread; manifestations cost 15 Dread; silencing witnesses costs a third less.` | `Terror is a harvest reaped in blood. Sacrifices yield 35 Dread; manifestations cost 15 Dread; silencing witnesses costs a third less.` | `Sacrifices yield 35 Dread; manifesting and silencing cost less.` |
| `mute_witnesses` | `Mute witnesses` | `Those who saw too much never speak again. Silencing adds 1.5 world awareness per severity, not 3.` | `Those who glimpsed too much leave neither word nor grave behind. Silencing adds 1.5 world awareness per severity, not 3.` | `Silencing witnesses stirs half as much world awareness.` |
| `scapegoats` | `Scapegoats` | `Let the hunters find someone else to blame. A threat that lands lowers world awareness by 3 per severity.` | `Leave the constables a lesser madman to hang. A threat that strikes lowers world awareness by 3 per severity.` | `A threat that strikes lowers world awareness.` |
| `dreams_of_rlyeh` | `Dreams of R'lyeh` | `The dead priest dreams through the mad. Sacrifices leave twice the Madness, and every month each region at 25+ Madness gives +2 Madness to each neighbouring region with a cell. During the final rite, each sacrifice that leaves three supported sites carries the rite one month forward, 2 where Madness is 50+, at +2 world awareness.` | `The dead priest speaks through fractured minds. Sacrifices leave twice the Madness, and each month any realm at 25+ Madness bleeds +2 Madness into bordering cells. During the final rite, each sacrifice that leaves three supported sites draws the rite 1 month closer — 2 where Madness is 50+ — at +2 world awareness.` | `Sacrifices spread Madness and, during the rite, draw awakening closer.` |

### 8.3 Cabecera del árbol, invocación y rendimientos (`Dialogs.cs`, `GameEngine.cs`)

| Lugar | Texto actual | Propuesta Lovecraft |
| --- | --- | --- |
| Título del diálogo | `Talents of the Cult` | `Doctrines & Seals of the Cult` *(o `Seals of the Cult`)* |
| Subtítulo de sellos | `Next talent: {cost} Influence (you have {have}). {total} seals per run; choices are permanent.` | `Next seal demands {cost} Influence ({have} in hand). {total} seals unbind in this chronicle; no vow is undone.` |
| Bifurcación Tier II | `TIER II · CHOOSE ONE (CLOSES THE OTHER)` / `TIER II · ONE CHOSEN, THE OTHER CLOSED` | `TIER II · SWEAR ONE PATH (SEALS THE OTHER)` / `TIER II · ONE SWORN, THE OTHER SEALED` |
| `InvokeReason` (nada que olvidar) | `The world has nothing to forget yet.` | `The waking world holds nothing to forget as yet.` |
| `InvokeRisk` (`world_forgets`) | `Every cell goes to ground for 6 months: no recruits, no income, no site progress. Public worship ends.[ The final rite halts for 6 months.]` | `Every cell vanishes into hiding for 6 months: no recruits, no tribute, no altar progress, and open worship ceases.[ The final rite halts for 6 months.]` |
| Confirmación `InvokeConfirm` | `EFFECT NOW`: `Removes {drop} world awareness ({before}% → {after}%) and dissolves {n} active threat(s).`<br>`PRICE OF INVOKING` | `IMMEDIATE EFFECT`: `Strips {drop} world awareness ({before}% → {after}%) and unravels {n} approaching threat(s).`<br>`THE PRICE OF OBLIVION` |
| `TalentYieldText` | `+{n} followers so far` / `{n} world awareness spared so far` / `{n} Dread so far` / `{n} Influence saved so far` / `{n} months of hiding saved so far` / `{n} more preparation months restored so far` / `{n} Dread gained or saved so far` / `{n} world awareness lifted so far` / `Invoked: −{n} world awareness` / `+{n} Madness spread · {m} rite months dreamed forward so far` | `+{n} souls drawn so far` / `{n} world awareness averted` / `{n} Dread reaped` / `{n} Influence spared` / `{n} months of hiding spared` / `{n} altar months recovered` / `{n} Dread reaped or spared` / `{n} awareness deflected` / `Invoked: −{n} world awareness erased` / `+{n} Madness bled · {m} rite months dreamed forward` |

---

## 9. Guía inicial, notas contextuales y metas del primer run

**Fuentes:** `UI/Screens/Dialogs.cs` (`Guide`), `UI/Text/Notes.cs` (`Hints`, `Hint`, `TabsHint*`, `FirstRunGoals`).

### 9.1 Guía inicial (`Dialogs.Guide`)

| Elemento | Texto actual | Propuesta Lovecraft |
| --- | --- | --- |
| Título | `How the Awakening Works` | `The Architecture of the Awakening` *(o `How the Sleeper Wakes`)* |
| Paso I | `Grow` — `Open cells in neighbouring regions. Followers earn Influence.` | `Spread the Whisper` — `Seed cells in bordering realms. Sworn followers yield monthly Influence.` |
| Paso II | `Fund three ritual sites` — `Sacrifice followers for Dread, then prepare sites. Each takes {Months}: the top bar counts down the months left to fund them.` | `Consecrate Three Altars` — `Give followers to the knife for Dread, then consecrate three sites. Each needs {Months}: the top bar counts the months remaining to raise them.` |
| Paso III | `Stay hidden` — `Answer the threats on the left. At 100% world awareness the run is lost.` | `Keep the Veil` — `Answer the press clippings on the left. Should world awareness reach 100%, humanity hunts the cult to ash.` |
| Paso IV | `Awaken` — `From September 1924, spend 100 Dread and hold three sites for 12 months.` | `Unseal the Deep` — `From September 1924, spend 100 Dread and sustain three consecrated sites for 12 months before the stars part.` |
| Nota del reloj | `Time runs by itself. Pause whenever you like; every action works while paused.` | `The calendar turns of its own accord. Pause whenever you wish; every order may be given in stillness.` |
| Botón cerrar | `Understood` | `So Be It` *(o `Understood`)* |

### 9.2 Notas contextuales de primera vez (`Notes.Hints` / `Notes.Hint`)

| ID | Título actual → Propuesta | Texto actual | Propuesta Lovecraft |
| --- | --- | --- | --- |
| `file_tabs` | `Case file tabs` → **`Reading the dossier`** | `CULT grows cells, conceals evidence, and answers threats. RITES turns followers into Dread and raises sites. OMENS claims passing signs and figures.` | `CULT expands cells, effaces traces, and answers hunters. RITES distills Dread from blood and raises altars. OMENS claims fleeting dreams, eclipses, and mortals of note.` |
| `first_cell` | `Your first cell` → **`The first congregation`** | `You have {inf} Influence. Gathering followers costs {18}; opening a neighbouring cell costs {30}. The number under a region is its followers.` | `You command {inf} Influence. A clandestine gathering costs {18}; seeding a bordering cell costs {30}. The figure beneath each realm counts its sworn faithful.` |
| `threat` | `A threat is coming` → **`Waking eyes draw near`** | `The clipping on the left counts down to a strike. Click it to answer, or let it land.` | `The press clipping on the left counts the months until the blow falls. Open it to answer — or endure what comes.` |
| `omen` | `An omen appeared` → **`A sign in the dark`** | `The violet eye marks a short-lived opportunity. Open that region to use it before it fades.` | `The violet eye marks a fleeting omen. Open that realm's dossier before the sign fades.` |
| `talents` | `A talent seal has opened` → **`A seal has broken`** | `Open Talents in the ledger. The first costs {cost} Influence; {total} seals open in this run.` | `Open Talents in the ledger. The first choice demands {cost} Influence; only {total} seals break across this chronicle.` |
| `sacrifice` | `Ritual sites take {span}` → **`Altars require {span}`** | `Sacrifice followers in the Rites tab for Dread, then Prepare a site in a region you hold firmly.` | `Offer followers in the Rites tab to reap Dread, then consecrate a site in a realm your cult holds firmly.` |
| `awareness` | `The world is noticing` → **`The waking world stirs`** | `At 100% world awareness the run is lost. Conceal the evidence or Bury the record to lower it.` | `At 100% world awareness the network is destroyed. Efface the traces or bury the dossier before suspicion hardens.` |
| `site_deadline` | `Sites are running late` → **`The stars will not wait`** | `Fund {n} more site(s) within {left}, or the final rite will not fit before the stars pass.` | `Raise {n} more site(s) within {left}, or the final rite will fail to close before the stars drift apart.` |
| `unsupported` | `A site stopped counting` → **`An altar fell silent`** | `A struck seal stalls: its region needs more followers, its flock is scattered, or its upkeep went unpaid. Open the region to see which.` | `A struck wax seal stands halted: its realm lacks faithful, its flock lies dispersed, or its tribute went unpaid. Open the dossier to learn why.` |
| `madness` | `Madness takes hold` → *(Mantener)* | `Madness gives Dread each month and speeds a site being prepared. Above 50% it draws occultists.` | `Madness distills Dread each month and fevers a site's consecration. Past 50%, its whispers draw occultists.` |

### 9.3 Metas del primer run (`Notes.FirstRunGoals`)

| ID | Título actual → Propuesta | Detalle actual | Propuesta Lovecraft |
| --- | --- | --- | --- |
| Cabecera | `First-run goals · {done}/4` | *(Cabecera del panel)* | `First chronicle · {done}/4` |
| `three_cells` | `Open three cells` → **`Seed three cells`** | `{cells} of 3 · {left} · Establish a cell next door (Cult tab)` | `{cells} of 3 · {left} · Seed a bordering cell (Cult tab)` |
| `first_sacrifice` | `First sacrifice` → **`First blood on the altar`** *(o mantener)* | `Sacrifice followers for Dread (Rites tab)` | `Offer followers for Dread (Rites tab)` |
| `first_site` | `First ritual site` → **`First consecrated site`** | `{left} · Prepare a ritual site (Rites tab) · small regions hold rites cheaply` | `{left} · Consecrate a ritual site (Rites tab) · smaller realms sustain altars cheaply` |
| `three_sites` | `Fund three ritual sites` → **`Raise three ritual sites`** | `{sites} of 3 · {left}` | `{sites} of 3 · {left}` |

---

## 10. Crónica y eventos del motor (`GameEngine.cs`, `Director.cs`)

> **Atención:** Muchos de estos mensajes están acoplados a `GameController.Classify()` y `Notes.DatedFact()`. Si se cambian en el motor, conviene pasar `Classify()` y `DatedFact()` a códigos estructurados en `LogEntry` en lugar de parsear texto libre.

| Evento | Texto actual | Propuesta Lovecraft |
| --- | --- | --- |
| Crónica vacía (`Dialogs.Chronicle`) | `The world has not yet heard your name.` | *(Mantener — impecable)* |
| Inicio en región | `A hidden congregation gathers in {Region}. The alignment is 200 months away.` | `A clandestine congregation gathers in {Region}. Two hundred months remain before the stars align.` |
| Talento tomado | `The cult takes up {Talent} ({Branch}). [{Other} is closed for this run. / No talent is undone.]` | `The cult breaks the seal of {Talent} ({Branch}). [{Other} is sealed shut forever. / No vow is undone.]` |
| Invocación `world_forgets` | `The world forgets: −{0} world awareness, {1} threat(s) dissolve. Every cell goes to ground for {2} months.` | `The world forgets: −{0} awareness slips from memory and {1} threat(s) unravel. Every cell vanishes into shadow for {2} months.` |
| Sitio en letargo (sin pago) | `The ritual site in {Region} lies dormant: upkeep of 1 Influence is unpaid.` | `The altar in {Region} lies dormant: its monthly tribute of 1 Influence went unpaid.` |
| Célula reagrupada | `The flock in {Region} gathers again.` | `From cellars and quiet lanes, the flock in {Region} gathers once more.` |
| Sitio terminado | `The ritual site in {Region} is prepared.` | `The stones are set: the ritual site in {Region} stands consecrated.` |
| Aviso de caza final | `The world senses the coming alignment. In {0} months threats against ritual sites will intensify; keep Influence in reserve.` | `An uneasy dread ripples through waking minds. In {0} months hunters will redouble their search for your altars; keep Influence in reserve.` |
| Amenaza programada | `{ThreatName} in {Region}. Respond within {w} months. If ignored: {Describe}` | `{ThreatName} in {Region}. Answer within {w} months, lest: {Describe}` |
| Amenaza golpea | `{Region} loses {loss} followers to {kind}; income −{inc}/month.[ The cell and any ritual site are destroyed. / Ritual loses {n} preparation months.][ Ritual support is interrupted.][ The martyrs feed the dark: +X Dread.][ Scapegoats take the blame: −X world awareness.]` | `The {kind} strikes {Region}: {loss} faithful are lost; tribute falls −{inc}/month.[ Both cell and altar are razed to ash. / The defaced rite loses {n} months.][ Support for the altar breaks.][ Martyrs go smiling into the black: +X Dread.][ Scapegoats bear the charge: −X world awareness.]` |
| Presagio aparece | `{OmenName} in {Region}. Opportunity lasts 8 months.` | `{OmenName} stirs in {Region}. The sign endures 8 months.` |
| Presagio expira | `{OmenName} passes in {Region}.` | `{OmenName} fades from {Region} unclaimed.` |
| Alineación abierta | `The stars align. Time is paused. You have 24 months to complete the awakening.` | `The stars are right. Time stands still. Twenty-four months remain to unseal sunken R'lyeh.` |
| Inicio rito estándar | `The final rite begins. Maintain three supported sites for 12 months.` | `The final rite begins across the darkened sea. Sustain three consecrated sites for 12 months.` |
| Inicio Great Procession | `The Great Procession begins: {0} regions walk in the open. Maintain three supported sites for 8 months.` | `The Great Procession begins: {0} realms march beneath the open sky. Sustain three consecrated sites for 8 months.` |
| Victoria (`awakened`) | `Three surviving ritual sites opened the way. Cthulhu awakens.` | `Three unbroken altars unsealed the abyss. Beneath the black Pacific, R'lyeh rises and Cthulhu wakes.` |
| Derrota awareness | `The world knows. Every cell is hunted and the rite dies with them.` | `The world knows. Constables and scholars hunt every cell to ash, and the drowned rite dies unspoken.` |
| Derrota calendario | `The alignment has passed. {0}/3 sites supported; final rite {1}/{2} months.` | `The alignment has passed and the heavens drift apart. {0}/3 sites stood supported; the final rite reached {1}/{2} months.` |
| Derrota concedida (`ConcededReason`) | `The cult lets the stars pass unanswered. Its cells scatter into rumor, and in R'lyeh the dreamer sleeps on.` | `The cult yields the stars to silence. Its cells dissolve into coastal rumor, and in sunken R'lyeh the dead priest dreams on.` |

---

## 11. Alineación, cierre anticipado y pantallas finales

**Fuentes:** `UI/Screens/Dialogs.cs` (`Alignment`, `Concede`, `End`), `UI/Text/Notes.cs` (`Ending`, `DatedFact`), `Core/Rules/GameEngine.cs` (`AwakeningReason`).

### 11.1 Diálogo de Alineación (`Dialogs.Alignment`) y Cierre Anticipado (`Dialogs.Concede`)

| Lugar | Texto actual | Propuesta Lovecraft |
| --- | --- | --- |
| Título Alineación | `The Stars Are Right` | *(Mantener — cita exacta y poderosa)* |
| Intro Alineación | `{M} months remain to complete the awakening; the alignment closes in {Date}. [Beginning now launches The Great Procession ({8} months). ]Time is paused.` | `{M} months remain before the heavens part in {Date}. [Beginning now unleashes The Great Procession ({8} months). ]The clock stands still.` |
| Fila sitio faltante | `Unfunded site` — `Fund a site in a small region` | `Unconsecrated altar` — `Raise a site in a smaller realm` |
| `AwakeningReason` | `The stars align in {m} months.` / `Need 3 prepared sites, each supported by a quarter of its region.` / `Reserve 100 Dread for the final rite.` / `Fewer than {m} months remain. The final rite can no longer finish in time.` | `The stars align in {m} months.` / `Three consecrated sites must stand, each upheld by a quarter of its realm.` / `Store 100 Dread to unseal the final rite.` / `Fewer than {m} months remain; the rite can no longer close before the stars part.` |
| Botones Alineación | `Begin the Final Rite · 100 Dread` / `Not Yet` | `Begin the Final Rite · 100 Dread` / `Wait` *(o `Not Yet`)* |
| Título Concede | `Let the Stars Pass` | *(Mantener — muy poético)* |
| Cuerpo Concede | `Closing the run now records a defeat and disperses the cult before the alignment ends. You can also stay and watch the remaining months pass.` | `Yielding now seals this chronicle in defeat and scatters the faithful before the alignment closes. Or you may linger and watch the last months drain away.` |
| Botón cancelar Concede | `Keep Watching` | `Watch the Sky` *(o mantener `Keep Watching`)* |

### 11.2 Pantallas de Victoria y Derrota (`Dialogs.End` + `Notes.Ending`)

| Lugar | Texto actual | Propuesta Lovecraft |
| --- | --- | --- |
| Caption victoria | `{Date} · R'lyeh rises` | *(Mantener)* |
| Título victoria | `Cthulhu Awakens` | *(Mantener)* |
| Epígrafe victoria | `That is not dead which can eternal lie,\nAnd with strange aeons even death may die.` | *(Mantener — verso original de Abdul Alhazred / Lovecraft)* |
| Causa victoria (estándar / Procession) | `Three sites held through the final rite. The dreamer wakes.` / `The Great Procession held three sites for 8 months. The dreamer wakes.` | `Three unbroken altars endured the final chant. The drowned house rises, and the dreamer wakes.` / `The Great Procession held three altars beneath open skies for 8 months. The dreamer wakes.` |
| Títulos derrota | `The World Knows` / `The Stars Passed Unanswered` / `The Alignment Has Passed` | *(Mantener los tres — excelentes)* |
| Causa derrota awareness | `World awareness reached 100%. The world found the cult before the stars were right.` | `World awareness reached 100%. Waking eyes dragged the cult into the light before the stars stood right.` |
| Consejos derrota awareness | `Conceal the evidence or Bury the record before awareness passes half; both grow dearer as awareness or burials climb.`<br>`Public worship, sites and a very large cult all raise awareness. Grow only as large as the rite needs.` | `Efface traces or bury dossiers before awareness crosses half; both grow dearer as suspicion mounts.`<br>`Open worship, altars, and bloated congregations all draw eyes. Grow no larger than the final rite demands.` |
| Causas derrota calendario | `The rite began but lost a supported site before its {req} months were done.`<br>`Only {n} of 3 ritual sites were funded.`<br>`{n} of 3 sites were ready; others lost the followers they need.`<br>`The sites were not finished in time.`<br>`The rite needed 100 Dread.`<br>`The sites were ready, but the rite was not begun in time.` | `The chant began, yet an altar fell silent before its {req} months ran their course.`<br>`Only {n} of 3 ritual sites were ever consecrated.`<br>`{n} of 3 altars stood ready; the others lost the faithful who sustained them.`<br>`The altars remained unfinished when the reckoning came.`<br>`The deep demanded 100 Dread that the cult did not possess.`<br>`Three altars stood waiting, yet the final rite was never spoken in time.` |
| Cabecera consejos | `Next time` | `For the next chronicle` *(o `Next time`)* |
| Consejos derrota calendario | `During the rite the world hunts your sites. Keep Influence to obstruct and Dread to silence the threats against them.`<br>`Fund sites earlier. Each needs {m}, then the rite needs {req}; the last safe start is {Date}.`<br>`Build sites in small regions, where a quarter of the people is easier to hold, and obstruct threats there.`<br>`Start preparation by {Date}, or speed it with Madness, eclipses and revealed figures.`<br>`Bank 100 Dread before September 1924; sacrifice, Madness and nightmares give Dread.`<br>`Begin the final rite as soon as the stars are right; it needs {req} months.` | `While the rite sounds, waking hunters converge on your altars. Hold Influence to stifle and Dread to silence them.`<br>`Consecrate sites earlier. Each requires {m}, and the final rite {req}; the last safe beginning is {Date}.`<br>`Raise altars in smaller realms, where a quarter of the population is easier to hold, and stifle threats there.`<br>`Begin consecration by {Date}, or fever it with Madness, black eclipses, and unmasked servants.`<br>`Store 100 Dread before September 1924 through sacrifice, regional Madness, and shared nightmares.`<br>`Speak the final rite as soon as the stars align; it demands {req} unbroken months.` |
| Estadísticas finales | `Months` / `Followers` / `Sites held` / `Sacrificed` / `Lost to threats` / `Threats answered` | `Months` / `Faithful` / `Altars held` / `Offered` / `Lost to hunters` / `Threats answered` |
| Botones cierre | `New World` / `Try this world again` / `View the Map` | `New Chronicle` / `Walk this world again` / `Survey the Chart` |

### 11.3 Hechos fechados al cierre (`Notes.DatedFact`)

| Escenario | Texto actual | Propuesta Lovecraft |
| --- | --- | --- |
| Victoria con margen | `{Rite} began in {Date} and finished with {slack} to spare.` | `{Rite} opened in {Date} and unsealed the deep with {slack} to spare.` |
| Victoria al límite | `{Rite} began in {Date} and finished in the final month of the alignment.` | `{Rite} opened in {Date} and closed in the final, trembling month of the alignment.` |
| Concedida | `You let the stars pass in {Date}, past the {cutoff} cutoff, with {rem} left in the alignment.` | `You yielded the alignment in {Date}, past the {cutoff} reckoning, with {rem} left beneath indifferent stars.` |
| Awareness (tras silenciar) | `By {Date} awareness reached 100%; witnesses were silenced {n} time(s), last in {Date2}.` | `By {Date} waking suspicion reached 100%; witnesses were silenced {n} time(s), the last vanishing in {Date2}.` |
| Awareness (tras culto público) | `Public worship began in {Region} in {Date1}; by {Date2} awareness reached 100%.` | `Open chants began in {Region} in {Date1}; by {Date2} the waking world knew all.` |
| Awareness (sin ocultar) | `Awareness reached 100% in {Date} with {N} followers and evidence never concealed.` | `Suspicion reached 100% in {Date} with {N} faithful and no paper trail ever effaced.` |
| Rito interrumpido | `The rite began in {Date1}, but lost support in {Date2} ({p} of {req} months held).` | `The chant opened in {Date1}, yet faltered in {Date2} when an altar failed ({p} of {req} months held).` |
| Sin sitios a tiempo | `When {cutoff} passed, no ritual site had been funded and the rite could not begin.` | `When {cutoff} slipped by, no altar stood consecrated and the deep remained sealed.` |
| Tras golpe a sitio | `After a strike in {Date1}, the cult reached {cutoff} without beginning the rite.` | `Scarred by the blow of {Date1}, the cult reached {cutoff} with the final rite unspoken.` |

---

## 12. Motivos de bloqueo y etiquetas cortas (`Notes.Blocker`, `Notes.ShortReason`, `GameEngine.PreviewAction`)

> En esta capa la prioridad absoluta es que el jugador entienda en medio segundo **por qué no puede pulsar una acción**. Se recomienda conservar los sellos cortos ultra-claros y aplicar el tono lovecraftiano sobre todo a la explicación larga (`longText` / `Reason`).

| Sello corto (`ShortReason` / `Blocker`) | Razón larga actual (`PreviewAction` / `Blocker`) | Propuesta Lovecraft (razón larga) |
| --- | --- | --- |
| `NO CELL HERE` *(mantener)* | `Establish a cult here first.` | `Seed a hidden cell in this realm first.` |
| `ALREADY HELD` *(mantener)* | `This region already has a cell.` | `The faithful already gather in this realm.` |
| `NOT NEXT TO A CELL` *(mantener)* | `Requires a cult in an adjacent region.` | `The whisper can only cross from a bordering cell.` |
| `NO THREAT` *(mantener)* | `No approaching threat in this region.` | `No hunter moves against this realm as yet.` |
| `NEEDS AN OMEN` *(mantener)* | `Requires an active nightmare or eclipse.` | `Awaits a shared nightmare or a lightless eclipse here.` |
| `NEEDS A SITE` *(mantener)* | `An eclipse needs an unfinished ritual site.` / `Prepare a local ritual site to receive their awakening contribution.` | `An eclipse can only hasten an unfinished altar.` / `Consecrate a local altar first to receive their tribute.` |
| `NEEDS A FIGURE` *(mantener)* | `Requires an unconverted prominent-person opportunity.` | `Awaits an unclaimed person of note in this realm.` |
| `NO SECRET FIGURE` *(mantener)* | `Requires a secretly converted figure.` | `Requires a hidden servant already sworn to the cult.` |
| `FUNDED` → `CONSECRATED` *(o mantener)* | `This site's preparation is already funded.` | `An altar is already under consecration here.` |
| `ALL BELIEVE` *(mantener)* | `Everyone here already believes.` | `No skeptic remains in this realm to break.` |
| `NO RECRUITS LEFT` *(mantener)* | `No recruits available. Use a manifestation to change disbelief.` | `No willing souls remain. Unleash a manifestation to shatter disbelief.` |
| `NO AWARENESS` *(mantener)* | `Nothing to bury: the world has not noticed you.` | `Nothing to bury: the waking world remains blind to you.` |
| `NOTHING TO HIDE` *(mantener)* | `Nothing to conceal. Public rites remain visible.` / `Nothing to conceal here. The world effect returns in {m} months.` | `No fresh traces remain to efface; open altars stay in plain sight.` / `No local traces remain. World concealment returns in {m} months.` |
| `NO LOST PREP` *(mantener)* | `No lost preparation to restore here.` | `No occultist scarring mars this altar.` |
| `SITE READY` *(mantener)* | `This site is already prepared.` | `This altar already stands fully consecrated.` |
| `ALREADY PUBLIC` / `ALREADY HIDDEN` | `Worship is already public.` / `This cult is already underground.` | `The faithful already chant in the open.` / `This cell already keeps to the shadows.` |
| `IN PROCESSION` *(mantener)* | `The Great Procession does not turn back underground.` | `The Great Procession never retreats into shadow.` |
| `SCATTERED {N} MO` | `The flock is scattered for {N} more months.` | `The flock remains dispersed in hiding for {N} more months.` |
| `TOO LATE` *(mantener)* | `Too late: preparation needs {0} more months and the final rite needs {1}, but only {2} remain.` | `Too late: consecration demands {0} more months and the final rite {1}, yet only {2} remain before the stars part.` |

---

## 13. Textos técnicos, ajustes y GTC Playtest Lab (Recomendación: no reescribir)

Inventariados aquí por completitud para que ningún texto del proyecto quede fuera del radar. **Recomendación:** mantener todos en inglés claro y neutral, sin ficción lovecraftiana, por accesibilidad, transparencia de consentimiento y diagnóstico de errores.

- **Menú de pausa y controles (`UI/Screens/Dialogs.cs` → `Menu`, `Keys`):** `Paused`, `Resume`, `How to Play`, `Chronicle`, `Sound`, `Sound On/Off`, `Interface size`, `Motion` (`Full` / `Reduced`), `First-run goals` (`Shown` / `Hidden`), `GTC PLAYTEST LAB`, `EXPORT PLAYTEST REPORT`, `ABANDON THIS RUN` / `CLICK AGAIN TO ABANDON`, atajos de teclado (`Space pause`, `1 2 speed`, `Tab next region`, etc.), controles debug (`Playtest controls · no resources granted`).
  - *Excepción opcional menor:* `Paused` → `The Clock Stands Still` y `ABANDON THIS RUN` → `ABANDON THIS CHRONICLE` si se desea coherencia de marco sin perder claridad.
- **Consentimiento y telemetría (`UI/Screens/StartScreen.cs` → `AskParticipation`, `UI/Screens/PlaytestPanel.cs`, `UI/Screens/Dialogs.cs` → `End` comment box):** `Join the playtest?`, `PlaytestPanel.Notice`, checkbox de consentimiento, botones de exportación y borrado local, formulario de comentarios opcionales.
- **Guardado, almacenamiento y cola de red (`Core/Save/SaveData.cs`, `Core/Session/GameSession.cs`, `UI/GameController.cs`, `Core/Playtest/PlaytestCapture.cs`, `Core/Playtest/PlaytestOutbox.cs`):** avisos de ruleset retirado (`RetiredNotice`), fallos de escritura/almacenamiento, estado de envío HTTP y caducidad de 7 días.

---

## 14. Orden sugerido si decides implementarlo

1. **Ola 1 (cero riesgo para `core-tests` y `Classify()`):** aplicar primero los cambios que viven únicamente en `UI/` — portada (`StartScreen.cs`), guía (`Dialogs.Guide`), notas contextuales (`Notes.Hints`), metas (`Notes.FirstRunGoals`), consejos de cierre (`Notes.Ending`), textos de tarjetas en `RegionPanel.cs` y descripciones de `Talents` / `Branches` / `Actions` (dejando intactos los nombres usados en prefijos de log).
2. **Ola 2 (desacoplar antes de reescribir logs):** añadir un campo de tipo/código (`Kind` o `Code`) a `LogEntry` para que `GameController.Classify()` y `Notes.DatedFact()` dejen de depender de `StartsWith` / `Contains` sobre frases en inglés; luego aplicar el rewrite de `GameEngine.cs`, `Director.cs` y `Threats.cs`, y regenerar goldens si procede.
3. **Verificación obligatoria tras aplicar cambios:** correr `dotnet test core-tests/Tests`, `unity/layout-check.sh` y revisar capturas en `1600×900` y compacto táctil para confirmar que ningún texto nuevo desborda el expediente ni el árbol de talentos.
