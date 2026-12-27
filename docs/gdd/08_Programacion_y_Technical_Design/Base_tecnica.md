# Base técnica y límites

**Versión 0.9 · 2026-12-27 · Juego local 0.15.0 · Unity 6.3 LTS · `alignment-13`**

## Motor y módulos

El juego vive en `unity/` desde 0.5.0. Usa C#, UI Toolkit y Unity 6000.3.25f1.
La demo pública sigue en 0.11.0. Las pruebas de regresión usan las trazas de
`core-tests/golden/` y los guiones originales de `godot/tests/golden/`.
El prototipo en `src/` es histórico.

| Módulo | Responsabilidad |
| --- | --- |
| `unity/Assets/Awakening/Core/Rules/` | Estado (`GameState`), constantes (`Balance`), mapa y acciones comunes (`GameData`, `CommonActions`), dioses (`OldGods`), simulación y acciones (`GameEngine`), cálculos derivados (`Derived`), director (`Director`), amenazas (`Threats`), previsiones (`Forecast`) y RNG determinista (`Rng`). **Sin dependencias de Unity.** |
| `unity/Assets/Awakening/Core/` | Sesión de juego (`GameSession`), guardado (`SaveData`) y captura/telemetría de playtest (`PlaytestCapture`, `PlaytestOutbox`) |
| `unity/Assets/Awakening/Platform/` | Persistencia en IndexedDB (WebGL) o archivo con candado (escritorio) y envío de lotes a GTC Playtest Lab |
| `unity/Assets/Awakening/UI/` | Pantallas (`StartScreen`, `GameScreen`, `RegionPanel`, `Dialogs`), mapa procedural (`WorldMap`), textos/notas (`Notes`), estilos (`Palette`, `PaperGrain`) y audio sintetizado (`Sfx`, `Music`) |
| `core-tests/` | Pruebas unitarias y trazas grabadas (`dotnet test core-tests/Tests`) y herramienta de medición/bot (`core-tests/Tools`: `measure`, `trace`, `regenerate-goldens`) |

Toda acción se previsualiza y valida mediante `GameEngine.PreviewAction` antes de ejecutarse
en `GameEngine.PerformAction`. Las reglas son deterministas y puras respecto al estado y la
semilla, independientes de cualquier panel de UI.

`GameStateValidation` valida el estado junto a `GameStateJson` en el módulo de reglas.
`SaveData` gestiona el formato exterior y la migración de `alignment-10`, `alignment-11` y `alignment-12` a `alignment-13`.
En `CthulhuProgress`, `censusFrom` identifica a la célula que pagó y `censusFor` a la protegida.
Solo se escriben juntas en un traslado. Deben ser regiones válidas y distintas, desde el mes 38
y con una única acción `yield_names`. Las partidas anteriores no adquieren un favor retroactivo.
La interfaz separa los escenarios de desarrollo (`DevelopmentScenarios`) del controlador,
y delega la previsión, las ramas de talentos y la barra de población a componentes propios.

## Cómo montar otro Old God

En [OldGod.cs](../../../unity/Assets/Awakening/Core/Rules/OldGod.cs), `OldGods.All`
enumera los dioses jugables. Hoy solo contiene a Cthulhu. Cada partida conserva su
propia referencia `GameState.God`. El catálogo se comparte entre partidas, así que
la definición de un dios nunca debe guardar contadores, decisiones ni referencias a una partida.

1. Crea una clase de reglas junto a [CthulhuRules.cs](../../../unity/Assets/Awakening/Core/Rules/CthulhuRules.cs).
   Elige un ID estable e independiente del nombre visible. Para cambiar la presión de las
   instituciones, usa `PressureFactor`. Para el reclutamiento manual, usa `Gathering`.
   `OnFounded`, `OnMonth` y `OnSacrifice` reciben el estado de la partida que se está resolviendo.
   Usa el RNG de la simulación y las transferencias de población de `Derived`.
