# Registro de versiones para playtest

Cada build que pueda llegar a un playtest, con o sin GTC Playtest Lab, tiene una entrada aquí. Sirve para saber qué reglas e interfaz vio cada jugador y no mezclar datos de builds distintas.

## Regla

Todo cambio al juego se refleja en el sistema de playtest en el mismo cambio:

1. **Versión del juego** (`bundleVersion` en `unity/ProjectSettings/ProjectSettings.asset`; hasta 0.4.0, `config/version` en `godot/project.godot`): sube en cada build distribuida. Un cambio de motor sin cambio de reglas también sube la versión menor (0.5.0). Cambio de reglas o balance → versión menor (0.3.0); solo UI, texto o correcciones → parche (0.2.1).
2. **Ruleset** (hoy `alignment-9`): cambia con cualquier modificación de reglas o valores de balance. Se envía en `run_started`/`capture_started` y se guarda en los saves.
3. **Adaptador** (hoy `awakening-7`): cambia si cambian acciones, regiones, doctrinas, eventos o sus campos. Requiere actualizar el contrato en `GTC-page/gtc-web/contracts/playtests/`, que recibe los playtests en el dominio de GTC, y la misma versión en el paquete de referencia de `GTC-page/playtest-lab/` (`contracts/playtests/`, `adapters_builtin/`). `core-tests/check-playtest-contract.sh` comprueba ambos (con playtest-lab, además, el receptor).
4. **GTC:** una build nueva exige build y ronda nuevas en el Lab. La build lleva en **cambios de esta build** un resumen de su entrada aquí (versión, fecha, commit, reglas, qué cambió y por qué) y el enlace a este registro; quienes revisan la ronda lo ven en GTC. No se comparan rondas con reglas o política de reloj distintas sin decirlo.
5. **Entrada en este registro**, en la misma rama que el cambio: fecha, versión, commit, ruleset, adaptador, cambios, motivo y medición que lo respalda.

## Versiones

| Versión | Fecha | Commit | Ruleset | Adaptador | Ronda GTC | Estado |
| --- | --- | --- | --- | --- | --- | --- |
| 0.11.0 | 2026-12-11 | `6083f04`, exportada desde `0e4882d` | `alignment-9` | `awakening-7` | [0.11.0 demo público · ritmo de investigaciones y despertar](https://www.gametimecontinuum.gg/playtests/review/projects/6480c996-eeae-4c0f-be57-a7fecf5734fe/rounds/971f9708-3024-4e26-a416-9dbfe0522146/), abierta hasta 2026-12-26 04:25 UTC | En itch.io (demo público) |
| 0.10.0 | 2026-12-11 | `75eab21` | `alignment-8` | `awakening-7` | Sin ronda | Prueba local de Linux, sin publicar |
| 0.9.6 | 2026-12-09 | `ecc23a7` | `alignment-7` | `awakening-6` | «0.9.6 demo público · voz de archivo lovecraftiana», cerrada el 2026-12-12 (UTC) con 5 partidas | Reemplazada por 0.11.0 |
| 0.9.5 | 2026-12-07 | `79cde40` | `alignment-7` | `awakening-6` | «0.9.5 demo público · comentarios completos», cerrada el 2026-12-09 (UTC) con 3 partidas | Reemplazada por 0.9.6 |
| 0.9.4 | 2026-12-07 | `e6673a5` | `alignment-7` | `awakening-6` | «0.9.4 demo público · menos datos a la vista», cerrada el 2026-12-07 (UTC) con 1 partida | Reemplazada por 0.9.5 |
| 0.9.3 | 2026-11-27 | `8db7d66` | `alignment-7` | `awakening-6` | «0.9.3 demo público · avisos sin parpadeo», cerrada el 2026-12-07 (UTC) con 18 partidas | Reemplazada por 0.9.4 |
| 0.9.2 | 2026-11-27 | `6a6c718`, `20496c8`; exportada desde `2908275` | `alignment-7` | `awakening-6` | «0.9.2 demo público · texto legible», cerrada el 2026-11-28 (UTC) con 1 partida | Reemplazada por 0.9.3 |
| 0.9.1 | 2026-11-25 | `54760ea` | `alignment-7` | `awakening-6` | «0.9.1 demo público · South America», cerrada el 2026-11-28 (UTC) con 2 partidas | Reemplazada por 0.9.2 |
| 0.9.0 | 2026-11-23 | `c66ca8e`; exportada desde `73c0599` | `alignment-7` | `awakening-6` | «0.9.0 playtest por invitación · Madness como recurso», abierta del 2026-11-23 al 2026-12-07 (UTC) | Reemplazada por 0.9.1; demo público desde 2026-11-24 |
| 0.8.0 | 2026-11-22 | `a72528e`; exportada desde `ee5509c` | `alignment-6` | `awakening-5` | «0.8.0 playtest por invitación · remates que cambian la partida», cerrada el 2026-11-23 (UTC) con 2 partidas | Reemplazada por 0.9.0 |
| 0.7.0 | 2026-11-22 | `9a3055e`; exportada desde `f253981` | `alignment-5` | `awakening-4` | «0.7.0 playtest por invitación · árbol de talentos y awareness gestionable», cerrada el 2026-11-22 (UTC) con 1 partida | Reemplazada por 0.8.0 |
| 0.6.0 | 2026-11-21 | `675e2a7`; exportada desde `68b0249` | `alignment-4` | `awakening-3` | «0.6.0 playtest por invitación · ocultar con plazo y margen del rito», cerrada el 2026-11-22 (UTC) con 1 partida | Reemplazada por 0.7.0 |
| 0.5.2 | 2026-11-18 | `880e836` | `alignment-3` | `awakening-2` | «0.5.2 playtest por invitación · interfaz legible», cerrada el 2026-11-21 (UTC) sin partidas | Reemplazada por 0.6.0 |
| 0.5.1 | 2026-11-18 | `e1d5441` | `alignment-3` | `awakening-2` | «0.5.1 playtest por invitación · interfaz legible», cerrada el 2026-11-19 (UTC) con 1 partida | Reemplazada por 0.5.2 |
| 0.5.0 | 2026-11-18 | `a25f916` | `alignment-3` | `awakening-2` | «0.5.0 playtest por invitación · versión Unity», cerrada el 2026-11-19 (UTC) con 1 partida | Reemplazada por 0.5.1 |
| 0.4.0 | 2026-11-13 | `528c1f2` | `alignment-3` | `awakening-2` | «0.4.0 playtest por invitación · tres respuestas a cada amenaza», cerrada el 2026-11-18 con 1 partida | Reemplazada por 0.5.0 (último build Godot; rama `godot`) |
| 0.3.6 | 2026-11-06 | `fdb4576` | `alignment-2` | `awakening-1` | «0.3.6 playtest por invitación · decisiones económicas», cerrada el 2026-11-13 sin partidas | Reemplazada por 0.4.0 |
| 0.3.5 | 2026-11-06 | `88e10fc` | `alignment-2` | `awakening-1` | «0.3.5 playtest por invitación · decisiones económicas», cerrada el 2026-11-07 con 1 partida | Reemplazada por 0.3.6 |
| 0.3.4 | 2026-11-03 | `4c9cad6` | `alignment-2` | `awakening-1` | «0.3.4 playtest por invitación · decisiones económicas», cerrada el 2026-11-07 con 4 partidas | Reemplazada por 0.3.5 |
| 0.3.3 | 2026-11-03 | `0e54b73` | `alignment-2` | `awakening-1` | «0.3.3 playtest por invitación · decisiones económicas», cerrada el mismo día con 1 partida | Reemplazada por 0.3.4 |
| 0.3.2 | 2026-11-02 | `cf9a755` | `alignment-2` | `awakening-1` | «0.3.2 playtest por invitación · decisiones económicas», cerrada el 2026-11-03 con 1 partida | Reemplazada por 0.3.3 |
| 0.3.1 | 2026-11-02 | `2256c6c` | `alignment-2` | `awakening-1` | «0.3.1 playtest por invitación · decisiones económicas», cerrada el 2026-11-03 con 2 partidas | Reemplazada por 0.3.2 |
| 0.3.0 | 2026-11-02 | `85f5905`; exportada desde `dbfb07f` | `alignment-2` | `awakening-1` | «0.3.0 playtest por invitación · decisiones económicas», cerrada el mismo día sin partidas | Reemplazada por 0.3.1 |
| 0.2.0 | 2026-10-30 / 2026-10-31 | `ae38ec0`; adaptador E4–E6 en `6aa2419` | `alignment-1` | `awakening-1` | QA técnica E7 y «E7 piloto interno de gameplay» (abierta hasta 2026-11-09) | Reemplazada en itch.io por 0.3.0 el 2026-11-02 |

### 0.11.0 — Más tiempo entre investigaciones en Normal

**Motivo.** En la prueba de 0.10.0 las investigaciones interrumpían con demasiada frecuencia
la preparación de los altares y la expansión.

**Regla.** En Normal, el director hace tiradas aleatorias cada 7 meses durante la preparación.
A partir del mes 200 vuelve al intervalo de 4 meses. Easy y Hard mantienen 4 meses durante
toda la partida. Se conservan la presión regional por tirada, Vale, los efectos directos de
las acciones y los 5 meses de tregua.

**Medición.** Se repitieron 288 partidas por versión en Normal, desde África, con las tres
estrategias de `Playthrough.Play`, decisiones mensuales y semillas `review-0` a `review-95`.
Los meses de preparación con alguna amenaza nueva bajaron de 24,2 a 17,6 por partida.
Los bots ganaron 255 partidas frente a 198 en `848aa3f`. Falta validar con jugadores el
ritmo y la dificultad. [Desglose por estrategia](../gdd/07-balance.md).

**Compatibilidad.** El lanzador local usa una carpeta independiente. Las partidas anteriores
no se reanudan bajo estas reglas. El adaptador conserva el esquema de eventos y admite ambos
rulesets en builds separadas. La configuración del repositorio mantiene la captura desactivada.
La demo web solo envía datos si el jugador acepta participar en la ronda.

**Publicación.** El 11 de diciembre (Ecuador) se publicó en [itch.io](itch-page.md) la
exportación WebGL de `0e4882d`, con los cambios de 0.10.0 y 0.11.0. GTC usa el receptor
de gtc-web `32e166e` y el contrato de referencia está en Playtest Lab `8e14371`.

**Verificación.** 331 pruebas de .NET, comprobaciones de interfaz en Unity 6000.3.25f1 y
compilación Linux. Ambos contratos validaron los 101 lotes y rechazaron el caso inválido.
El receptor local de Playtest Lab aceptó las 22 partidas sin fallos.

**Prueba en producción.** En una ronda técnica separada, GTC recibió 185 eventos en
7 lotes, reconstruyó una victoria y registró las respuestas `devour` y `prophecy`.
El reenvío de un lote conservó el recibo sin duplicar datos. Se cerró la ronda técnica
y se pausó su captura. La ronda pública rechazó un lote con `alignment-8` (HTTP 422).
En Chromium, la demo permitió iniciar sin compartir datos. Al aceptar, se interceptó
el primer envío antes de que llegara a GTC para verificar sus identificadores sin
sumar una partida artificial a la ronda pública.

### 0.10.0 — El culto antes del despertar

**Objetivo.** Dar motivos para sostener un altar pronto y decisiones propias a cada etapa del
rito. En la prueba de referencia de `alignment-7`, los bots ganaron las 288 partidas al
retrasar la primera financiación hasta al menos el mes 164.

- Los altares sostenidos abren cinco poderes y acumulan protección durante la preparación.
  Con 48 meses de protección se puede evitar el ataque de la ruptura.
- Cada región aporta una ventaja. Vale sigue la evidencia entre células, acepta sobornos y
  puede caer en una pista falsa. Las páginas de la pintora, su regreso, el expediente y la radio
  detienen el reloj. La elección queda en el guardado.
- Sueños, ruptura y despertar añaden una decisión por fase. La ofrenda de una célula completa
  puede acelerar el rito, pero se necesitan tres altares en pie al cierre. Hay cuatro textos
  de victoria según el remate.
- Las partidas de reglas anteriores se retiran con aviso. Se conservan ajustes y registros de
  playtest. El adaptador registra decisiones, poderes y las respuestas `devour` y `prophecy`.
  Cambios locales en gtc-web (`7c380c0`) y Playtest Lab (`8cf810b`). Captura desactivada.

**Medición local.** 1.728 partidas en Normal con las semillas `review-0` a `review-95`,
inicio en África y la ruta fija de `Playthrough`. Se cambió solo el primer mes permitido para
`prepare` en una copia de prueba del bot. Victorias sobre 96 por estrategia y sobre 288 en total.

| Mes mínimo | Congregación | Mano Oculta | Heraldo | Total |
| --- | --- | --- | --- | --- |
| 0 | 60 | 85 | 53 | 198 |
| 90 | 49 | 94 | 71 | 214 |
| 115 | 53 | 95 | 88 | 236 |
| 144 | 14 | 85 | 91 | 190 |
| 164 | 33 | 91 | 32 | 156 |
| 176 | 43 | 88 | 2 | 133 |

En esta ruta, esperar hasta el mes 164 dejó de asegurar la victoria. El mejor resultado de
los seis se dio en el mes 115. La Mano Oculta sigue siendo fuerte. Los bots contestan las
páginas con una prioridad fija y no usan los nuevos poderes opcionales. Faltan otras rutas y
partidas humanas para evaluar el balance, la claridad de los costes y el ritmo de las pausas.

**Verificación.** 320 pruebas de .NET. Los dos contratos aceptaron los 105 lotes del motor C#
y rechazaron el caso inválido. El receptor local de Playtest Lab reconstruyó 22 partidas.
Build de Linux con Unity 6000.3.25f1, comprobación automática de la interfaz y 60 de 60
combinaciones de tamaño, escala y entrada superadas.

### 0.9.6 — Reescritura de textos de interfaz en voz lovecraftiana

- **Commit:** `ecc23a7` en `main`, exportada desde el mismo commit.
- **Motivo:** alinear toda la prosa visible del juego con el registro de archivo secreto de 1908–1926 (inspirado en *The Call of Cthulhu*) sin perder claridad mecánica ni romper la poda de legibilidad de `0.9.4`. Propuesta detallada en [Propuesta_rewrite_lovecraft.md](../gdd/04_Narrativa/Propuesta_rewrite_lovecraft.md).
- **Cambios (solo capa de presentación en `Awakening.UI`; reglas `alignment-7`, núcleo `Awakening.Core`, adaptador `awakening-6`, contrato y textos de consentimiento/playtest sin cambios):**
  - Nueva capa `UI/Text/Prose.cs` que presenta en tono lovecraftiano los textos derivados del núcleo (reglas de dificultad, nombres/descripciones/previews/riesgos/bloqueos de acciones, amenazas y presagios, descripciones y rendimientos de talentos, `SiteLabel`, `Mysticism`, `Madness`, pronósticos y entradas de la crónica/telegramas), manteniendo intactos los logs canónicos de `Core` para `GameController.Classify()`, `Notes.DatedFact()`, guardados y pruebas golden.
  - Reescritura directa en `StartScreen.cs`, `GameScreen.cs`, `RegionPanel.cs`, `Dialogs.cs`, `Notes.cs` y `GameController.cs` (portada, guía *How the Sleeper Wakes*, notas contextuales, metas iniciales, expediente *Dossier*, *Seals of the Cult*, alineación, cierre anticipado y pantallas finales).
  - Ajuste de ancho en la hoja final de derrota en escritorio (de 668 a 700 px, igual que victoria) para evitar recorte en `THREATS ANSWERED` y `Survey the Chart`.
  - `UiChecks.cs` y `LayoutCheck.cs` actualizados a los nuevos textos de presentación.
- **Verificación:**
  - `dotnet test core-tests/Tests`: 310/310 pruebas aprobadas (el núcleo no cambia).
  - `DISPLAY=:0 unity/shots.sh /tmp/lovecraft-checks-v2 "start --check-ui 1" "lost" "mid --select africa"`: `UI_CHECKS_PASSED`, 0 excepciones.
  - `SKIP_BUILD=1 LAYOUT_JOBS=4 DISPLAY=:0 unity/layout-check.sh /tmp/lovecraft-layout-v2`: `LAYOUT_MATRIX: 60/60 passed; 0 failed`. (En la primera corrida falló 1/60 en `844x390-2-touch-alignment-crowd1` por un salto de línea extra en el pronóstico; se acortó `Prose.ForecastText` y pasó 60/60.)
  - Capturas a 1600×900 revisadas visualmente (`start`, `guide`, `mid --select africa`, `capstones --dialog talents`, `won`, `lost`).
  - Sin export WebGL ni partida humana con esta build todavía.
- **Medición pendiente:** recoger en la próxima ronda si el tono refuerza la inmersión sin reintroducir confusión mecánica en las acciones, los plazos o las amenazas.
- **Publicación (2026-12-09):** export WebGL de Unity 6000.3.25f1 desde una copia limpia de `ecc23a7`, con la configuración de la ronda nueva. Upload `21247772`, `the-awakening-0.9.6-pilot.zip` (8.990.884 bytes), seleccionado como único archivo jugable en el navegador; la 0.9.5 (`21193618`) queda oculta como respaldo. La descripción de itch.io pasa a v0.9.6 con la nota «New in 0.9.6», que nombra las acciones renombradas; la sección «How to play» se reescribió con los nombres nuevos de las acciones, de la semilla (*archive seed*) y del botón del rito final.
- **GTC:** build «The Awakening 0.9.6 · alignment-7 · Unity» y ronda «0.9.6 demo público · voz de archivo lovecraftiana», con cierre el 2026-12-23. Se abrió en pausa y se habilitó tras el smoke alojado; al habilitarla se cerró la ronda 0.9.5, con 3 partidas. Mismas reglas y contrato que 0.9.5: los resultados son comparables; la comprensión de los textos, no.
- **Comprobaciones:** smoke local del ZIP (IDs de la ronda en los datos, almacenamiento escribible, ningún envío antes del consentimiento) y smoke alojado desde el iframe del CDN de itch.io (los seis archivos coinciden con el export, cero envíos antes del consentimiento, sin errores de consola). No se probó en un teléfono físico ni se jugó una partida humana con la build alojada.

### 0.9.5 — Escritura completa en los campos de texto

- **Commit:** `79cde40` en `main`, exportada desde el mismo commit.
- **Motivo:** dos comentarios de jugadores llegaron como «Myfirs» y «My1s». La reproducción en WebGL confirmó dos causas: la plantilla cancelaba `keydown` de Space e impedía generar el carácter; además, la navegación WASD del Input Manager movía el foco fuera del campo al escribir «s», por lo que las letras siguientes llegaban a un botón.
- **Cambios (solo interfaz; reglas `alignment-7`, adaptador `awakening-6` y contrato sin cambios):**
  - La plantilla deja que Unity procese el espacio y cancele su `keypress`, conservando el carácter de texto.
  - La navegación de las hojas indica al controlador de foco que ignore los movimientos automáticos de UI Toolkit, además de detener su propagación. El juego conserva su navegación y sus atajos.
  - `UiChecks` escribe mediante eventos de teclado enviados al panel y reproduce la navegación WASD en la semilla y en los comentarios de victoria y derrota; comprueba el texto y el foco tras cada carácter.
- **Verificación:**
  - La build local anterior reprodujo exactamente «Mys» al pulsar M, y, Space, s, t, x: Space no generó `keypress` y «s» movió el foco a Begin antes de «t». Quitando solo la cancelación del espacio apareció «My ».
  - La regresión nueva falla con el código anterior: `UI_CHECK_FAILED: legacy navigation keeps text input focused after s`. Con la corrección, `unity/shots.sh … "start --check-ui 1"` imprime `UI_CHECKS_PASSED`, sin excepciones. La semilla y los comentarios de victoria y derrota retienen «My first tdhcrn12 WASD wasd!?» y el foco tras cada carácter.
  - `dotnet test core-tests/Tests`: 310/310 pruebas aprobadas.
  - `SKIP_BUILD=1 LAYOUT_JOBS=4 unity/layout-check.sh`: `LAYOUT_MATRIX: 60/60 passed; 0 failed`, reutilizando la build de desarrollo comprobada.
  - Export WebGL local de Unity 6000.3.25f1, v0.9.5, servido en loopback y probado en Chromium: pulsaciones reales conservan «My stx», «t d h c r n 1 2 wasd WASD» y los 95 caracteres ASCII imprimibles, verificados seleccionando y copiando el campo. Space cambia la velocidad de 1 a 0 fuera del campo; T abre Talents; Escape lo cierra; Tab pasa del campo a Begin y selecciona una región durante la partida.
  - La configuración extraída del export tiene `enabled: false`, endpoint e IDs vacíos. No se aceptó consentimiento en el navegador ni hubo solicitudes de playtest o errores de consola. Los comentarios se probaron en el harness local en memoria; no se verificaron en navegador, itch.io, teléfono físico ni con IME. Sin partida humana con esta build.
- **Medición pendiente:** confirmar en una próxima partida humana que las frases de los comentarios conservan espacios y letras y que se puede seguir escribiendo sin volver a hacer clic en el campo.
- **Publicación (2026-12-07):** export WebGL de Unity 6000.3.25f1 desde una copia limpia de `79cde40`, con la configuración de la ronda nueva. Upload `21193618`, `the-awakening-0.9.5-pilot.zip` (8.982.878 bytes), seleccionado como único archivo jugable en el navegador; la 0.9.4 (`21188821`) queda oculta como respaldo. La descripción de itch.io pasa a v0.9.5 con la nota «New in 0.9.5».
- **GTC:** build «The Awakening 0.9.5 · alignment-7 · Unity» y ronda «0.9.5 demo público · comentarios completos», con cierre el 2026-12-21. Se abrió en pausa y se habilitó tras el smoke alojado; al habilitarla se cerró la ronda 0.9.4, que estuvo abierta unas tres horas, con 1 partida. Mismas reglas, contrato e interfaz que 0.9.4 salvo la entrada de texto: para medir la 0.9.4 se usa esta ronda.
- **Comprobaciones:** smoke local del ZIP (IDs de la ronda en los datos, almacenamiento escribible, ningún envío antes del consentimiento) y smoke alojado desde el iframe del CDN de itch.io (los seis archivos coinciden con el export, cero envíos antes del consentimiento, sin errores de consola). Antes de publicar, en una página desplazable con el juego en un iframe, pulsar Espacio varias veces no desplazó la página. No se probó en un teléfono físico ni se escribió un comentario real en la build alojada.

### 0.9.4 — Menos datos a la vista

- **Commit:** `e6673a5` en `main`, exportada desde el mismo commit.
- **Motivo:** una persona externa que probó el juego (Discord, 2026-12-05) escribió que el concepto le encantó, pero que la pantalla era «un quilombo de data y variables», que había muchísimo texto que podía resumirse y que revisáramos cómo enseña Plague Inc. Hizo un sitio y después el juego le avisó que ya no podía ganar. Conteo sobre la captura `mid --select africa` de 0.9.3: unos 70 números en pantalla, y el plazo de los sitios repetido en cinco lugares con formatos distintos («104 months to the alignment», «Three sites before January 1923», «fund by September 1923», «5 MO», «seal in 8 mo»). La meta y la franja daban dos fechas distintas para el mismo plazo.
- **Cambios (solo interfaz y texto; reglas, adaptador, contrato y textos del núcleo sin cambios):**
  - **Un solo reloj.** La barra superior muestra «FUND N MORE SITES · M MONTHS LEFT» mientras faltan sitios, con el corte de `Forecast.Margin` (último inicio del rito menos los meses de sitio). Pasa a ámbar con ≤24 meses y a rojo con ≤12. Con tres sitios financiados vuelve a «N MONTHS TO THE ALIGNMENT». Metas, franja y fichas de sitio sin financiar cuentan en meses.
  - **Franja del rito.** Tira de tiempo 1908 → cierre de la alineación (pasado, meses para financiar, preparación, alineación) y una línea corta en meses. En compacto, solo la línea.
  - **Nota `site_deadline`.** Aparece con 12 meses o menos para financiar los sitios que faltan, mientras el rito todavía cabe.
  - **Amenazas plegadas.** Recorte con nombre, región, meses y lo peor que hace; clic para ver las respuestas. Se despliegan solas si vencen en ≤3 meses o están acorraladas. Junto a cada sello solo va el motivo de bloqueo, la awareness de silenciar o «HALTS RITE». El marcador del mapa lleva el nombre corto del recorte («RAID · 5 MO»).
  - **Expediente.** Tres estadísticas fijas (Followers, Recruits, Exposure); Madness y Site needs solo cuando aplican; desglose de People en tooltip; Mysticism solo en RITES y en una línea; sin célula, una nota en vez de «NO CELL HERE» repetido; un precio por fila, con lo que falta («29 INF SHORT»).
  - **Libro mayor.** Tasas sin desglose («+14 / MONTH»); World awareness y Ritual sites en cifras grandes.
  - **Tipografía.** Mínimo de 13 unidades en escritorio; nombres de acción en redonda; cursiva solo para ambientación.
  - **Texto.** Una línea por talento (regla completa en tooltip), nodos sellados sin repetir la fecha, notas más cortas.
  - **Enseñar.** Guía de cuatro pasos con atajos plegados; las metas del primer run nombran la acción y la pestaña y la resaltan en el expediente. La meta de tres sitios comparte el corte de la barra superior.
  - `MAD N%` en el mapa solo desde el umbral de ocultistas (50%).
- **Verificación:**
  - `dotnet test core-tests/Tests`: 310/310 pruebas aprobadas (el núcleo no cambia).
  - `unity/shots.sh … "start --check-ui 1"`: `UI_CHECKS_PASSED`, sin excepciones. Chequeos nuevos: reloj de sitios y de alineación, plegado y despliegue de amenazas, meta resaltada en Establish a cell, expediente sin célula, línea de talento con regla en tooltip, Mysticism solo en RITES. Los chequeos de textos que cambiaron (margen en meses, metas, filas sin Madness, sello de Conceal en la explicación) se actualizaron.
  - `unity/layout-check.sh`: 60/60 combinaciones aprobadas. La primera corrida falló 4: con amenazas en todas las regiones, la tarjeta breve medía lo mismo que la plegada (la recuperación esperaba tres alturas distintas) y, a 844×390 táctil al 200 %, la franja del rito tapaba los recortes. Se corrigió quitando el titular de la tarjeta breve y de compacto, y la tira de tiempo en compacto.
  - Capturas a 1600×900 de `early`, `mid --select africa`, `late --select europe`, guía y talentos revisadas a ojo. Conteo en `mid --select africa`: de unos 70 a unos 40 números visibles.
  - Sin partida humana con esta build.
- **Medición pendiente:** en la próxima ronda, preguntar antes del final cuántos meses quedan para financiar el próximo sitio y comparar con la barra; registrar en qué mes se financia cada sitio frente a 0.9.3 (en 0.8.0 el primer sitio estuvo listo en los meses 157 y 149); y pedir a esa misma persona que la juegue otra vez y diga si sigue viendo «un quilombo».
- **Publicación (2026-12-07):** export WebGL de Unity 6000.3.25f1 desde una copia limpia de `e6673a5`, con la configuración de la ronda nueva. Upload `21188821`, `the-awakening-0.9.4-pilot.zip` (8.982.723 bytes), seleccionado como único archivo jugable en el navegador; la 0.9.3 (`20885765`) queda oculta como respaldo. La descripción de itch.io pasa a v0.9.4 con la nota «New in 0.9.4». El texto del juego sigue solo en inglés.
- **GTC:** build «The Awakening 0.9.4 · alignment-7 · Unity» y ronda «0.9.4 demo público · menos datos a la vista», con cierre el 2026-12-21. Se abrió en pausa y se habilitó tras el smoke alojado; al habilitarla se cerró la ronda 0.9.3 con 18 partidas. Mismas reglas y contrato que 0.9.3, así que los datos son comparables salvo por la interfaz.
- **Comprobaciones:** smoke local del ZIP (IDs de la ronda en los datos, almacenamiento escribible, ningún envío antes del consentimiento) y smoke alojado desde el iframe del CDN de itch.io (los seis archivos coinciden con el export, cero envíos antes del consentimiento, sin errores de consola). La página pública muestra v0.9.4. No se probó en un teléfono físico.

### 0.9.3 — Recortes de amenazas sin parpadeo

- **Commit:** `8db7d66` en `main`, exportada desde el mismo commit.
- **Motivo:** el usuario reportó parpadeo en los avisos de la izquierda. Los recortes de amenazas se reconstruían en cada refresco de la pantalla (cada mes del reloj, cada guardado) y las tarjetas nuevas nacían ocultas hasta el siguiente pase de layout, así que desaparecían al menos un cuadro por mes.
- **Cambios (solo interfaz; reglas, adaptador y textos sin cambios):**
  - `GameScreen.RebuildThreats` arma las tarjetas, compara una firma de lo que muestran (texto, tooltips, sellos habilitados, colores de acento) con la anterior y solo reemplaza las de pantalla si cambió algo. Un mes sin cambios en las amenazas ya no toca los recortes, y el sello bajo el puntero conserva su estado.
  - Cuando sí cambian, la alternativa que estaba en pantalla nace visible en vez de oculta; el pase de layout la confirma o cambia por otra.
- **Verificación:**
  - `UiChecks` suma dos comprobaciones en el bloque de amenaza acorralada: un refresco sin cambios conserva la misma tarjeta, y un refresco con plazo nuevo muestra la tarjeta reconstruida visible antes del pase de layout. El código anterior falla la primera, porque reemplazaba la tarjeta en cada refresco.
  - `dotnet test core-tests/Tests`: 310/310 pruebas aprobadas.
  - `unity/shots.sh … "start --check-ui 1"`: `UI_CHECKS_PASSED`, sin excepciones.
  - `unity/layout-check.sh`: 60/60 combinaciones aprobadas.
  - No se observó el reloj en marcha en pantalla ni hubo partida humana con esta build.
- **Medición pendiente:** confirmar en partida humana que los recortes ya no parpadean con el reloj en marcha, a velocidad 1 y 2.
- **Publicación (2026-11-27, 2026-11-28 UTC):** export WebGL de Unity 6000.3.25f1 desde una copia limpia de `8db7d66`, con la configuración de la ronda nueva. Upload `20885765`, `the-awakening-0.9.3-pilot.zip` (8.976.595 bytes), seleccionado como único archivo jugable en el navegador; la 0.9.2 (`20885069`) queda oculta como respaldo. La descripción de itch.io pasa a v0.9.3 con la nota «New in 0.9.3».
- **GTC:** build «The Awakening 0.9.3 · alignment-7 · Unity» y ronda «0.9.3 demo público · avisos sin parpadeo», con cierre el 2026-12-12. Se abrió en pausa y se habilitó tras el smoke alojado; al habilitarla se cerró la ronda 0.9.2 con 1 partida. Mismas reglas y contrato que 0.9.2, así que los datos son comparables salvo por la interfaz.
- **Comprobaciones:** smoke local del ZIP (IDs de la ronda en los datos, almacenamiento escribible, ningún envío antes del consentimiento) y smoke alojado desde el iframe del CDN de itch.io (los seis archivos coinciden con el export, cero envíos antes del consentimiento, sin errores de consola). La página pública muestra v0.9.3. No se probó en un teléfono físico.
- **Resultado de la ronda (leído el 2026-12-07, base para comparar con 0.9.4):** 18 partidas; no se sabe cuántas personas distintas hay detrás, y puede haber partidas del equipo.
  - 7 de 18 se fueron antes de jugar (mes ≤5, ninguna acción); 5 de esas 7 habían pasado la guía. 1 más dejó correr el reloj hasta el mes 120 sin hacer ninguna acción.
  - 10 de 18 llegaron al mes 160 o más. Victorias: 0 (tampoco hubo ninguna en las 7 partidas de 0.9.0–0.9.2). Finales: 5 rendidas, 2 por awareness, 2 por plazo y 1 sin terminar.
  - De esas 10, 4 no financiaron ningún sitio. Las otras 6 lo prepararon por primera vez en los meses 57, 85, 91, 146, 153 y 170. Solo 1 financió los tres (fácil, el tercero cerca del mes 156); llegó al rito y perdió por awareness en el mes 202.
  - Amenazas ignoradas hasta vencer: 100 de 266 en esas 10 partidas, 63 de ellas en una sola; sin esa partida, 37 de 193.
  - Tiempo real de juego de las 10: entre 7 y 65 minutos, con mediana cercana a 14.
  - La partida del 2026-12-05 (Middle East, normal, primer sitio en el mes 153, rendida en el 200) coincide con lo que contó la persona de Discord; es una inferencia, porque los datos no identifican a nadie.
  - Comentarios: 2, «Myfirs» y «My1s». En la build alojada de 0.9.4, el campo de semilla perdió los espacios en las dos pruebas y una «t». Los comentarios de fin de partida tenían el mismo defecto; causa y arreglo en 0.9.5.

### 0.9.2 — Contraste y tamaño del texto

- **Commits:** `6a6c718` (pase de legibilidad, Gemini 4 Neon) y `20496c8` (corrección de etiquetas del mapa y versión, Claude Opus 5.5), integrados en `main`; export desde `2908275`.
- **Motivo:** jugadores reportaron que el texto de la interfaz es muy difícil de leer. Medición previa sobre 0.9.1 (contraste WCAG de colores planos, sin contar el grano del papel): sobre papel sombreado, `Muted` 4,2:1, `Faint` 3,8:1 y los acentos de culto, peligro y advertencia entre 4,0 y 4,4:1, bajo el mínimo AA de 4,5:1. El texto atenuado (estampas deshabilitadas, botones del menú, crédito de inicio) bajaba a 2–3:1. Unas 55 etiquetas medían 9–13 px, casi todas en Courier Prime Regular o en la cursiva de Old Standard.
- **Cambios (solo interfaz; reglas, adaptador y textos sin cambios):**
  - Tintas sobre papel más oscuras con el mismo tono: `Text` `#19120a`, `Muted` `#423322`, `Faint` `#4a3b26`, `Cult` `#24421e`, `Danger` `#7a140d`, `Warn` `#5c3704`, `Omen` `#432864`. Todas superan 5:1 sobre papel sombreado; el texto principal, 9:1.
  - Tintas sobre fondo oscuro más claras: `LampDim` `#b8a78c`, `Brass` `#c9a55d`, `DangerBright` `#f06859` (de 4,1–4,6:1 a 5,7–6,4:1), `OmenBright` `#b69ce0`.
  - Lo no disponible o bloqueado se marca con cursiva, borde y sello; ya no se desvanece la tinta por debajo de 4,5:1.
  - Ningún texto bajo 12 px. Las etiquetas pequeñas de máquina de escribir pasan a Courier Prime Bold; las cursivas de detalle (amenazas, expediente, talentos) suben a 14 px (12 en pantallas compactas).
  - Mapa: los nombres de región van sobre una tira de papel, a tinta plena; los contadores de seguidores y los plazos de amenaza («5 MO») llevan una etiqueta de papel con borde de color; N, R'lyeh y sus coordenadas usan tintas claras con halo oscuro sobre el océano.
  - Grano del papel algo más suave detrás del texto (amplitud 0,08 → 0,055; manchas 0,12 → 0,09). Se conservan fuentes, marcos, versalitas y paleta de época.
- **Verificación:**
  - `dotnet test core-tests/Tests`: 310/310 pruebas aprobadas.
  - `unity/shots.sh … "start --check-ui 1"`: `UI_CHECKS_PASSED`.
  - `unity/layout-check.sh`: 60/60 combinaciones aprobadas tras la corrección de etiquetas.
  - Capturas a 1600×900 y 844×390 táctil comparadas con las de 0.9.1. El primer pase hacía desaparecer «North America» junto a las amenazas apiladas; `20496c8` lo corrige.
  - No hubo partida humana con esta build.
- **Medición pendiente:** confirmar con jugadores que el texto se lee bien sin pérdida de la identidad visual de 1908–1926.
- **Publicación (2026-11-27, 2026-11-28 UTC):** export WebGL de Unity 6000.3.25f1 desde una copia limpia de `2908275`, con la configuración de la ronda nueva. Upload `20885069`, `the-awakening-0.9.2-pilot.zip` (8.974.519 bytes), seleccionado como único archivo jugable en el navegador; la 0.9.1 (`20819226`) queda oculta como respaldo. La descripción de itch.io pasa a v0.9.2 con la nota «New in 0.9.2».
- **GTC:** build «The Awakening 0.9.2 · alignment-7 · Unity» y ronda «0.9.2 demo público · texto legible», con cierre el 2026-12-12. Se abrió en pausa y se habilitó tras el smoke alojado; al habilitarla se cerró la ronda 0.9.1 con 2 partidas. Mismas reglas y contrato que 0.9.1, así que los datos son comparables salvo por la interfaz.
- **Comprobaciones:** smoke local del ZIP (IDs de la ronda en los datos, almacenamiento escribible, ningún envío antes del consentimiento) y smoke alojado desde el iframe del CDN de itch.io (los seis archivos coinciden con el export, cero envíos antes del consentimiento, sin errores de consola). La página pública muestra v0.9.2. No se probó en un teléfono físico.

### 0.9.1 — Nombre de South America

- **Commit:** `54760ea`.
- **Cambio y motivo:** a pedido del usuario, la región aparece como «South America» en el mapa y el resto de la interfaz de Unity. Conserva la clave interna `latin_america`, las reglas y el adaptador de playtest.
- **Verificación:** `dotnet test core-tests/Tests --no-restore`: 310/310 pruebas aprobadas. Las trazas actuales solo actualizan el nombre visible; la comparación con el oráculo histórico de Godot adapta ese texto sin modificarlo. Se actualizó la comprobación de UI que esperaba el nombre anterior; no se ejecutó el player de Unity.

- **Publicación (2026-11-25):** export WebGL de Unity 6000.3.25f1 completado desde una copia de `54760ea`, con configuración de producción de la ronda nueva. Upload `20819226`, `the-awakening-0.9.1-web.zip` (8.556.082 bytes), seleccionado como único archivo jugable en el navegador. La 0.9.0 queda oculta y respaldada para restauración; no se borró.
- **GTC:** build «The Awakening 0.9.1 · alignment-7 · Unity» y ronda «0.9.1 demo público · South America», con cierre el 2026-12-07. Se preparó en pausa y se habilitó tras comprobar la publicación. Conserva el origen `https://html-classic.itch.zone`, las reglas y el contrato; usa identificadores nuevos para separar las versiones.
- **Comprobación del host:** página pública sin sesión con cabecera v0.9.1 y nota del nombre corregido; guardado de itch.io confirmado. Hashes SHA-256 del loader y de los datos, framework y WASM descomprimidos coinciden con el export. El HTML incluye la versión y la inyección habitual de itch.io. La revisión visual interactiva quedó limitada porque el navegador de automatización no produjo cuadros; no se repitió un playtest completo.

### 0.9.0 — Madness como recurso, respiro tras responder y Easy con margen

- **Commit:** integra en `main` las ramas `t3/madness-dreams-threat-grace` (`c93d5e4`), `t3/awakening-6-alignment-7` (`39f3021`) y `t3/surface-madness-ui` (`2692fdd`, merge `e6fc19b`).
  - La hicieron tres agentes: Claude Opus 5.5 (reglas y bot), GPT‑6.1 Sol (telemetría y Lab) y Gemini 4 Neon (interfaz). Claude integró y verificó.
- **Motivo:** dos partidas humanas con 0.8.0 (2026-11-22), una en Normal y otra en Easy, las dos con Harbinger.
  - El jugador se rindió en los meses 199 y 200 sin empezar el rito: no le alcanzaba para tener tres sitios listos. Sabía del límite de financiación del mes 188.
  - El Dread se fue en silenciar y no en sitios. En Easy la Influence no alcanzó para talentos: tomó uno y dejó cinco sellos sin usar.
  - Cinco amenazas ocultistas cayeron sobre regiones con sitio entre 2 y 12 meses después de contrarrestar o silenciar ahí. Con las dos respuestas en espera, solo quedaba dispersar, y cada dispersión frenó el sitio 8 meses.
  - Dreams of R'lyeh rindió 0 porque solo actuaba durante el rito.
  - El jugador señaló que Madness se mostraba pero no hacía nada: +4 % de reclutamiento y +0,01 de presión con 20 de Madness.
- **Reglas (`alignment-7`):**
  - **Madness como recurso regional (0–100):**
    - Manifestar suma +20 y sacrificar +10. Baja 1 por mes (antes 0,3).
    - Cada mes la región rinde Madness/20 de Dread, dentro del tope de Dread.
    - Un sitio en preparación gana Madness/100 meses extra por mes; con 50, un mes cada dos.
    - Precio: la presión de amenaza suma Madness/400 (antes /2000). Desde 50, las amenazas nuevas contra una célula oculta sin sitio son ocultistas y la región suma +0,05 de awareness mundial por mes.
  - **Dreams of R'lyeh rehecho:** los sacrificios dejan el doble de Madness, y cada mes cada región con 30 o más da +2 de Madness a cada vecina con célula. Durante el rito, cada sacrificio que deja tres sitios con apoyo adelanta el rito un mes, o dos donde la Madness es 30 o más.
  - **Respiro:** después de contrarrestar o silenciar, la región no recibe amenazas nuevas durante 5 meses.
  - **Dificultad:**
    - Normal: presión ×1,45 (antes ×1,0), para compensar el respiro; las amenazas por partida vuelven al nivel de `alignment-6`.
    - Hard: presión ×1,15 (antes ×1,25). Queda por debajo de Normal a propósito, porque con ×1,25 el culto público ganaba 2/48; Hard sigue siendo más difícil por sus sellos, recursos y avisos.
    - Easy: sitios de 20 meses (antes 24) y talentos de 30 + 20 por talento tomado.
    - Normal y Hard: el paso del costo de talentos baja de 30 a 25 (40, 65, 90…).
  - Las partidas sin terminar de `alignment-6` se retiran con aviso; los ajustes se conservan.
- **Playtest (`awakening-6`):**
  - `month_snapshot` suma `madness` (por región con culto), `madness_dread` y `quickened_sites`.
  - `action_performed` de `manifest` y `sacrifice` suma `madness_after`.
  - `threat_resolved` suma `grace_months` (0 salvo al contrarrestar o silenciar).
  - `first_site_ready` usa los meses de sitio de la dificultad, así que ahora también se emite en Easy.
  - Contrato en `GTC-page/gtc-web/contracts/playtests/awakening-6/` (migración `0013`). Los resúmenes del Lab muestran Madness media y máxima, Dread de Madness, sitios acelerados y respiros.
- **Interfaz:**
  - **Mapa:** las regiones con Madness muestran «MAD N%» y un tinte violeta; los sitios acelerados llevan un sello «>>».
  - **Libro mayor:** bajo el Dread, «+N/mo from Madness».
  - **Expediente de región:** una línea que dice qué hace la Madness ahí (Dread por mes, sitio más rápido, ocultistas, awareness), «Quiet for N months» durante el respiro y «Quickened by Madness» en la tarjeta del sitio.
  - **Acciones:** manifestar y sacrificar muestran la Madness que dejan; en el rito, sacrificar muestra si adelanta uno o dos meses.
  - Todos los textos de meses de sitio usan el valor de la dificultad.
- **Medición:**
  - `dotnet test core-tests/Tests`: 310/310, antes 271.
  - `UiChecks`: `UI_CHECKS_PASSED`, con Madness, respiro y sitios de 20 meses en Easy.
  - `unity/layout-check.sh`: 60/60.
  - GTC: 706 pruebas aprobadas y 16 omitidas por requerir PostgreSQL; playtests 165 aprobadas y 9 omitidas. Validador: 91 lotes válidos (12 exportados del juego real) y 175 rechazos comprobados.
  - **Bot, 48 semillas por política:**

    | Dificultad | `alignment-6` → `alignment-7` | early (Congregation) | late (Hidden hand) | terror (Harbinger, Madness) |
    | --- | --- | --- | --- | --- |
    | Normal | 80 → 83/144 | 22 → 27 | 31 → 35 | 27 → 21 |
    | Easy | 135 → 142/144 | 44 → 48 | 47 → 48 | 44 → 46 |
    | Hard | 17 → 47/144 | 0 → 4 | 14 → 31 | 3 → 12 |

    Con 144 semillas por política, Normal da 76, 107 y 65, unos 83 de 144.
  - **Remates en Normal:** The Great Procession en 32 partidas (27 ganadas), The world forgets en 22 (17), Dreams of R'lyeh en 25 con 110 meses de rito adelantados (21).
  - **Meses de sitio ganados por Madness** (total en 48 partidas, early/late/terror): Normal 112/1/87, Easy 92/0/448, Hard 94/2/84.
  - Todas las políticas del bot silencian solo hasta 50 de awareness antes del mes 200 (antes 75). La política terror sacrifica y manifiesta en las regiones de sus sitios.
- **Riesgos:**
  - El respiro es la palanca más fuerte de esta build: con 4 meses Normal daba 50/144 y con 6, 93/144.
  - Hard subió de 17 a 47/144; la política late gana casi lo mismo que en Normal (31 contra 35).
  - En Easy, la Madness de terror se dispara: Dread al tope y awareness mediana de 93.
  - Hidden hand sigue siendo la rama más fuerte para el bot.
  - Falta ver si los jugadores usan la Madness a propósito.
- **Qué mirar en esta ronda:**
  - Si el jugador manifiesta o sacrifica para subir la Madness cerca de sus sitios.
  - Cuántos meses de sitio da la Madness y cuántas amenazas ocultistas atrae.
  - Si el respiro evita las dispersiones encadenadas sobre los sitios.
  - Si Easy se siente fácil y si alcanza la Influence para talentos.
- **Límites:** sin jugadores externos ni teléfono físico todavía; las capturas son del ejecutable de desarrollo Linux.
- **GTC (2026-11-23 UTC):**
  - Primero se desplegó GTC `7a4ad57`, con el contrato `awakening-6`, el resumen del Lab y la migración `0013`.
  - Después se creó la build «The Awakening 0.9.0 · alignment-7 · Unity» (`73c0599`, adaptador `awakening-6`).
  - La ronda se abrió en pausa. Un lote real `awakening-6` respondió `503 collection_paused`, así que el contrato pasó la validación. La build se probó en el host y la ronda se habilitó; cierra el 2026-12-07.
  - La ronda 0.8.0 se cerró con 2 partidas, las que motivaron esta versión.
- **Publicación:**
  - Upload `20767533` en itch.io, único archivo jugable: `the-awakening-0.9.0-pilot.zip`, 9,0 MB, exportado desde un checkout limpio de `73c0599`.
  - Los archivos alojados son idénticos al export. La build arranca sin errores y no envía nada antes de que el jugador responda.
  - La página pasa a «Novedad de 0.9.0 / New in 0.9.0».

- **Apertura pública (2026-11-24):** por solicitud del usuario, itch.io pasa de Restricted con contraseña a Public. La descripción y el texto corto quedan solo en inglés, identifican la build como demo gratuito y conservan el aviso de participación opcional. Se mantiene el upload `20767533`, sin nueva build ni cambios de reglas o consentimiento. Acceso y texto verificados en sesión de incógnito, sin contraseña; no se repitió una prueba completa de gameplay. La ronda GTC existente conserva su nombre histórico de playtest por invitación; distinguir sus partidas anteriores y posteriores a la apertura pública. Texto en [itch-page.md](itch-page.md).

### 0.8.0 — remates que cambian la partida, rito detenido visible y Normal más exigente

- **Commit:** `a72528e`. Integra en `main` las ramas `t3/alignment-6-ruleset-bot`, `t3/awakening-5-game-telemetry` y `t3/talent-ui-capstones-rite`.
  - La hicieron tres agentes: Claude Opus 5.5 (reglas y bot), GPT‑6.1 Sol (telemetría y Lab) y Gemini 4 Neon (interfaz).
  - Neon se detuvo antes de verificar. Claude guardó su trabajo, lo integró, corrigió un desborde del libro mayor en teléfono y lo verificó.
- **Motivo:** primera partida humana con 0.7.0 (2026-11-22, Normal). La ganó en el mes 220 con Congregation y gastó toda la Influence.
  - El jugador dijo que fue fácil, pero que se sintió mucho mejor que 0.6.0.
  - Eligió Martyrs para probarlo, y no le dio nada.
  - No entendió que dispersar durante el rito lo detenía; eso le costó unos 8 meses.
  - Pidió que el último nodo del árbol cambiara más la partida.
- **Reglas (`alignment-6`):**
  - **Remates nuevos:**
    - **The Great Procession:** con 5 o más regiones públicas al iniciar el rito, este dura 8 meses en vez de 12. Mientras dura, suma +0,3 de awareness por región pública y por mes, y no se puede ocultar.
    - **The world forgets:** se invoca una vez por partida y no cuesta Influence. Baja 25 de awareness y cancela todas las amenazas, pero todas las células quedan dispersas 6 meses y el rito se detiene.
    - **Dreams of R'lyeh:** durante el rito, cada sacrificio que deja tres sitios con apoyo adelanta un mes y suma +2 de awareness.
  - **Remates retirados:** salen A faith among faiths, Bought press y Offerings to the deep. El efecto de A faith among faiths pasa a Open worship, solo para los seguidores públicos.
  - **Rendimiento por talento:** `TalentYield` acumula lo que dio cada talento en la partida.
  - **Rito como dato:** `Forecast.Rite` informa el progreso, la duración requerida y los bloqueos (`scattered`, `unsupported`, `dormant`, `destroyed`, `unprepared`). El riesgo de dispersar o sacrificar durante el rito avisa que el rito se detiene.
  - **Dificultad:**
    - Normal: el paso de Bury sube de 25 a 35.
    - Desde el mes 100, cada tirada de amenaza suma +0,05 de presión.
    - Desde el mes 200, la caza de sitios sube a +0,6.
    - Easy: presión ×1,0 (antes ×0,75) y pérdida por amenaza oculta de 5 meses (antes 4).
  - Las partidas sin terminar de `alignment-5` se retiran con aviso; los ajustes se conservan.
- **Playtest (`awakening-5`):**
  - `capstone_invoked`.
  - `rite_month`, uno por mes de rito, con progreso, duración requerida, avance y bloqueos.
  - `yields` en `month_snapshot`.
  - `required` en `awakening_started`.
  - `rite_advanced` en los sacrificios durante el rito.
  - `threat_resolved` con la respuesta `forgotten` para las amenazas que cancela The world forgets; se quita `offering`.
  - Contrato en `GTC-page/gtc-web/contracts/playtests/awakening-5/` (migración `0012`).
- **Interfaz:**
  - **Remates destacados en el árbol**, con su condición, su costo y su efecto.
  - **The world forgets:** se invoca desde el árbol, con confirmación que muestra el riesgo. En escritorio también tiene acceso rápido en el libro mayor; en teléfono, el libro mayor avisa «INVOKE READY».
  - **Rendimiento:** cada talento tomado muestra lo que dio, por ejemplo «+184 followers so far».
  - **Rito:** la banda muestra «RITE HALTED · N of 12 months» con la causa de cada sitio. El botón del rito anuncia la Procesión cuando se cumple.
- **Medición:**
  - `dotnet test core-tests/Tests`: 271/271, antes 225.
  - `UiChecks`: `UI_CHECKS_PASSED`, con remates, rendimiento, The world forgets, rito detenido y Dreams of R'lyeh.
  - `unity/layout-check.sh`: 60/60.
  - GTC: 155 pruebas aprobadas y 9 omitidas por requerir PostgreSQL. Validador del contrato: 72 lotes válidos y 110 rechazos comprobados.
  - **Bot, 48 semillas por política:**

    | Dificultad | `alignment-5` → `alignment-6` | early (Congregation) | late (Hidden hand) | terror (Harbinger) |
    | --- | --- | --- | --- | --- |
    | Normal | 95 → 80/144 | 29 → 22 | 38 → 31 | 28 → 27 |
    | Easy | 143 → 135/144 | 48 → 44 | 48 → 47 | 47 → 44 |
    | Hard | 17 → 17/144 | 0 → 0 | 10 → 14 | 7 → 3 |

    Con 144 semillas por política, Normal da 70, 102 y 74, unos 82 de 144.
  - **Uso de los remates en Normal:**

    | Remate | Partidas que lo usaron | Ganadas |
    | --- | --- | --- |
    | The Great Procession | 36 | 22 |
    | The world forgets | 39 | 26 |
    | Dreams of R'lyeh | 32 (157 meses adelantados) | 27 |
- **Riesgos:**
  - Hidden hand sigue siendo la rama más fuerte.
  - Hard tiene una sola estrategia viable: el culto público gana 0/48.
  - La Procesión casi no pierde por awareness; su costo real son las redadas.
  - Martyrs, Mute witnesses y Contingency no tienen una política de bot que los recorra.
- **Qué mirar en esta ronda:**
  - Qué remate se toma y cuándo se usa.
  - Meses de rito detenido y sus causas.
  - Rendimiento de cada talento.
  - Si Normal deja de sentirse fácil.
  - Pregunta: «¿el remate cambió tu plan?».
- **Límites:** sin jugadores externos ni teléfono físico todavía; las capturas son del ejecutable de desarrollo Linux.
- **GTC (2026-11-22 UTC):**
  - Primero se desplegó GTC `0598d2d`, con el contrato `awakening-5`, el resumen del Lab y la migración `0012`.
  - Después se creó la build «The Awakening 0.8.0 · alignment-6 · Unity» (`ee5509c`, adaptador `awakening-5`).
  - La ronda se abrió en pausa. Un lote real `awakening-5` respondió `503 collection_paused`, así que el contrato pasó la validación. La build se probó en el host y la ronda se habilitó; cierra el 2026-12-06.
  - La ronda 0.7.0 se cerró con 1 partida, la que motivó esta versión.
- **Publicación:**
  - Upload `20729497` en itch.io, único archivo jugable: `the-awakening-0.8.0-pilot.zip`, 9,0 MB, exportado desde un checkout limpio de `ee5509c`.
  - Los archivos alojados son idénticos al export. La build arranca sin errores y no envía nada antes de que el jugador responda.
  - La página pasa a «Novedad de 0.8.0 / New in 0.8.0».

### 0.7.0 — árbol de talentos, enterrar el registro y recuperar sitios

- **Commit:** `9a3055e`, ramas `t3/alignment-five-ruleset`, `t3/emit-awakening-4-telemetry` y `t3/talent-tree-interface` integradas en `main`. La hicieron tres agentes: Claude Opus 5.5 (reglas y bot), GPT‑6.1 Sol (telemetría y Lab) y Gemini 4 Neon (interfaz). Claude integró y revisó.
- **Motivo:** primera partida humana con 0.6.0 (2026-11-21, normal). Se perdió por awareness mundial en el mes 215 con el rito en marcha, que terminaba en el 217:
  - una amenaza oculta ignorada en el mes 185, cuando solo se podía dispersar, quitó 6 meses al tercer sitio, y sin esa pérdida la partida se ganaba;
  - terminó con unos 700 de Influence sin gastar.

  El jugador dijo que no tenía en qué gastar, que la awareness solo bajaba ocultando y que un error le costó la partida. Se suman las decisiones del usuario: un árbol dentro de cada partida que no se completa en una sola, efecto para Mysticism y modos de dificultad que obliguen a pensar.
- **Reglas (`alignment-5`):**
  - **Árbol de talentos**, en lugar de la doctrina:
    - Tres ramas, Congregation, Hidden hand y Harbinger, de 4 nodos cada una: raíz, dos medios excluyentes y remate. La raíz conserva el efecto de la doctrina anterior.
    - Los sellos se abren por tiempo: 5 en Normal, 6 en Easy y 4 en Hard.
    - Cada nodo cuesta más Influence que el anterior: 40, 70, 100, 130 y 160.
    - No hay reespecialización. Detalle de los nodos en `docs/gdd/02_Game_Design/Experiencia_y_loops.md`.
  - **Bury the record** (`bury`):
    - −5 de awareness mundial (−8 con Bought press).
    - Cuesta 50 de Influence más un paso por cada uso anterior: 15 en Easy, 25 en Normal y 40 en Hard.
    - +8 de exposición local y 6 meses de descanso en esa región.
    - No comparte el descanso mundial de ocultar.
  - **Restore the site** (`restore`):
    - Devuelve la mitad, redondeando hacia arriba, de los meses que quitó la última amenaza oculta ignorada; todos con Contingency.
    - Cuesta 30 de Influence por mes y suma +10 de exposición.
  - **`Threats.Options` y `Threats.Cornered`:** las respuestas posibles y por qué faltan las demás, desde que aparece la amenaza.
  - **Mysticism:** manifestar genera `8 × (1 − (m − 50)/100)` de awareness y convierte × `(1 + (m − 50)/100)`. Va de 6 de awareness en África a 10 en Europa.
  - **Por dificultad:** sellos y sus meses, pérdida por amenaza oculta (4 en Easy y 6 en el resto), paso de bury y descanso de ocultar (9 meses en Hard).
  - **Caza de sitios:** desde el mes 200 sube de +0,15 a +0,3 por tirada. Sin ese cambio, el árbol dejaba el bot en 111/144.
  - Las partidas sin terminar de `alignment-4` se retiran con aviso; los ajustes se conservan.
- **Playtest (`awakening-4`):**
  - Sale `doctrine_selected` y entra `talent_taken` (talento, rama, tier, sello y gasto).
  - `action_performed` acepta `bury` y `restore`.
  - `threat_spawned` suma las respuestas legales al aparecer y `cornered`.
  - `threat_resolved` suma la respuesta `offering`, para la amenaza que termina un sacrificio con Offerings to the deep.
  - `month_snapshot` suma talentos, sellos sin usar y usos de bury.
  - Contrato en `GTC-page/gtc-web/contracts/playtests/awakening-4/`. El Lab resume ramas, sellos sin usar, bury, restore y amenazas acorraladas (migración `0011`).
- **Interfaz:**
  - **Hoja «Talents of the Cult»:** sellos (gastados, sin usar y futuros con fecha), precio del próximo nodo y estado de cada nodo, con la razón de exclusión o bloqueo. En teléfono se organiza en pestañas por rama.
  - **Botón Talents** en el libro mayor, con el aviso «N SEALS UNBROKEN», y tecla T.
  - **Bury the record** en CULT. **Restore the site** en RITES, que se destaca cuando hay meses recuperables.
  - **Amenazas:** el recorte y la ficha muestran cada respuesta con su costo o su bloqueo, y la marca «CORNERED · ONLY SCATTER OR ENDURE».
  - **Mysticism:** el expediente y la colocación muestran su efecto en una línea.
  - **Inicio:** la pantalla muestra la regla de cada dificultad.
- **Medición:**
  - `dotnet test core-tests/Tests`: 225/225, antes 184.
  - `UiChecks`: `UI_CHECKS_PASSED`. `unity/layout-check.sh`: 60/60.
  - **Bot, 48 semillas por política** (`dotnet run --project core-tests/Tools -- measure --seeds=48`):

    | Dificultad | Victorias (`alignment-4` → `alignment-5`) | early (Congregation, culto público) | late (Hidden hand) | terror (Harbinger) |
    | --- | --- | --- | --- | --- |
    | Normal | 80 → 95/144 | 5 → 29 | 45 → 38 | 30 → 28 |
    | Easy | 111 → 143/144 | — | — | — |
    | Hard | 27 → 17/144 | 0 | — | — |

  - GTC: 141 pruebas y 9 omitidas por requerir PostgreSQL. El validador del contrato acepta 33 lotes válidos y comprueba 69 rechazos.
- **Riesgos:**
  - Easy es casi siempre victoria para el bot. Hard tiene una sola estrategia fuerte: el culto público no gana.
  - Ninguna política del bot recorre Mute witnesses, Martyrs ni Sleeper cells; esos nodos solo están cubiertos por pruebas unitarias.
  - La caza +0,3 endurece el final para todos.
- **Qué mirar en esta ronda:**
  - Reparto de ramas y nodos.
  - Meses con sellos sin usar (mediana menor a 12).
  - Influence al final de las partidas (objetivo: que no sobren cientos).
  - Usos de bury y restore.
  - Amenazas acorraladas y cuántas se ignoran.
  - Causas de derrota.
  - Pregunta: «¿qué descartaste?».
- **Límites:** sin prueba con personas ni en teléfono físico todavía; las capturas son del ejecutable de desarrollo Linux.
- **GTC (2026-11-22 UTC):**
  - Primero se desplegó GTC `1fe2ee5`, con el contrato `awakening-4`, el resumen del Lab y la migración `0011`.
  - Después se creó la build «The Awakening 0.7.0 · alignment-5 · Unity» (`f253981`, adaptador `awakening-4`) con su resumen en «cambios de esta build».
  - La ronda se abrió en pausa. Con la pausa activa, un lote real `awakening-4` exportado del juego respondió `503 collection_paused`, así que el contrato pasó la validación. La build se probó en el host y la ronda se habilitó; cierra el 2026-12-06.
  - La ronda 0.6.0 se cerró con 1 partida, la que motivó esta versión.
- **Publicación:**
  - Upload `20727549` en itch.io, único archivo jugable: `the-awakening-0.7.0-pilot.zip`, 8,9 MB, exportado desde un checkout limpio de `f253981`.
  - Los archivos alojados son idénticos al export. La build arranca sin errores de consola, no envía nada antes de que el jugador responda y el guardado queda listo.
  - La página pasa a «Novedad de 0.7.0 / New in 0.7.0», con el árbol, bury y restore, y los talentos entre los datos que se envían.

### 0.6.0 — ocultar con plazo, margen del rito y primera partida guiada

- **Commit:** `675e2a7`, rama `t3/release-0.6.0` integrada en `main`. La hicieron tres agentes en paralelo: Claude Opus 5.5 (reglas), GPT‑6.1 Sol (telemetría y Lab) y Gemini 4 Neon (interfaz, en dos pasadas). Claude integró y revisó.
- **Motivo:** la revisión de gameplay del 2026-11-20 (siete revisores, síntesis fuera del repo) coincidió en tres problemas:
  - ocultar en ráfagas de 5 a 8 regiones en un mismo mes borraba la awareness;
  - el jugador no veía cuándo el rito dejaba de caber;
  - el Lab no registraba amenazas ni recursos a lo largo de la partida.

  Se suman las decisiones del usuario del 2026-11-21: cerrar la partida cuando el rito ya no cabe, no abrumar en Easy, y explicar las pestañas, que es el único comentario recibido de un jugador.
- **Reglas (`alignment-4`):**
  - Ocultar sigue siendo regional: −25 de exposición local y 12 meses de cooldown por región.
  - Su −3 de awareness mundial ahora descansa 6 meses en todas las regiones (`Balance.ConcealWorldMonths`). Mientras descansa, ocultar cuesta 20 de Influence y solo limpia la exposición local.
  - Con awareness en 0 no gasta el efecto mundial.
  - El jugador puede cerrar la partida como derrota cuando el rito ya no puede completarse y aún no empezó (`GameEngine.CanConcede`/`Concede`, `ResultCode = "conceded"`).
  - Cada final guarda su causa en `ResultCode`.
  - Las partidas sin terminar de `alignment-3` se retiran con aviso; los ajustes se conservan.
- **Playtest (`awakening-3`):** eventos nuevos:
  - `threat_spawned`;
  - `threat_resolved`, con la respuesta (incluida `ignored`), las respuestas legales en ese momento y las pérdidas;
  - `month_snapshot` cada 12 meses (awareness, Influence, Dread, seguidores, células y sitios financiados y listos);
  - `speed_changed`.

  `run_finished` informa la causa exacta (`awakened`, `world_awareness`, `deadline`, `conceded`). Contrato en `GTC-page/gtc-web/contracts/playtests/awakening-3/`; el Lab resume amenazas por respuesta, curva de awareness, velocidad y causa de cierre (migración `0010`, sin transformar datos).
- **Interfaz:**
  - **Margen del rito:** una banda en la franja del pronóstico muestra la fecha más temprana y la última para iniciar el rito y el margen en meses, con fichas por sitio (seguidores, meses, dispersión, apoyo) y el Dread sobre 100. Se vuelve más visible cuando el margen se achica. Cuando el rito ya no cabe, avisa «The stars will pass without you» con la causa y ofrece «LET THE STARS PASS», con confirmación.
  - **Ocultar:** su fila muestra «GLOBAL EFFECT IN N MO» mientras el efecto mundial descansa.
  - **Primera partida:**
    - Nota con las cifras reales de la primera decisión económica.
    - Explicación de CULT, RITES y OMENS la primera vez que se abre un expediente.
    - Cuatro metas con fecha que se pueden ocultar desde el menú.
    - El subtítulo de colocación ya no empuja a empezar en una región chica.
  - **Final:** un hecho fechado que explica el resultado y «Try this world again», con la misma semilla y dificultad.
- **Medición:**
  - `dotnet test core-tests/Tests`: 184/184, antes 154.
  - Bot, Normal, 48 semillas por política (`dotnet run --project core-tests/Tools -- measure --seeds=48`): victorias de 103/144 con `alignment-3` a 80/144 con `alignment-4`.
    - Por política: early de 21 a 5, late de 48 a 45, hub de 34 a 30.
    - Con 4 meses serían 86/144; se quedó en 6 porque 80 cumple el umbral acordado.
    - **Riesgo:** la estrategia de culto público (early) casi deja de ganar, y bajar el plazo no la arregla (8/48 con 4 meses). Revisar con datos de jugadores antes de 0.7.0.
  - Las goldens de Godot (`alignment-3`) siguen intactas. Hay goldens nuevas para `alignment-4` y una prueba exige que coincidan con las viejas hasta el primer ocultamiento con el efecto mundial en reposo.
  - `UiChecks`: `UI_CHECKS_PASSED`. `unity/layout-check.sh`: 60/60.
  - GTC: 121 pruebas aprobadas y 9 omitidas por requerir PostgreSQL. Validador del contrato: 23 lotes válidos y 42 rechazos comprobados.
- **Qué mirar en esta ronda:**
  - Meses con 4 o más ocultamientos (objetivo 0).
  - Ocultar por debajo del 15 % de las acciones.
  - Awareness final de las victorias entre 35 y 75.
  - Órdenes después del mes 212 sin rito iniciado (objetivo 0).
  - Cuántas partidas se cierran con «LET THE STARS PASS».
  - Abandonos antes del mes 24.
- **Límites:** sin prueba con personas ni en teléfono físico todavía; las capturas son del ejecutable de desarrollo Linux. Mysticism sigue sin efecto: se diseña con el árbol en 0.7.0.
- **GTC (2026-11-21 UTC):**
  - Primero se desplegó GTC `01460a4`, con el contrato `awakening-3`, el resumen del Lab y la migración `0010`.
  - Después se creó la build «The Awakening 0.6.0 · alignment-4 · Unity» (`68b0249`, adaptador `awakening-3`) con su resumen en «cambios de esta build».
  - La ronda se abrió en pausa. Con la pausa activa, un lote de ejemplo `awakening-3` enviado a producción respondió `503 collection_paused`: el contrato pasó la validación del esquema, que corre antes que la pausa. La build se probó en el host y la ronda se habilitó; cierra el 2026-12-05.
  - La ronda 0.5.2 se cerró sin partidas recibidas.
- **Publicación:**
  - Upload `20723516` en itch.io, único archivo jugable: `the-awakening-0.6.0-pilot.zip`, 8,9 MB, exportado desde un checkout limpio de `68b0249`.
  - Los archivos alojados son idénticos al export, y la configuración descomprimida tiene los IDs de la ronda nueva. La build arranca sin errores de consola, sin enviar nada antes de responder y con el guardado listo.
  - La página pasa a «Novedad de 0.6.0 / New in 0.6.0», con duración de 15–30 minutos, la regla nueva de ocultar y los datos nuevos que se envían: amenazas y una foto anual de recursos.

### 0.5.2 — botones con su propia tinta al tocarlos

- **Commit:** `880e836`.
- **Motivo:** al probar 0.5.1 en un teléfono, el botón «Perform» quedó gris azulado con el texto casi invisible después de tocarlo. El tema por defecto de Unity colorea los botones con `:hover:enabled` y `:active:enabled`, reglas más específicas que las del juego (`:hover`, `:active`), así que al pasar el cursor o el dedo se veía el gris de Unity (#D1D1D1 al pasar, #959595 al pulsar). Venía desde 0.5.0; en teléfono se nota más porque el toque deja el estado de hover puesto.
- **Reglas y playtest:** sin cambios (`alignment-3`, `awakening-2`).
- **Interfaz:**
  - Todas las reglas de hover y pulsación de botones, sellos, filas de acciones, pestañas y enlaces repiten `:enabled` (y `:hover:active:enabled`), y conservan las tintas de papel del juego. La pestaña abierta y el botón activo mantienen su color aunque se toquen.
  - Courier Prime e IM Fell no tienen flechas: «Scroll ↓/↑» se veía como un hueco. Ahora dice «Scroll down · more case notes» y «Scroll up · actions and case notes», y la tarjeta plegada de amenaza dice «Tap for responses» / «Inspect responses».
- **Medición:**
  - `UiChecks` simula hover y pulsación sobre botón, botón principal, sello, enlace, fila y pestaña, y falla si el color no es el del juego. Antes del arreglo falló en el primer botón (hover #D1D1D1); después pasa: `UI_CHECKS_PASSED`.
  - `unity/layout-check.sh` con `LAYOUT_JOBS=4`: 60/60 combinaciones aprobadas, todas a la resolución pedida. Pruebas de reglas sin tocar (`Core/` no cambia).
- **GTC (2026-11-19 UTC):** build «The Awakening 0.5.2 · alignment-3 · Unity» (`880e836`, adaptador `awakening-2`) con su resumen en «cambios de esta build». Ronda nueva, abierta en pausa, probada en el host y habilitada; cierra el 2026-12-03. La ronda 0.5.1 se cerró con 1 partida recibida, que se conserva aparte.
- **Publicación:** upload `20654890` en itch.io como único archivo jugable (`the-awakening-0.5.2-pilot.zip`, 8,9 MB, exportado desde un checkout limpio de `880e836`). Los archivos alojados son idénticos al export, la configuración descomprimida tiene los IDs de la ronda nueva y la build arranca sin errores de consola, sin enviar nada antes de responder y con el guardado listo. La página pasa a «Novedad de 0.5.2 / New in 0.5.2».
- **Límites:** la prueba usa eventos de puntero sintéticos en el ejecutable de desarrollo Linux; el toque real en teléfono queda por confirmar en un teléfono con esta build.

### 0.5.1 — tinta legible y expedientes sin recortes

- **Commit:** `e1d5441` (rama `t3/ui-glitches-051`, integrada en `main`). Corrección hecha por Codex (`gpt-6.1-sol`) en dos pasadas, con revisión de Claude entre ambas.
- **Motivo:** corregir los fallos de legibilidad y superposición vistos en las capturas de la build de desarrollo 0.5.0. El papel de época debe dejar claros los precios, plazos y amenazas, también en teléfono.
- **Motor:** Unity 6000.3.25f1 (6.3 LTS), UI Toolkit; sin paquetes ni generadores de texto experimentales.
- **Reglas y playtest:** sin cambios (`alignment-3`, `awakening-2`); no se modifica `Core/`.
- **Interfaz:**
  - Nombres y cuentas atrás del mapa con una copia de papel detrás de la tinta; solo la copia posterior lleva contorno SDF, por lo que el trazo de las letras conserva su grosor. Los seguidores usan fichas de papel opaco y verde oscuro, legibles sobre tierra, territorios del culto y mar. La región seleccionada o bajo el puntero recupera tinta plena y un subrayado; los demás nombres conservan opacidad 0,86. Los plazos se separan de su marcador. Las etiquetas esquivan los avisos visibles y quedan dentro de la vista del mapa; al ampliar, no se muestran nombres de regiones cuyo ancla ya está fuera de la vista. Si no hay espacio cercano, la etiqueta espera hasta mover el mapa o cerrar el aviso, para conservar su asociación geográfica.
  - La columna muestra hasta dos amenazas completas en escritorio y una en el diseño compacto, con «+N more threats · review» para recorrer las restantes. En cada pasada de layout mide tres alternativas independientes (dos completas, una completa y una breve), consulta el modo compacto vigente y elige la más detallada que cabe. Recupera el detalle cuando vuelve el espacio, sin conservar la degradación anterior ni alternar entre cuadros. La tarjeta breve remite a las respuestas del expediente. Los bloqueos de sus respuestas se leen junto al sello.
  - El pronóstico ocupa una franja reservada sobre el libro mayor, fuera del centro del mapa, y se oculta por completo al abrir una hoja modal. «site/sites» concuerda con la cantidad en la presentación, sin cambiar el texto del motor.
  - Los botones y los titulares con cifras usan Old Standard o Courier Prime. Las compras y respuestas no disponibles pierden el relleno activo y conservan tinta legible y el motivo del bloqueo; el botón de doctrina sigue permitiendo inspeccionar las opciones.
  - El expediente conserva estadísticas y People en un pie estable en escritorio; en compacto se desplaza con una barra ancha y una indicación explícita de que quedan notas. La leyenda usa menos espacio y cabe en una fila cuando hay ancho suficiente.
  - Influence, Dread y Followers comparten las mismas alturas de línea. Durante la alineación, la crónica cede su espacio al botón del rito; su texto completo sigue disponible en la hoja Chronicle. El ticker se limita a dos líneas (42 unidades): conserva la entrada completa si cabe, o muestra su primera frase y, si hace falta, una forma más corta cortada entre palabras. El texto completo queda en el tooltip y en Chronicle; no se agrega una elipsis automática ni se permite que crezca fuera del libro mayor.
  - Se atenúan las manchas grandes del papel y se declara un favicon SVG propio en la plantilla WebGL.
- **Medición:**
  - `dotnet test core-tests/Tests`: 154 pruebas aprobadas, 0 fallidas y 0 omitidas; reglas sin cambios.
  - `unity/shots.sh` con `--check-ui 1`: `UI_CHECKS_PASSED` (inicio, Continue, hojas, reloj, foco, participación, ajustes, doctrina, abandonar y finales).
  - `unity/layout-check.sh`, reutilizando la build final de desarrollo y con `LAYOUT_JOBS=4`: 60/60 combinaciones aprobadas. Cinco escenarios (early, mid, late, alignment y awakening), normales y cargados, en los seis perfiles de 1600×900, 1280×720 al 130 %, 1600×900 al 160 % táctil y 844×390 al 100, 160 y 200 % táctil. El arnés comprueba etiquetas contra avisos y límites del mapa, tarjetas recortadas y pronóstico visible con una hoja modal abierta. Comprueba el propio libro mayor contra su franja reservada y cada contenido contra los límites de la barra, usando la entrada real más larga de cada escenario; las amenazas adicionales de crowd se generan con Director.ScheduleThreat para producir también su crónica real.
  - Segunda revisión: capturas nuevas de mid/Africa, late/crowd, explicación de recruit/Africa y alignment, tanto a 1600×900 como a 844×390 con táctil y escala 160 %, más alineación sin modal en teléfono y una captura de late/crowd con geometría registrada en escritorio. Las cuentas 152 (West Asia) y 143 (Oceania) vuelven a leerse; South Asia conserva contraste sobre el mar en late/crowd. Sin excepciones en las capturas.
  - Regresión de recuperación: cambia la altura real del lienzo y verifica dos completas → una completa → breve → una completa → dos completas, con 12 cuadros de estabilización y 12 cuadros de comprobación por paso. En late/crowd de escritorio, alturas de 540/287/190 unidades; pasa con espacios disponibles de 560/414/239/414/560 unidades. La entrada real más larga de ese escenario tiene 221 caracteres; el máximo observado en la matriz es 222. El ticker conserva el texto completo en el tooltip. Una combinación de teléfono se repitió sola porque el gestor de ventanas había reducido su altura a 353 píxeles; se exige 844×390 en la verificación final de perfiles.
- **GTC (2026-11-19 UTC):** build «The Awakening 0.5.1 · alignment-3 · Unity» (`e1d5441`, adaptador `awakening-2`) con su resumen en «cambios de esta build». Ronda nueva, abierta en pausa, probada en el host y habilitada; cierra el 2026-12-03. La ronda 0.5.0 se cerró con 1 partida recibida, que se conserva aparte: misma regla, interfaz distinta.
- **Publicación:** upload `20654281` en itch.io como único archivo jugable (`the-awakening-0.5.1-pilot.zip`, 8,9 MB, exportado desde un checkout limpio de `e1d5441`). Los archivos alojados, incluido `favicon.svg`, son idénticos al export; en `index.html` solo se suma el script que inyecta itch.io. La build arranca sin errores de consola (ya no hay 404 de `favicon.ico`), sin enviar nada antes de responder y con el guardado listo. La página suma «Novedad de 0.5.1 / New in 0.5.1» y pide avisar si algo se ve tapado, cortado o difícil de leer.
- **Comprobación de IDs:** Unity comprime el `.data` con LZ4, así que buscar los IDs como texto puede fallar aunque estén (el `build_id` de 0.5.1 quedó partido por una referencia de LZ4). Desde 0.5.1 los scripts de exportación y de prueba descomprimen la configuración y la comparan entera.
- **Límites:** sin prueba en teléfono físico ni con personas todavía; las capturas de revisión son del ejecutable de desarrollo Linux.

### 0.5.0 — el mismo juego en Unity 6.3 LTS

- **Motivo:** mantener la build web para itch.io y preparar un ejecutable de escritorio para Steam (decisión del 2026-11-17). El desarrollo de reglas quedó congelado durante el port. Plan en [docs/unity/plan-migracion.md](../unity/plan-migracion.md).
- **Motor:** Unity 6000.3.25f1 (6.3 LTS), C#, UI Toolkit; WebGL con IL2CPP y WebAssembly 2023, sin compresión propia (itch.io comprime al servir). El juego vive en `unity/`; `godot/` queda como referencia y la rama `godot` conserva la 0.4.0. Reglas en `unity/Assets/Awakening/Core/`, sin dependencias de Unity, probadas con `dotnet`.
- **Reglas:** sin cambios (`alignment-3`). Las diez trazas grabadas reproducen estado, vistas previas, resultados, valores derivados y textos idénticos a Godot, también con la cultura del sistema en `es-CL`. El bot da las mismas victorias: con 24 seeds, 48/72 (early 9, late 24, hub 15) y las mismas medianas.
- **Interfaz:** misma composición, textos y comportamiento que 0.4.0, rehechos en UI Toolkit:
  - El mapa se dibuja con `Painter2D`, y el grano del papel y la luz de la lámpara se generan en código.
  - Los tooltips son propios, porque UI Toolkit no los muestra fuera del editor.
  - Diferencias conocidas: métrica de fuentes y textura del papel ligeramente distintas. El lector de pantalla de escritorio (`accessibility_name` en Godot) no tiene equivalente todavía.
  - El navegador pide `favicon.ico` y recibe 404, porque la plantilla no declara ícono. Es inofensivo; se corrige en la próxima build.
- **Guardados:** mismo sobre `save-v2`, en la misma base IndexedDB y clave que la build Godot. Quien jugó 0.4.0 en el navegador conserva partida, ajustes, tutorial, consentimiento y registros pendientes. Comprobado sembrando un guardado real de Godot.
- **Playtest:** mismo adaptador `awakening-2`, mismos eventos, misma política de reloj y mismo flujo de consentimiento. La lógica de emisión de `main.gd` vive ahora en `GameSession` (Core) con pruebas propias:
  - Las trazas jugadas por los comandos reales emiten el gasto exacto del motor.
  - 33 lotes sellados validan contra el esquema.
  - De punta a punta contra un receptor GTC local (PostgreSQL desechable, HTTPS), los lotes llegan con `201`, la secuencia es contigua y la reanudación tras recargar abre una segunda sesión con su `capture_gap`, como en Godot.
  - El port corrigió tres diferencias del primer controlador frente a Godot: elegir la velocidad actual ya no cuenta como cambio, el recorte de la semilla es igual a `strip_edges` y el tiempo se acumula en `double`.
- **Medición de carga (emulación de teléfono, gzip local, primera visita):**

  | Build | Descarga | 12 Mbps | 4 Mbps |
  | --- | --- | --- | --- |
  | Godot 0.4.0 | 6,94 MB | 8,1–8,7 s | 17,1 s |
  | Unity 0.5.0 | 9,03 MB | 7,1–7,3 s | 19,1 s |

  En itch.io la 0.5.0 transfiere 9,7 MB frente a 7,2 MB de la 0.4.0. Sin teléfono físico.
- **Tests y chequeos:**
  - 154 pruebas `dotnet` y 1 EditMode.
  - `--check-ui` aprobado: inicio, Continue, todas las hojas, reloj, foco, participación, ajustes, doctrina, abandonar y finales.
  - Chequeo de layout 60/60 en los perfiles de 0.4.0; corrigió tres desbordes del libro mayor.
  - 23 pares de capturas Godot/Unity.
  - Detalle en [docs/unity/verificacion.md](../unity/verificacion.md).
- **GTC (2026-11-18 UTC):** build «The Awakening 0.5.0 · alignment-3 · Unity» (`a25f916`, adaptador `awakening-2`) con su resumen en «cambios de esta build». Ronda nueva, abierta en pausa, probada en el host y habilitada; cierra el 2026-12-02. Con la ronda en pausa, el Lab de producción aceptó el contrato de un lote generado por la sesión de Unity (`collection_paused`, sin guardar nada) y rechazó el mismo lote declarado `awakening-1` con `scatter` (`schema_invalid`). La ronda 0.4.0 se cerró con 1 partida recibida, que se conserva aparte.
- **Publicación:** upload `20638224` en itch.io como único archivo jugable (`the-awakening-0.5.0-pilot.zip`, 8,9 MB, exportado desde un checkout limpio de `a25f916`). Los archivos alojados son idénticos al export; en `index.html` solo se suma el script que inyecta itch.io. La build arranca sin enviar nada antes de responder y con el guardado listo. El texto de la página dice que es el mismo juego en otro motor y pide avisar si algo cambió o falla.

### 0.4.0 — `alignment-3`: tres respuestas a cada amenaza

- **Motivo:** revisión de diseño del 2026-11-12 sobre las partidas humanas de 0.3.x (foto del Lab del 2026-11-12: 2 testers externos, 7 partidas jugadas, 2 victorias). El medio juego era mantenimiento: 96 de 131 y 68 de 96 acciones de las dos victorias fueron `recruit`, `counter` y `conceal`. Tres de las cuatro derrotas de 0.3.4 fueron por awareness que salió sobre todo de `manifest` y `reveal`, cuyo coste solo estaba en el texto de riesgo. Diseño y medición completos en [Experiencia y loops](../gdd/02_Game_Design/Experiencia_y_loops.md#cambios-de-alignment-3--2026-11-12); decisión D11.
- **Reglas:**
  - Una amenaza tiene tres respuestas. `counter` (obstruir) no cambia. `scatter` (dispersar) es gratis: la célula pasa 8 meses oculta, sin reclutar ni ingresar; su sitio no avanza ni cuenta para el rito; deja de ser pública, baja 10 de exposición y no atrae amenazas nuevas; 24 meses de cooldown. `silence` (silenciar) cuesta 20 de Dread por severidad (13 con Harbinger), suma 3 de awareness por severidad y 6 de exposición; 12 meses de cooldown.
  - `reveal` suma +5 de awareness solo la primera vez que una región se hace pública.
  - Toda acción informa en su vista previa la awareness que suma, y se cobra exactamente eso.
  - Descartado: posturas por célula con reclutamiento automático (quitan acciones al jugador) y amenazas cada 3 meses (el bot bajó de 103 a 59 victorias en 144).
- **Interfaz:** tres sellos por amenaza en el recorte del mapa y en el expediente, cada uno con su precio y lo que cuesta además; línea roja «+N AWARENESS» bajo el precio de las acciones que la suman; estado «SCATTERED · N MO» en el expediente y en la ficha del sitio; guía, notas y consejos de derrota actualizados. La pantalla final cuenta «Threats answered».
- **Guardados:** una partida `alignment-2` sin terminar no continúa; se conservan ajustes, tutorial y registros de playtest, y el jugador ve el aviso. El estado de cada región agrega `revealed`, `scattered` y `scatteredUntil`.
- **Playtest:** adaptador nuevo `awakening-2`, porque cambia la lista de acciones (14, con `scatter` y `silence`). Los registros en cola de builds anteriores conservan `awakening-1`. En GTC (`gtc-web` `c7bb677`): contrato y fixture en `contracts/playtests/awakening-2/`, registro de adaptadores, etiquetas del informe y migración `0009_awakening_2_alignment_3`. `awakening-1` sigue aceptando solo sus 12 acciones.
- **Medición (2026-11-12, bot, Normal, `dev/measure.gd`):** con 24 seeds por estrategia, 49/72 → 48/72 victorias; con 48 seeds, 95/144 → 103/144 (early 17 → 21, late 43 → 48, hub 35 → 34). Influence final mediana (48 seeds) late 184 → 52 y hub 69 → 41. Las derrotas de hub pasan de 13 por calendario a 13 por awareness. Respuestas por partida: 6,5–16 obstrucciones, 3 dispersiones, 2–4 silencios. La mejor línea del bot (late) ya no pierde; Easy y Hard no se midieron. No hay partidas humanas con estas reglas.
- **Tests:** 57 tests Godot (8 nuevos: dispersar, sitio disperso, célula dispersa sin amenazas, silenciar, `reveal` una vez, awareness como precio, tres sellos, awareness junto al precio); trazas de `tests/golden/` regeneradas para `alignment-3`. 121 tests del Lab de GTC (SQLite, 9 omitidos que requieren PostgreSQL), con uno nuevo para `awakening-2`. Los 13 lotes que emite el juego en `test_game_commands_emit_actual_costs…` validan contra el esquema `awakening-2`.
- **Chequeo de layout:** `dev/layout_check.gd` pasa en 60 combinaciones: 5 escenarios (early, mid, late, alignment, awakening), normales y cargados, en los 6 perfiles de 0.3.5. Una corrida falló al arrancar mientras otro proceso de Godot reimportaba el proyecto y pasó dos veces al repetirla sola. No se probó en un teléfono físico ni en el export web.
- **Prueba local (2026-11-13, diseñador, escritorio, sin Lab):** victoria en el mes 212 en Normal con Harbinger; 14 obstruir, 12 silenciar, 3 dispersar y 46 `conceal`; 0 seguidores perdidos por amenazas, 860 de Influence sin gastar y awareness final 11. Sin errores. El precio en awareness de silenciar no pesó porque `conceal` lo borra; queda como candidato para `alignment-4` (véase [07 — Balance](../gdd/07-balance.md)).
- **GTC (2026-11-13 UTC):** commit `c7bb677` de `gtc-web` desplegado en Railway (migración `0009`). Build «The Awakening 0.4.0 · alignment-3» (`528c1f2`, adaptador `awakening-2`) con su resumen en «cambios de esta build», y ronda nueva, abierta en pausa, probada en el host y habilitada; cierra el 2026-11-27. Con la ronda en pausa, el Lab de producción aceptó el contrato de un lote `awakening-2` con `scatter` y `silence` (respondió `collection_paused`, sin guardar nada) y rechazó el mismo lote declarado como `awakening-1` (`schema_invalid`). La ronda 0.3.6 se cerró sin partidas recibidas.
- **Publicación:** upload `20497493` en itch.io como único archivo jugable (`the-awakening-0.4.0-pilot.zip`, exportado desde un checkout limpio de `528c1f2` con la plantilla propia). La build alojada coincide con el export (`index.pck` idéntico), arranca sin errores y no envía nada antes de responder. El texto de la página explica las tres respuestas y la awareness en rojo, y pregunta si una respuesta domina. Sin probar todavía en teléfono físico.

### 0.3.6 — carga más rápida

- **Motivo:** en el teléfono la 0.3.5 tardaba mucho en abrir (reporte del 2026-11-06). La medición mostró que no era una regresión: la 0.3.4 tardaba lo mismo. Casi toda la descarga era el motor de Godot (10,6 MB comprimidos de 11,8), con 3D, física, navegación, XR, controles avanzados, SVG e importadores que el juego no usa.
- **Motor:** plantilla web propia de Godot 4.7.2 (`scripts/build-web-template.sh`, Emscripten 4.0.11, `optimize=size`, LTO). Solo incluye GDScript, FreeType, RegEx, mbedtls y el servidor de texto avanzado sin Graphite. Se descartó el servidor de texto simplificado porque encimaba mayúsculas en las fuentes de época, y `optimize=size_extra` porque arrancaba más lento. Las casillas y el deslizador se dibujan en `UiTheme`, porque el motor ya no trae SVG. Escritorio nativo (Linux y Windows) sin cambios.
- **Pantalla de carga:** `godot/web/shell.html` reemplaza el logo de Godot por la portada del juego, con una barra de latón y el porcentaje; al terminar la descarga dice «Unsealing the chart». Si tarda más de 8 s, explica que la primera visita descarga todo y las siguientes usan la caché. El fondo de arranque del motor es el del escritorio, sin imagen.
- **Arranque:** la geometría del mapa (anillos, puntos y contornos) se calcula una vez por sesión y la comparten la portada y el juego.
- **Medición (Chromium con GPU, teléfono emulado 844×390, CPU 4× más lenta, servidor con gzip como itch.io):** descarga de 11,8 a 6,6 MB. Hasta el juego listo, a 12 Mbps de 12,7 a 9,0 s y a 4 Mbps de 27,7 a 18,3 s (dos corridas por caso). No se midió en un teléfono físico.
- **Medición en itch.io (misma emulación, builds alojadas):** itch.io sirve 7,2 MB en lugar de 11,8 (su gzip comprime menos que el local). Juego listo a 12 Mbps en 9,2 s frente a 11,8 s, y a 4 Mbps en 18,8 s frente a 28,6 s.
- **Reglas y playtest:** sin cambios (`alignment-2`, `awakening-1`).
- **Tests:** 49 tests Godot. En el navegador, con la plantilla nueva, el juego arranca, coloca el culto, abre el expediente y el menú sin errores en consola; los textos se dibujan igual que con la plantilla oficial.

- **GTC (2026-11-07 UTC):** build «The Awakening 0.3.6 · alignment-2» (`fdb4576`), con su resumen en «cambios de esta build», y ronda nueva, abierta en pausa, probada en el host y habilitada; cierra el 2026-11-21. La ronda 0.3.5 se cerró con 1 partida recibida, que se conserva aparte.
- **Publicación:** upload `20335887` en itch.io como único archivo jugable (`the-awakening-0.3.6-pilot.zip`, exportado desde un checkout limpio de `fdb4576` con la plantilla propia). La build alojada coincide con el export (`index.pck` idéntico), arranca sin errores y no envía nada antes de responder.

### 0.3.5 — revisión de UX/UI

- **Motivo:** evaluación de UX/UI del 2026-11-06 (6,5/10 en conjunto). Lo más bajo: teléfono (3), accesibilidad (4), claridad de acciones (6), onboarding (6) y momentos clave (6). Las acciones no disponibles se leían a 2,4:1 y su motivo solo aparecía al pasar el ratón.
- **Acciones:** las filas no disponibles van en cursiva con tinta legible (5,2:1). En lugar del precio muestran el obstáculo real en pocas palabras («NO CELL HERE», «NO THREAT», «NEED 30 INF», «IN 4 MO»); un obstáculo estructural se antepone al precio. Se oculta «Establish a cell» donde ya hay célula. Los sellos (Obstruct, omens) llevan el motivo debajo. ↑ ↓ eligen acción, Enter la ejecuta y ← → cambian de pestaña.
- **Doctrina y rito:** el botón de doctrina indica cuánta Influence falta y el diálogo lo repite. Durante la alineación el botón del rito dice «not ready» si aún no se puede.
- **Final de partida:** la derrota nombra la causa, muestra la lista de sitios y el rito, y da uno o dos consejos para la próxima partida. La victoria tiene hoja propia con fondo violeta, el dístico del Necronomicon y entrada animada. El estado de GTC y el export pasan a enlaces secundarios.
- **Mapa:** se entinta el contorno de cada región en vez de todas sus fronteras internas, las etiquetas llevan halo de papel y se apartan para no taparse, y los sitios estancados se tachan además de ir en rojo. Rueda o pellizco para acercar, arrastre para desplazar, «Whole world» o R para volver.
- **Pronóstico y amenazas:** el aviso del calendario ritual tiene un titular («Sites will finish 10 months too late», «1 site lost support»). Los recortes de amenaza dicen sus efectos en palabras («Kills 19 followers», «Site loses 6 months»).
- **Onboarding:** guía más corta y notas de una frase la primera vez que aparece cada situación (célula, amenaza, omen, sitios, awareness, sitio sin apoyo, doctrina). Se guardan por dispositivo.
- **Teléfono y tamaño:** tamaño de interfaz de 100, 130, 160 o 200 % en el menú y, en pantallas táctiles, en el inicio. Por defecto sigue en 100 %, como en 0.3.4. Con tamaños grandes se activa un layout compacto: barras más bajas, sin crónica en la barra, recortes de amenaza reducidos, pronóstico plegable y hojas con desplazamiento. En vertical, un aviso pide girar el teléfono.
- **Accesibilidad:** opción de movimiento reducido, foco de teclado en los diálogos, tabla de atajos (Tab, C, D, H, R), WARN y FAINT con más contraste, estado de los sitios distinguible sin color y tasas con un decimal.
- **Reglas y playtest:** sin cambios (`alignment-2`, `awakening-1`). Los ajustes nuevos (`uiScale`, `reducedMotion`, `hints`) son opcionales en el guardado y los saves de 0.3.4 cargan igual. El arnés de capturas ya no invierte `won` y `lost`.
- **Segunda pasada (revisión independiente de Codex, 6,5/10):** el panel ya no se ensancha con explicaciones largas: el botón táctil dice «Perform · coste». La barra inferior compacta cabe al 200 % y el botón del rito queda en «Final Rite». El pronóstico se centra en la parte visible del mapa y, durante el rito, muestra una barra de progreso que no se oculta. En táctil, una fila bloqueada abre su explicación con el botón desactivado. Un sitio con mantenimiento impago se ve igual en tarjeta, mapa, sellos y listas: tachado y «Dormant». Las etiquetas del mapa esquivan sitios, omens y cuentas atrás. Foco de teclado en el inicio y en la hoja de participación, y N cierra las notas. Una nota abierta más de 12 s cede su lugar a la siguiente. En pantallas cortas las tarjetas del panel van después de las acciones y las filas táctiles miden 52. El plazo cambia a ámbar en los últimos 36 meses. FAINT pasa a 4,7:1. El escenario `awakening` del arnés ya muestra el rito en curso.
- **Tercera pasada (segunda revisión de Codex, 7,5/10):**
  - Los avisos se reparten el mapa visible sin taparse: el pronóstico se aparta a la derecha de las amenazas, la columna de amenazas se desplaza y se detiene encima del pronóstico, «Whole world» va arriba a la derecha y una nota sin hueco libre espera sin darse por leída.
  - Las notas ya no se apilan: se registran como vistas solo cuando se muestran, sin reentrar en el refresco.
  - El detalle de cada acción muestra el precio completo («COST 40 INF · 60 DREAD») aunque otra cosa la bloquee.
  - La hoja de participación encierra el foco y lo devuelve al formulario al cerrarse; los enlaces muestran foco.
  - Botones de icono y filas de acción tienen `accessibility_name` para lectores de pantalla (escritorio nativo).
  - En el layout compacto, el texto pequeño crece dos unidades y los iconos táctiles miden 52×50.
- **Chequeo de layout:** `godot/dev/layout_check.gd` recorre cada región, pestaña, explicación de acción y diálogo, y falla si algo sale del lienzo o queda bajo el panel. Con `--crowd=1` agrega amenazas en todas las regiones con célula, una nota abierta y el mapa ampliado, y comprueba que ningún aviso tape a otro. Pasa en 84 combinaciones: 7 escenarios, normales y cargados, a 1600×900, 1280×720 al 130 %, 1600×900 al 160 % táctil y 844×390 CSS al 100, 160 y 200 %. Sobre la copia anterior a la segunda pasada detecta los desbordes que reportó Codex.
- **Tests:** 49 tests Godot (10 nuevos: motivos de bloqueo, toque en fila bloqueada, final de partida, titular del pronóstico, notas, ajustes guardados, sitio inactivo, escenario del rito, tasas y contorno de regiones). Capturas a 1600×900, 1280×720, 1600×900 al 160 % y teléfono a 844×390 CSS con densidad 2 al 160 y 200 %, y en vertical. Export web probado en Chromium con emulación táctil a 844×390 ×3: arranca sin errores y el toque en 160 % reconstruye la interfaz. El pellizco y el arrastre no se probaron en un teléfono físico.

- **GTC (2026-11-07 UTC):** build «The Awakening 0.3.5 · alignment-2» (`88e10fc`), con su resumen en «cambios de esta build», y ronda nueva, abierta en pausa, probada en el host y habilitada; cierra el 2026-11-21. La ronda 0.3.4 se cerró con 4 partidas recibidas, que se conservan aparte.
- **Publicación:** upload `20335119` en itch.io como único archivo jugable (`the-awakening-0.3.5-pilot.zip`, exportado desde un checkout limpio de `88e10fc`). La página recomienda en el teléfono jugar en horizontal con un tamaño de interfaz de 160 % o 200 % y explica el pellizco ([itch-page.md](itch-page.md)). La build alojada coincide con el export (`index.pck` idéntico), arranca sin errores y no envía nada antes de responder.

### 0.3.4 — escala original con panel táctil

- **Motivo:** en el teléfono físico no convencieron ni la escala de 0.3.2 (mapa muy pequeño) ni el zoom de 0.3.3 (2026-11-03). Se vuelve a la interfaz de 0.3.1 y se conserva solo la lectura de los poderes.
- **Interfaz:** se quitan la escala adaptable, el modo compacto, los textos agrandados, las barras más bajas, el aviso para girar el teléfono y el zoom del mapa. Se mantienen del panel de región: acciones antes de las estadísticas, explicación bajo la acción con botón para ejecutarla en táctil, desplazamiento arrastrando y una barra de desplazamiento visible en táctil. Escritorio igual que en 0.3.1 salvo el orden del panel.
- **Reglas y playtest:** sin cambios (`alignment-2`, `awakening-1`).
- **Tests:** 39 tests Godot, incluido el flujo táctil de acciones. Capturas a 844×390 CSS con densidad 2 y a 1600×900.
- **GTC (2026-11-03 UTC):** build «The Awakening 0.3.4 · alignment-2» (`4c9cad6`) y ronda nueva, abierta en pausa, probada en el host y habilitada; cierra el 2026-11-17. La ronda 0.3.3 se cerró con 1 partida recibida, que se conserva aparte.
- **Notas en GTC (2026-11-03):** desde `6c53954` cada build del Lab tiene el campo «cambios de esta build», visible en la ronda, en la lista del proyecto y en el export. Se completó para las siete builds de The Awakening (E7 QA y piloto, 0.3.0–0.3.4).
- **Publicación:** upload `20247332` en itch.io como único archivo jugable. La página vuelve a recomendar computadora y avisa que en el teléfono el texto es pequeño ([itch-page.md](itch-page.md)). La build alojada coincide con el export (`index.pck` idéntico), arranca sin errores y no envía nada antes de responder.

### 0.3.3 — mapa más grande en teléfonos

- **Motivo:** en la prueba en teléfono físico de 0.3.2 (2026-11-03) el texto ya se leía, pero el mapa quedaba muy pequeño, sobre todo con el panel de región abierto. Se buscó un equilibrio sin volver a achicar el texto.
- **Interfaz:** en pantallas cortas la vista general recorta las latitudes polares (50° S–72° N) y la barra superior baja de 50 a 46. Al abrir una región, el mapa se amplía 1,7 veces sobre ella en la parte libre en lugar de encogerse al lado del panel (antes quedaba a unos dos tercios del ancho de la vista general). Escritorio sin cambios. Detalle en [Interfaz y accesibilidad](../gdd/07_UI_UX/Interfaz_y_accesibilidad.md).
- **Reglas y playtest:** sin cambios (`alignment-2`, `awakening-1`).
- **Tests:** 41 tests Godot, incluido uno que comprueba que cada región ampliada queda fuera del panel y dentro de la vista recortada. Capturas a 844×340 CSS con densidad 2 (teléfono con barras del navegador) y 1600×900.
- **GTC (2026-11-03 UTC):** build «The Awakening 0.3.3 · alignment-2» (`0e54b73`) y ronda nueva, abierta en pausa, probada en el host y habilitada; cierra el 2026-11-17. La ronda 0.3.2 se cerró con 1 partida recibida, que se conserva aparte.
- **Publicación:** upload `20247015` en itch.io como único archivo jugable; texto de página igual al de 0.3.2 con la versión actualizada. La build alojada coincide con el export (`index.pck` idéntico), arranca sin errores y no envía nada antes de responder. Sin probar todavía en teléfono físico.

### 0.3.2 — legible en teléfonos y pantallas cortas

- **Motivo:** en el teléfono la interfaz era ilegible y las descripciones de los poderes quedaban fuera de la pantalla sin forma de leerlas (reporte del 2026-11-02).
- **Interfaz:** escala adaptable según la pantalla (mínimo 0,75 px CSS por unidad), modo compacto con textos más grandes, barras más bajas, inicio y diálogos con desplazamiento, aviso para girar el teléfono. En el panel de región las acciones van primero; en táctil, un toque explica la acción bajo ella con un botón para ejecutarla, y el panel se desplaza arrastrando. Detalle en [Interfaz y accesibilidad](../gdd/07_UI_UX/Interfaz_y_accesibilidad.md).
- **Reglas y playtest:** sin cambios (`alignment-2`, `awakening-1`). Los eventos no registran qué explicaciones se abren.
- **Tests:** 40 tests Godot, incluidos escala de texto compacta y flujo táctil de acciones. Capturas a 844×390 CSS con densidad 2 y a 1600×900; sin teléfono físico todavía.
- **GTC (2026-11-03 UTC):** build «The Awakening 0.3.2 · alignment-2» (`cf9a755`) y ronda nueva con perfil «computadora o teléfono en horizontal», abierta en pausa, probada en el host y habilitada; cierra el 2026-11-17. La ronda 0.3.1 se cerró con 2 partidas recibidas, que se conservan aparte.
- **Publicación:** upload `20246652` en itch.io como único archivo jugable; la página ahora recomienda computadora o teléfono en horizontal y explica el toque en los poderes ([itch-page.md](itch-page.md)). La build alojada coincide con el export (`index.pck` idéntico), arranca sin errores y no envía nada antes de responder. Sin probar todavía en teléfono físico.

### 0.3.1 — participación preguntada y recordada

- **Motivo:** aumentar la participación en el playtest sin casillas premarcadas, que no constituyen consentimiento.
- **Interfaz:** al pulsar Begin sin respuesta para la ronda en ese dispositivo, una hoja «Join the playtest?» muestra el aviso completo y dos botones del mismo tamaño: «Join the playtest & play» y «Play without sharing». Escape la cierra sin empezar.
- **Playtest:** la respuesta se guarda por ronda en los metadatos del guardado. Un sí recordado se confirma de nuevo al abrir el juego (solo con guardado escribible); un no, o Detener en el menú, se recuerda como no y no crea IDs. Una ronda nueva vuelve a preguntar. Antes se renovaba en cada apertura. Reglas y adaptador sin cambios.
- **GTC:** build «The Awakening 0.3.1 · alignment-2» (`2256c6c`) y ronda nueva, abierta en pausa, probada en el host y habilitada; cierra el 2026-11-16. La ronda 0.3.0 se cerró antes de tiempo sin partidas recibidas. Notas de consentimiento actualizadas en el contrato (`cdaecbc`).
- **Publicación:** upload `20241172` en itch.io como único archivo jugable; texto de página actualizado en [itch-page.md](itch-page.md). La build alojada coincide con el export, arranca sin errores y no envía nada antes de responder.
- **Tests:** 38 tests Godot, incluidos respuesta recordada por ronda y dispositivo, «no» sin IDs, Detener recordado como no y ventana de solo lectura sin pregunta. La prueba web E4 se ajustó a la nueva política pero no se volvió a ejecutar.

### 0.3.0 — `alignment-2`: decisiones económicas

- **Motivo:** con `alignment-1` la Influence sobraba tras financiar los tres sitios y defender casi nunca obligaba a elegir. Diseño y medición completos en [Experiencia y loops](../gdd/02_Game_Design/Experiencia_y_loops.md#cambios-de-alignment-2--2026-11-02).
- **Reglas:**
  - Mantenimiento de 1 Influence al mes por sitio financiado; sin pago, el sitio queda inactivo (no avanza ni cuenta para el rito).
  - `conceal` quita 3 de awareness y cuesta 20 + la mitad de la awareness; se puede usar en el mínimo de exposición si hay awareness.
  - Desde el mes 200, +0,15 de presión de amenazas en regiones con sitio; aviso en el mes 176 y en la previsión ritual.
- **Interfaz:** ingreso neto con coste de sitios, etiqueta de sitio inactivo, textos de guía, tooltip de Influence y descripción de acciones.
- **Guardados:** una partida `alignment-1` sin terminar no continúa; se conservan ajustes, tutorial y registros de playtest, y el jugador ve un aviso. En nativo se guarda una copia `.retired.json`.
- **Playtest:** adaptador sin cambios (`awakening-1`); `run_started`/`capture_started` envían `alignment-2`. GTC acepta `alignment-2` en el esquema y en la build (`0005_playtestbuild_ruleset_alignment_2`). Requiere build y ronda nuevas en el Lab.
- **Tests:** las trazas de `godot/tests/golden/` ya no comparan con el motor TypeScript; se regeneran con `dev/regenerate_goldens.gd` y fijan el comportamiento de `alignment-2`. 36 tests Godot y 102 tests del Lab de GTC (SQLite, 8 omitidos que requieren PostgreSQL).
- **GTC (2026-11-02):** desplegado `d5cfc40` en Railway (web y mantenimiento, migración `0005`). El receptor rechaza con `422 unsupported_version` un inicio de partida cuyo ruleset no coincide con el de su build. Build «The Awakening 0.3.0 · alignment-2» y su ronda registradas en el Lab. Los IDs están en `GTC-page/gtc-web/output/playtests-alignment-2/round-runtime.json`, no en este repositorio.
- **Artefacto:** `the-awakening-0.3.0-pilot.zip` (SHA-256 `848b4d4e…1e66`), exportado desde un checkout limpio de `dbfb07f` con la configuración de esa ronda; arranca en Chromium local sin errores y sin enviar nada antes del consentimiento.
- **Publicación (2026-11-02):** subido a itch.io como upload `20236476`, único archivo jugable en el navegador. La página pasó de Draft a Restricted con contraseña para compartirla con personas externas a Lucid Labworks y GTC; texto y mensaje de invitación en [itch-page.md](itch-page.md). La build alojada en `html-classic.itch.zone` coincide con el export (`index.pck` idéntico), arranca sin errores y no envía nada antes del consentimiento. La ronda, con perfil «personas invitadas por enlace», se abrió en pausa y se habilitó tras esa prueba; cierra el 2026-11-16. Sin probar todavía en teléfono físico con esta build.
- **Medición (2026-11-02, bot, Normal, 24 seeds × 3 estrategias):** victorias 58/72 → 49/72; Influence final mediana late 267 → 116 y hub 136 → 69; meses con ≥100 sin uso late 54,5 → 29,5 y hub 30 → 3. Easy y Hard no se midieron.

### 0.2.0 — base `alignment-1`

- **Reglas:** port de las reglas del prototipo TypeScript a Godot 4.7, verificado por trazas de paridad (`godot/tests/test_golden.gd`). Calendario de 200 meses de preparación, 24 de alineación y 12 de rito final.
- **Interfaz:** archivo del culto 1908–1926 (`ae38ec0`).
- **Playtest:** adaptador E4 de GTC Playtest Lab con consentimiento, cola durable y reloj por sesión ([guía](../playtest-lab.md)). La configuración del repositorio mantiene la recolección apagada.
- **Medición de referencia (2026-11-02, bot scripteado, no humanos):** 36 partidas Normal con `dev/playthrough.gd` (early/late/hub × 12 seeds). Tres sitios financiados hacia el mes 112–137 y listos hacia el 139–167; después quedan 50–60 meses con ≥100 Influence sin uso en las estrategias late/hub y 145–869 Influence al final. Motiva la revisión de decisiones económicas. Con la política adaptada a 0.3.0 (reserva y ocultamiento selectivo) la misma base da 58/72 victorias sobre 24 seeds.