2. Define las ramas y talentos en un `TalentTree`. El orden de las definiciones es el orden
   de presentación. Adjunta cada `Invocation` a su remate. El árbol valida requisitos y
   exclusiones tanto al comprar como al cargar una partida.
3. Añade poderes y decisiones con [ActionRules.cs](../../../unity/Assets/Awakening/Core/Rules/ActionRules.cs).
   `Power` alimenta el expediente regional y `Choice` identifica respuestas narrativas.
   Cada grupo enlaza una previsión de solo lectura con su efecto. El motor descuenta
   Influence y Dread, registra el uso, aplica el tiempo de espera y suma la atención
   indicada en la previsión. El efecto transfiere los seguidores y actualiza la región.
   Los IDs duplicados fallan al construir el catálogo.
4. Define `NextPage`, `CurrentPage` y `Ending` según la agenda. Las decisiones se consultan
   en `GameState.ActionCounts`, incluso si el jugador rechazó el playtest. Si el dios
   necesita datos adicionales, implementa `GodProgress` y `CreateProgress`. Clona las
   colecciones mutables y valida los datos antes de leerlos. [CthulhuProgress.cs](../../../unity/Assets/Awakening/Core/Rules/CthulhuProgress.cs)
   conserva el pacto, el pintor, la agenda, la protección y el progreso del rito.
5. Pasa una [VictoryCondition](../../../unity/Assets/Awakening/Core/Rules/VictoryCondition.cs)
   al constructor de `OldGod`. Define `Title` para la portada, `Goal(s)` para el objetivo
   y su progreso, `VictoryReason` para el desenlace e `IsSatisfied(s)` para decidir si ganó.
   El predicado debe ser de solo lectura y funcionar también con `status == "won"`.
   El guardado vuelve a comprobarlo al cargar una victoria.
6. Registra la instancia en `OldGods.All` cuando pueda jugarse. Con dos o más entradas,
   la pantalla inicial muestra la selección. Continuar y repetir conservan el dios.
   Revisa los textos, el mapa, el panel regional, la guía y el desenlace con su contenido.
   Alinea el contrato de playtest antes de abrir una ronda con otro dios.
7. Usa [OldGodTests.cs](../../../core-tests/Tests/OldGodTests.cs) para probar aislamiento,
   comandos rechazados y recarga. Añade una partida reproducible del nuevo dios y verifica
   su interfaz con `--check-ui` y `layout-check.sh`.

### Resolución de la partida y límites actuales

El motor comprueba el objetivo después de un comando aceptado y al cierre de cada
mes. `AdvanceMonth` actualiza el progreso antes de comprobar la victoria, que tiene
prioridad sobre la atención mundial al 100 % y el fin del mes 224. `CanConcede`
permite al dios ofrecer una rendición si su objetivo se ha vuelto imposible.

[CthulhuRite.cs](../../../unity/Assets/Awakening/Core/Rules/CthulhuRite.cs) desactiva
`CheckAfterCommands`. Incluso si un sacrificio completa el canto, los sitios tienen
que sobrevivir al siguiente cierre mensual. Solo Cthulhu pausa al llegar al mes 200,
habilita las acciones de sitio y guarda `riteMonthsRequired`, `riteSites`, `finalProgress`
y el campo regional `site`. Los otros dioses pueden ganar desde `playing`.

El calendario, los recursos, la población y Vale siguen compartidos. Los talentos
pasivos activan reglas por ID en `CommonActions`, `Derived`, `Director` y `GameEngine`.
Usa IDs distintos para efectos diferentes. Las estrategias de medición del bot y la
captura de `awakening-8` corresponden a Cthulhu.

## Datos, guardado y telemetría

- **Conservación de población:** los cinco grupos regionales (`Unaware`, `Deniers`,
  `Believers`, `Followers`, `Losses`) suman siempre la capacidad fija de la región
  (`PopulationWeight × 100`). Modificar seguidores sin transferir desde otro grupo rompe
  el cálculo de apoyo de sitios.
- **Balance.** `Balance.cs` y `GameData.cs` contienen las constantes y reglas comunes.
  `CthulhuTalents.cs`, `Deep.cs` y `Stories.cs` definen los talentos, poderes y decisiones de Cthulhu.
- **Sesión.** `SessionClock` conserva la fracción de mes y descarta los intervalos inválidos.
  `PlaytestObservations` registra las transiciones durante la captura. El tiempo en la portada
  queda fuera del primer intervalo de control de la partida.
- **Guardado.** `save-v2` se escribe en IndexedDB en WebGL y en `save-v2.json` en escritorio.
  El estado y el último resultado identifican al dios con `oldGod`. Si falta la clave,
  la partida corresponde a Cthulhu. Un valor explícito desconocido o mal formado se rechaza.
  El historial de acciones conserva su ubicación anterior en el JSON (`telemetry.actions`).
  Al retirar reglas incompatibles, el archivo activo conserva los ajustes y la cola de playtest.
  Las nuevas copias de partidas retiradas excluyen la captura. Las copias históricas y de
  recuperación se conservan intactas.
  Cthulhu exige el talento de procesión para un rito abreviado y el de sueños para los
  meses obtenidos con sacrificios. Los demás dioses validan su propio progreso.
- **WebGL.** El cierre inesperado de IndexedDB o un cambio de esquema detiene la captura
  y libera el bloqueo de escritura tras resolver la transacción en curso.
- **Escritorio.** `NativeSave` guarda en un temporal por propietario antes de sustituir el archivo.
  `NativeSaveLease` adquiere un archivo exclusivo y en Linux usa además `flock`.
  Comprueba la marca de propietario antes de escribir y de sustituir el archivo. Hay que cerrar
  las versiones previas a 0.13.0 antes de abrir el juego. Solo los procesos que usan el mismo bloqueo
  ofrecen exclusión mutua completa.
- **Playtest Lab.** El contrato `awakening-8` cubre a Cthulhu y requiere consentimiento.
  Los lotes de `alignment-10`, `alignment-11` y `alignment-12` conservan su contenido. La nueva captura identifica `alignment-13`.
  En el censo, `page_opened.region` identifica a la célula requerida y `action_performed.region`
  a quien entrega los nombres con `yield_names`. El contrato de eventos conserva sus campos.
  `PlaytestStoreContract` valida el guardado y `PlaytestQueue` administra los lotes y recibos.
  Las consultas públicas devuelven copias para proteger la cola y el consentimiento.
  `PlaytestTransportAdapter` limita las respuestas a 16 KiB durante la descarga. `Browser` agrupa las
  llamadas a WebGL. `PlaytestComment` consulta a la captura si la partida admite comentarios.
  Los pares Unicode incompletos se conservan en el guardado local mediante escapes JSON y se
  rechazan antes de crear lotes nuevos.
  Retirar el consentimiento cancela los envíos de inmediato. La interfaz espera que el almacenamiento
  confirme la generación escrita antes de anunciar el borrado, un comentario guardado o un recibo.
  Para distinguir otro dios en una ronda, hay que versionar el contrato junto con GTC y
  Playtest Lab. Comprueba los dos con `core-tests/check-playtest-contract.sh`.

## Validación y pendientes técnicos aplazados

El [README de Unity](../../../unity/README.md) documenta pruebas (`dotnet test`), capturas
automatizadas (`unity/shots.sh --check-ui 1`), chequeo de layout (`unity/layout-check.sh`,
60/60 combinaciones) y exportación WebGL/Linux.

**Aplazado hasta acercarse al cierre (D07 / D26):**
- Exportación y pruebas en **Windows** para Steam.
- Integración de **Steamworks** (si entra en Camino 2).
- Soporte completo de **mando/teclado** y equivalencia de **lector de pantalla** (regresión
  conocida del port desde Godot).
- Localización, contenido de los próximos dioses y ampliación del repertorio de eventos (D13).

[Volver al índice](../README.md)
