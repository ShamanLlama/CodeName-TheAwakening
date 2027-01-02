# The Awakening of Cthulhu · GDD consolidado

**Lucid Labworks Studio · 1 de enero de 2027 · Revisión documental 0.8**

| Versión | Reglas | Alcance |
| --- | --- | --- |
| Prototipo local 0.16.0 | `alignment-14` | Reliquia, investigación de Vale, Bell y carrera por el sello en partidas nuevas de Cthulhu. Precio de expandirse y de ignorar amenazas, guardia de los tres altares y registro de finales (D30 a D34) |
| [Demo de itch.io](https://shamanllamagames.itch.io/the-awakening-of-cthulhu) 0.15.1 | `alignment-13` | Interfaz nueva sobre las reglas de 0.15.0: comparación de sacrificios y elección de quién paga el censo. Pendiente de validación con jugadores |

**¿Qué congregación pagará el próximo paso hacia el despertar?** En la carta puedes comparar
el efecto de perder 40 fieles. En Rites el sacrificio genera poder. En el censo la pérdida puede
proteger a otra congregación. Un mismo altar puede seguir activo con 80 de 75 fieles o detenerse
con 70 de 75. El tiempo que tardes en recuperar el apoyo cuenta para la alineación.

El informe [Seis propuestas de diseño](gdd/02_Game_Design/Propuestas_de_diseno.md) reúne las alternativas
que dieron origen a D28. Allí se distinguen las ideas pendientes de las tres que llegaron al
prototipo. Consulta también el [índice modular](gdd/README.md), los [controles](gdd/07_UI_UX/Interfaz_y_accesibilidad.md)
y el [historial de versiones](playtests/versiones.md).

El capítulo 18 recoge [D29 · El contrarritual](gdd/02_Game_Design/Contrarritual.md), disponible en la versión local 0.16.0
para Cthulhu. Las reglas de la demo siguen en los capítulos 3 a 8.

## Índice

- 1. Resumen y visión *(fuente: [Resumen_y_vision.md](gdd/01_Informacion_General/Resumen_y_vision.md))*
- 2. Los tres Old Gods *(fuente: [Old_Gods.md](gdd/02_Game_Design/Old_Gods.md))*
- 3. Reglas generales y flujo de partida *(fuente: [01-overview.md](gdd/01-overview.md))*
- 4. Economía *(fuente: [02-economy.md](gdd/02-economy.md))*
- 5. Población, Mysticism y Madness *(fuente: [03-population.md](gdd/03-population.md))*
- 6. Visibilidad, exposición y awareness *(fuente: [04-visibility.md](gdd/04-visibility.md))*
- 7. Oposición, amenazas y oportunidades *(fuente: [05-opposition.md](gdd/05-opposition.md))*
- 8. Sitios rituales, árbol de talentos y rito final *(fuente: [06-ritual-sites.md](gdd/06-ritual-sites.md))*
- 9. Mapa estratégico y ritmo de partida *(fuente: [Mapa_y_ritmo.md](gdd/03_Mapa_Estrategico/Mapa_y_ritmo.md))*
- 10. Mundo, narrativa y eventos escritos *(fuente: [Mundo_y_narrativa.md](gdd/04_Narrativa/Mundo_y_narrativa.md))*
- 11. Dirección visual *(fuente: [Direccion_visual.md](gdd/05_Arte/Direccion_visual.md))*
- 12. Dirección de audio *(fuente: [Direccion_de_audio.md](gdd/06_Audio/Direccion_de_audio.md))*
- 13. Base técnica y límites *(fuente: [Base_tecnica.md](gdd/08_Programacion_y_Technical_Design/Base_tecnica.md))*
- 14. Alcance, roadmap de 12 meses y validación *(fuente: [Alcance_y_validacion.md](gdd/09_Produccion/Alcance_y_validacion.md))*
- 15. Público, distribución y negocio *(fuente: [Publico_y_distribucion.md](gdd/10_Marketing_y_Negocio/Publico_y_distribucion.md))*
- 16. Problemas abiertos y futuras features *(fuente: [09-open-problems.md](gdd/09-open-problems.md))*
- 17. Glosario *(fuente: [Glosario.md](gdd/00_Indice_y_Control/Glosario.md))*
- 18. El contrarritual y la progresión de la humanidad · Diseño futuro *(fuente: [Contrarritual.md](gdd/02_Game_Design/Contrarritual.md))*

---

## 1. Resumen y visión

**27 de diciembre de 2026 · Demo 0.15.0 · `alignment-13`**

### Concepto en una frase

Encarna a un Dios Antiguo (Cthulhu) entre 1908 y 1926: decide qué hacer con tus cultistas,
cuándo manifestarte y a quién controlar para preparar tu despertar antes de que pase la
alineación astral o la humanidad descubra la red.

### Identidad actual

- **Título de trabajo:** The Awakening of Cthulhu.
- **Estudio:** Lucid Labworks Studio.
- **Género:** estrategia para un jugador sobre mapa mundial, con simulación en tiempo real,
  pausa activa y gestión de crecimiento y secreto.
- **Cámara y escala:** vista global de ocho regiones y gestión abstracta de población y
  células, sin unidades individuales.
- **Base jugable.** Unity 6.3 LTS. El prototipo incluye la agenda de Cthulhu, los poderes
  ligados a los altares y la comparación territorial del sacrificio.
- **Distribución.** La [demo pública](https://shamanllamagames.itch.io/the-awakening-of-cthulhu)
  ofrece la 0.15.0 con participación opcional en GTC Playtest Lab.

- **Duración actual y objetivo:** unos 7,5 minutos de simulación a 1× sin pausas; el objetivo
  confirmado es de 15 a 30 minutos por partida contando pausas y planificación (D02). En
  partidas internas duró entre 14 y 22 minutos; falta medir sesiones externas en la beta.

### Propuesta jugable

Eliges dónde iniciar, cómo crecer, dónde sacrificar, cuándo ocultarte, cómo usar la locura
regional, qué ramas del árbol de talentos abrir y dónde preparar tres sitios rituales. Cada
seguidor produce Influence y sostiene rituales, pero también sube el conocimiento global. Las
amenazas te obligan a elegir entre monedas distintas (Influence, meses de inactividad o
Dread + awareness), y el cierre cambia según el remate que elijas.

En Oceanía, perder 40 de 110 fieles detiene el altar. Perder 40 de 120 permite sostenerlo.
[Las seis propuestas](gdd/02_Game_Design/Propuestas_de_diseno.md) exploran qué necesita saber
el jugador para elegir entre esa pérdida, el costo de otra orden y la visita de Vale.

### Objetivos confirmados y filosofía de diseño

- **Experiencia buscada (D03, D04, D09):** mezcla de estrategia, narrativa y horror en un
  archivo nocturno de culto entre 1908 y 1926. La agenda interrumpe el reloj para que el
  jugador decida cómo responder. El rechazo del mecenas vuelve en el censo y el destino de
  Inez cambia lo que cobra el visitante. Queda por validar el ritmo de las páginas.

- **Filosofía de balance (D25):** el ajuste fino de balance va al final del proyecto. Al ser
  un juego single-player, la prioridad es que se sienta bien, ofrezca opciones reales y haga
  sentir inteligente al jugador cuando resuelve la partida.
- **Presentación (D06):** el arte procedural y los SFX sintetizados actuales son temporales.
  El plan con financiamiento es contratar un diseñador gráfico/ilustrador y un ingeniero de
  audio en Ecuador.

### Dos caminos de producción y entrega (D26)

1. **Camino 1 (base propia, sin grant):** completar y pulir la experiencia de Cthulhu (un solo
   Dios Antiguo) y publicarla en itch.io, posiblemente gratuita.
2. **Camino 2 (con Unity Fellowship de 50.000 USD, ventana de 12 meses de marzo 2027 a marzo
   2028):** contratar 1 diseñador gráfico/ilustrador ($3.000 por 2 meses) y 1 ingeniero de
   audio ($3.000 por 2 meses); sumar a Nyarlathotep y Shub-Niggurath como futuros Old Gods;
   añadir eventos escritos y epílogos; hacer campaña orgánica en redes y asistir a gamescom
   latam (abr. 2027) y gamescom Alemania (ago. 2027); registrar la marca del juego en Ecuador y EE. UU.
   y publicar en Steam en el Q1 2028.

El trabajo específico de cierre para Steam (Windows, Steamworks, mando, lector de pantalla e
idiomas) se deja para el tramo final del desarrollo (D07). Véanse
[Decisiones pendientes](gdd/00_Indice_y_Control/Decisiones_pendientes.md) y
[Alcance, roadmap y validación](gdd/09_Produccion/Alcance_y_validacion.md).

### Comprobación en beta abierta

Observar en las partidas públicas si una persona nueva entiende qué intenta lograr, por qué
crecer puede perjudicarla y si siente que sus elecciones de región, talentos y respuestas
cambian el curso de la partida.

Fuentes: [README](../README.md), [01. Overview](gdd/01-overview.md),
[README de Unity](../unity/README.md) y [registro de versiones](playtests/versiones.md).

---

## 2. Los tres Old Gods

**27 de diciembre de 2026 · Demo 0.15.0 · `alignment-13`**

Cthulhu es el único dios jugable. La [base técnica](gdd/08_Programacion_y_Technical_Design/Base_tecnica.md)
describe cómo registrar otro dios y qué sistemas comparten. Nyarlathotep y Shub-Niggurath
siguen en diseño de alto nivel.

### Premisa compartida (D04)

Juegas como el Old God: decides qué hacer con tus cultistas, cuándo manifestarte ante los
mortales y a quién controlar entre 1908 y 1926. Los tres dioses comparten el mismo motor
determinista en Unity (`Core/Rules`), el mapa mundial de 8 regiones, el marco de archivo
nocturno y la duración objetivo de 15 a 30 minutos, pero cambian cómo expandes la red, qué
tensiones manejas y cómo alcanzas el despertar.

Cada dios define su condición de victoria. Solo Cthulhu exige tres sitios, la alineación
y el rito final. Las condiciones concretas de los otros dos dioses siguen abiertas.

### Comparativa de alto nivel

| # | Old God | Estado | Fantasía y estilo de juego (alto nivel) | Qué aporta a la rejugabilidad |
| --- | --- | --- | --- | --- |
| 1 | **Cthulhu** (*The Dreamer Beneath R'lyeh*) | Implementado | Culto mundial clandestino o público que gestiona `Influence`, `Dread`, `Madness` regional y 3 sitios rituales hasta la alineación de 1924–1926. | Experiencia completa con 3 ramas de talentos (*Congregation*, *Hidden hand*, *Harbinger*) y 3 remates distintos (*The Great Procession*, *The world forgets*, *Dreams of R'lyeh*). |
| 2 | **Nyarlathotep** (*The Crawling Chaos*) | Futura feature (alto nivel) | Infiltración, engaño y control institucional: corrompe figuras públicas, prensa y gobiernos, y aprovecha la resistencia institucional a su favor para convertir la atención en caos controlado. | Cambia la lectura del mapa: las regiones escépticas e institucionales (como Europa o Norteamérica), hoy hostiles para Cthulhu, pasan a ser su terreno fuerte. |
| 3 | **Shub-Niggurath** (*The Black Goat of the Woods*) | Futura feature (alto nivel) | Crecimiento orgánico y fertilidad oscura: expansión acelerada hacia regiones vecinas, oleadas de seguidores y sacrificios masivos frente a una contención física constante. | Invierte la tensión del juego: prioriza volumen territorial y empuje orgánico sobre el sigilo tradicional. |

### Alcance y principio de producción

- **Hoy** · Cthulhu es el juego completo que valida el loop, el árbol
  de talentos, la economía y el ritmo con jugadores reales.
- **Con financiamiento (Unity Fellowship, 12 meses desde marzo 2027):** Nyarlathotep y
  Shub-Niggurath se construyen sobre la misma arquitectura `Core/Rules` (cada uno con su
  propia identidad, árbol de talentos, giro mecánico y eventos/epílogos), manteniendo acotado
  el costo técnico y artístico.

---

## 3. Reglas generales y flujo de partida

**27 de diciembre de 2026 · Demo 0.15.0 · `alignment-13`**

### Premisa mecánica

Juegas como un Old God (Dios Antiguo). Hoy encarnas a Cthulhu entre enero de 1908 y septiembre
de 1926, y decides qué hacer con tus cultistas, cuándo manifestarte y a quién controlar. La
humanidad es tu recurso, el secreto es tu límite y las estrellas solo se alinean una vez.
Construyes células en ocho regiones, eliges talentos dentro de la partida, conviertes
seguidores y locura en Dread, preparas tres sitios rituales y sostienes el rito final dentro
de la ventana de alineación antes de que el mundo te descubra o venza el plazo.

### Pilares de diseño

1. **Crecer tiene consecuencias.** Un culto grande genera Influence y sostiene sitios, pero
   cada seguidor sube el conocimiento global (`Awareness`).
2. **Defender exige elegir.** Toda amenaza tiene tres respuestas garantizadas en monedas
   distintas: Influence y 12 meses de espera (`counter`), meses con la célula oculta
   (`scatter`), o Dread y awareness (`silence`). Al sostener tres altares también puedes
   devorar un recuerdo o desviar la investigación a otra célula.
3. **La ubicación cambia el plan.** El apoyo de un sitio depende de la población total de su
   región. Además, el escepticismo, la resistencia institucional y el `Mysticism` cambian lo
   que cuesta reclutar, manifestar y defender.
4. **Todos los plazos están a la vista.** La alineación, la awareness, el margen del rito, la
   preparación de cada sitio y las amenazas se muestran en pantalla. Perder se siente como el
   resultado de tus decisiones previas, no de una tirada oculta.

### Elegir la congregación

Al preparar una orden, el jugador puede comparar regiones antes de gastar. En el sacrificio
elige dónde convertir seguidores en poder. En el censo decide si pierde fieles para proteger
a otra congregación. La [decisión D28](gdd/02_Game_Design/Experiencia_y_loops.md#quién-paga-el-costo)
comparte el cálculo del apoyo entre ambas situaciones.

### Fases de una partida

| Fase | `GameState.Status` | Qué ocurre |
| --- | --- | --- |
| Colocación | `placing` | Eliges región inicial (`GameEngine.PlaceStartingFoothold`). El tiempo está detenido. |
| Preparación | `playing` | Meses 0 a 199 (ene. 1908 a ago. 1924): expandes la red, tomas talentos al abrirse sellos, gestionas visibilidad y `Madness`, y preparas 3 sitios. |
| Alineación | `alignment` | Mes 200 (sept. 1924): el reloj pausa y se abre la ventana de 24 meses (`Balance.AlignmentMonths`) para iniciar el rito. |
| Rito final | `awakening` | Sostienes 3 sitios listos durante 12 meses acumulados (u 8 con *The Great Procession*) en tres fases con decisiones propias (*The Dreams*, *The Breach* y *The Waking*). |
| Resuelta | `won` / `lost` | La partida termina con su código en `GameState.ResultCode`. |

El calendario dura `Balance.PreparationMonths` (200) + `Balance.AlignmentMonths` (24) = 224
meses (`Balance.Deadline`). A velocidad 1× cada mes dura `Balance.SecondsPerMonth` (2 segundos),
unos 7,5 minutos sin pausas. Cthulhu solo puede iniciar el rito durante la alineación
(`CthulhuRite.AwakeningReason`). Cada Old God define cuándo se comprueba su victoria.

### Ciclo mensual

Cada mes simulado corre en `GameEngine.AdvanceSimulation` en este orden:

1. Avanza el calendario (`ElapsedMonths`), regresan las células dispersas cumplidas y se
   procesa el decaimiento o contagio de `Madness`.
2. Se resuelve el mundo (`Director.ResolveWorld`): vencen las oportunidades caducadas y golpean
   las amenazas cuyo plazo llegó a cero.
3. Entra el ingreso de Influence (`Derived.InfluencePerMonth`) y se paga el mantenimiento.
   Los sitios sin pago pasan a `Dormant`.
4. Por región: reclutamiento automático, deriva de exposición, Dread de `Madness`, avance de preparación de sitios
   (más aceleración por `Madness`) y awareness mensual por sitios, células públicas o `Madness`
   alta. Hasta el mes 200 inclusive, tener al menos un sitio listo suma un mes de protección
   (máximo 48). La profetisa aporta 1 Dread al mes mientras su célula esté activa.
5. Sube la `Awareness` global según la fracción de la humanidad que sigue al culto
   (`Derived.CultShare`, sin contar células públicas si tienes *Open worship*).
6. Si el rito está activo y hay 3 sitios listos y apoyados, avanza 1 mes (`FinalProgress`).
7. Se comprueban en orden: victoria, derrota por awareness (100) y derrota por calendario
   (mes 224).
8. El director mueve a Vale cuando vence su plazo. En Normal hace tiradas de amenazas cada
   7 meses durante la preparación y cada 4 desde el mes 200. Easy y Hard mantienen el
   intervalo de 4 meses. Las oportunidades se revisan cada 12 meses en las tres dificultades.

Las acciones del jugador no consumen meses; las limitan la Influence, el Dread, los seguidores,
los sellos de talentos y los cooldowns. Pausar para pensar y actuar es parte normal del juego.

### Victoria y derrotas

- **Victoria (`awakened`):** inicias el rito dentro de la ventana (con 3 sitios listos y
  `Balance.FinalDread` = 100 Dread) y acumulas los meses requeridos antes del mes 224. El
  progreso es acumulativo. Perder apoyo detiene el rito incluso si la última ofrenda llenó
  el medidor. La victoria se comprueba al avanzar el mes con tres sitios activos.
- **Derrota por conocimiento global (`world_awareness`):** `Awareness` llega a 100 y la partida
  termina al instante ese mes.
- **Derrota por calendario (`deadline`):** llega el mes 224 sin completar el rito.
- **Cierre voluntario (`conceded`):** si el rito aún no empezó y `Forecast.Margin` confirma que
  ya no cabe antes del mes 224, `GameEngine.CanConcede` permite cerrar la partida como derrota
  (`GameEngine.Concede`) sin esperar meses vacíos.

### Determinismo

Cada partida queda determinada por su semilla (`Seed`), la dificultad y la secuencia de
acciones. El RNG (`Rng.Next`) vive en `GameState.RngState` y solo avanza en el director.
Previsualizar una acción (`GameEngine.PreviewAction`) nunca consume azar ni cambia el estado,
lo que permite correr las trazas grabadas y el bot de medición en `core-tests/`.

---

## 4. Economía

**Previsión actualizada a 0.15.0 · `alignment-13`.** La base económica procede de `alignment-7`. Los valores ejecutables están en `Balance.cs`, `GameData.cs`, `Derived.cs` y `GameEngine.cs`.

Tres magnitudes sostienen la economía: **Influence**, **Dread** y **Followers**. Solo las dos
primeras se gastan como moneda; los seguidores son a la vez motor económico, apoyo ritual y
riesgo de visibilidad ([04 — Visibilidad y awareness](gdd/04-visibility.md)).

### Influence

Es la moneda operativa global (sobornos, redes, reclutamiento, talentos y defensa).

**Ingreso mensual (`Derived.InfluencePerMonth` y `Derived.NetInfluencePerMonth`):**

```
ingresoBruto = Σ ingresoRegional(r) × AwarenessDrag(state)
ingresoRegional(r) = 0 si la célula está dispersa o sin seguidores;
                     si no, Followers × InfluencePerFollower + 1,2 (si hay celebridad secreta)
ingresoNeto = ingresoBruto − (sitiosFinanciados × SiteUpkeep)
```

- **Lastre por awareness (`Derived.AwarenessDrag`):** cuanto más sabe el mundo del culto, menos
  rinde cada seguidor. Un culto grande y expuesto gana menos por cabeza que uno discreto.
- **Mantenimiento de sitios (`Balance.SiteUpkeep` = 1/mes por sitio):** se descuenta cada mes.
  Si no alcanza la Influence para pagarlo, el sitio queda **inactivo (`Dormant`)** ese mes: no
  avanza su preparación ni cuenta para el rito final.
- **Tope (`Balance.InfluenceCap` = 4000):** límite técnico de validación, no objetivo de juego.

**En qué se gasta Influence:** reclutamiento inmediato (`recruit`), expansión (`expand`),
ocultar evidencia (`conceal`), enterrar el registro (`bury`), obstruir amenazas (`counter`),
restaurar sitios dañados (`restore`), financiar sitios (`prepare`), aprovechar presagios o
convertir figuras (`exploit`, `convert`) y comprar nodos del **árbol de talentos**
(`GameEngine.TalentCost`: `40 + 25n` en Normal/Hard; `30 + 20n` en Easy).

### Dread

Es la moneda ritual y de terror. Tope real: `Balance.DreadCap` (400), lo bastante bajo como
para impedir acumularlo sin límite antes de los sitios caros.

**Fuentes de Dread:**

1. **Sacrificio (`sacrifice`):** consume 40 seguidores locales a cambio de **25 Dread** (35 con
   *Red altars*) y deja **+10 de Madness** local (+20 con *Dreams of R'lyeh*). Cooldown regional
   de 6 meses y suma exposición.
2. **Madness regional (`GameEngine.MadnessDreadTotal`):** cada región con célula rinde
   **`Madness / 20` de Dread por mes**, hasta `DreadCap`. Mantener alta la Madness implica
   seguir manifestando o sacrificando (baja 1/mes) y pagar su riesgo en amenazas y awareness.
3. **Pesadilla compartida (`nightmare` + `exploit`):** oportunidad puntual que entrega un
   bloque de Dread.
4. **Talento *Martyrs*:** cada amenaza que golpea otorga 1 Dread por cada 3 seguidores perdidos.
   Desde 0.16.0 también deja 8 meses sin amenazas nuevas a las células vecinas.

**En qué se gasta Dread:** manifestaciones (`manifest`: 20, o 15 con *Red altars*), silenciar
amenazas (`silence`: 20 por severidad, o 13 con *Red altars*), financiar sitios con precio
creciente (`Balance.SiteDreadCosts`: **60, 100, 160**) e iniciar el rito final
(`Balance.FinalDread`: **100**).

#### El sacrificio como intercambio central

**Previsión de 0.15.0.** El expediente compara dos tasas netas del mismo instante, antes
y después de la orden. Descuenta mantenimiento y aplica la penalización de Awareness al ingreso
bruto mundial. Perder 40 fieles que tributan resta 0,56 brutos al mes. Con 30 de Awareness
y todo lo demás igual, la caída neta es 0,56 × (1 − 30/150) = **0,448**. La interfaz muestra
ambas tasas con dos decimales. Si desaparece la célula, también cesan los ingresos de su
mecenas y el mantenimiento de su altar. Si el sueño adelanta el rito, el cálculo incorpora
la nueva Awareness. Reclutamiento y acontecimientos futuros pueden cambiar la tasa.

Sacrificar hace cuatro cosas a la vez:

1. Entrega Dread inmediato y **Madness** regional (que seguirá rindiendo Dread y acelerando
   sitios).
2. Mueve seguidores de forma permanente a `Losses` ([03 — Población](gdd/03-population.md)).
3. Reduce tus ingresos y frena el **crecimiento futuro** de `Awareness` (no borra la awareness
   ya acumulada).
4. Con *Dreams of R'lyeh* durante el rito final, adelanta el rito 1 mes (o 2 meses si la región
   tiene 30+ Madness) siempre que queden tres sitios con apoyo, a cambio de +2 awareness.

### Followers (Seguidores)

Viven por región, nunca en una reserva global. 500 seguidores repartidos en cinco regiones no
equivalen a 500 en una sola, porque el apoyo ritual, las amenazas y los sacrificios son
regionales.

### Dos maneras de perder cuarenta fieles

| Orden | Quién paga | Efecto inmediato antes de aplicar topes |
| --- | --- | --- |
| Sacrificio básico | La célula elegida con 40 fieles o más | +25 Dread, +10 Madness y +12 Exposure local. Si no queda nadie, se pierde la célula y su altar |
| Entrega en el censo | La mayor célula activa, con al menos 60 fieles | Pierde 40 sin obtener poder ni sumar exposición |
| Entrega por otra congregación | Otra célula activa con al menos 60 fieles | Pierde 40 y recibe +8 Exposure local. La mayor conserva sus fieles |

El censo exige que queden 20 fieles. El sacrificio puede consumir la célula entera.
Si el jugador prefiere conservar a todos, puede falsificar el registro por 25 Influence
(40 si rechazó al mecenas) y 8 Exposure en la región investigada, o callar y atraer a Vale
a esa región en 12 meses. [Consecuencias narrativas](gdd/04_Narrativa/Mundo_y_narrativa.md).

### Costes variables principales

Los precios comunes están en `GameData.Actions`. El catálogo completo de la partida está en `GameState.God.Actions`. Los costes calculados dinámicamente son:

| Acción / sistema | Fórmula en código | Notas |
| --- | --- | --- |
| `counter` (Obstruir) | `30 × severidad` (×⅔ con *Quiet friends*) | `GameEngine.CounterCost`; 12 meses de cooldown regional |
| `silence` (Silenciar) | `20 × severidad` Dread (`13` con *Red altars*) + `3 × severidad` awareness (`2` con *Mute witnesses*) | `GameEngine.SilenceCost`; 12 meses de cooldown regional |
| `conceal` (Ocultar) | `20 + awareness/2` si el efecto mundial está listo; `20` si solo limpia exposición local | `GameEngine.ConcealCost`; efecto mundial descansa 6 meses (9 en Hard) |
| `bury` (Enterrar) | `50 + BuryStep × usosPrevios` (`+15` Easy, `+35` Normal, `+40` Hard) | `GameEngine.BuryCost`; quita 5 de awareness y suma +8 exposición |
| `restore` (Restaurar) | `30 × mesesRecuperados` | `GameEngine.RestoreCost`; recupera mitad (o todos con *Contingency*) |
| `prepare` (Sitio) | `40` Influence + `60 / 100 / 160` Dread según sitios financiados | `GameEngine.SiteDreadCost` + `1` Influence/mes de mantenimiento |
| Talentos | `40 + 25 × tomados` (`30 + 20 × tomados` en Easy) | `GameEngine.TalentCost`; limitado además por sellos abiertos |

*The world forgets* (remate de *Hidden hand*) no cuesta Influence ni Dread al invocarse una vez
por partida: su precio son 6 meses con todas las células dispersas (sin ingreso ni avance).

### Previsualización y validación

`GameEngine.PreviewAction` es la autoridad única sobre si una acción es legal, cuánto cuesta
(incluyendo la `Awareness` que suma), qué produce y qué riesgos conlleva (por ejemplo, si
detendría el rito activo). La interfaz, las pruebas y el bot pasan por ella; `PerformAction`
revalida la vista previa antes de cobrar nada.

---

## 5. Población, Mysticism y Madness

**27 de diciembre de 2026 · Demo 0.15.0 · `alignment-13`**

### Los cinco grupos poblacionales

Cada región divide su población en cinco cubetas (`Population` en `GameState.cs`):

| Grupo | Significado |
| --- | --- |
| `Unaware` | Personas ajenas a lo sobrenatural. Reclutables. |
| `Deniers` | Personas que rechazan lo sobrenatural. Solo se reclutan tras convertirlas con una manifestación. |
| `Believers` | Personas que aceptan lo imposible pero aún no entran al culto. Se reclutan antes que `Unaware` y suben la presión de amenazas. |
| `Followers` | Tu culto en la región. Genera Influence, sostiene sitios y sufre bajas. |
| `Losses` | Bajas permanentes por sacrificios, decisiones narrativas u oposición. |

### Invariante de conservación

La suma de los cinco grupos equivale siempre a la capacidad fija de la región:

```
Derived.Capacity(r) = Unaware + Deniers + Believers + Followers + Losses = PopulationWeight × 100
```

Los ocho pesos suman 100, así que el mundo tiene 10.000 personas (`GameData.WorldPopulation`).
Como el apoyo requerido por un sitio depende de `Capacity(r)`, el código y las pruebas siempre
mueven gente entre grupos (`Derived.Recruit`, `Derived.LoseFollowers`) y nunca asignan
`Followers` de forma directa.

### Composición inicial y rasgos regionales

Al iniciar la partida (`GameEngine.CreateGameState`), cada región reparte su población entre
`Deniers` (según `Skepticism`) y `Unaware`. Al fundar la primera célula (`PlaceStartingFoothold`)
reclutas `Balance.StartingFollowers` (100) seguidores.

Cada región tiene tres rasgos fijos en `GameData.Regions`:
- `Skepticism`: fija el muro inicial de negadores.
- `InstitutionalResistance`: multiplica la presión de amenazas ([05](gdd/05-opposition.md)).
- `Mysticism`: cambia cuánto cuesta y cuánto rinde manifestar lo imposible.

### Reclutamiento

La reserva reclutable es `Unaware + Believers` (`Derived.Recruitable`), consumiendo primero
`Believers`.

El reclutamiento automático mensual (`Derived.RecruitmentPerMonth`) se detiene si la célula está
dispersa o vacía. Cuando está activa parte de `0,6 + Followers × 0,0075` y se multiplica por:

- Culto público: `×2,0` (o `×2,5` con *Open worship*).
- Talento *Swelling flock*: `+35 %`.
- Backlash: `×0,55` tras hacer pública la célula o revelar una figura.
- Madness: bono pequeño `1 + Madness / 500`.
- Dificultad: `×1,2` en Easy, `×1,0` en Normal y `×0,85` en Hard.
- Lastre por awareness (`AwarenessDrag`): aplica a todas las células salvo las públicas cuando
  tienes *Open worship*.

La acción `recruit` suma un bloque inmediato de hasta 60 seguidores (32 Influence, +10 de exposición, 18 meses de
cooldown regional). Sirve sobre todo para arrancar células o reponer bajas tras un golpe.

### Manifestaciones y Mysticism

`manifest` gasta Dread (20, o 15 con *Red altars*; 18 meses de cooldown) para convertir
`Deniers` y `Unaware` en `Believers` y dejar +20 de Madness regional. Es la única forma de
romper el muro de negadores.

En una región de Mysticism `m` (pivote `Balance.MysticismPivot = 50`):
- Awareness generada (`Derived.ManifestAwareness`): `round(8 × (1 − (m − 50)/100))`, desde 6
  en África (`m=70`) hasta 10 en Europa (`m=30`).
- Conversiones (`ManifestDeniers`, `ManifestUnaware`): `round(65 × (1 + (m − 50)/100))`
  negadores y `round(50 × (1 + (m − 50)/100))` desprevenidos (de 78/60 en África a 52/40 en
  Europa).

El panel regional resume este rasgo en una línea mediante `Derived.MysticismNote`.

### Madness (locura regional)

`Madness` va de 0 a 100 por región. Sube +20 al manifestar y +10 al sacrificar (+20 con
*Dreams of R'lyeh*), y baja 1 por mes (`Balance.MadnessDecay`). Con *Dreams of R'lyeh*, cada
región con 30 o más contagia +2 al mes a cada vecina con célula (+1 neto tras el decaimiento).

Mientras la región tiene célula activa, la Madness produce beneficios y riesgos al mismo tiempo:

| Efecto | Regla en 0.15.0 | Referencia en código |
| --- | --- | --- |
| Dread pasivo | `+Madness / 20` de Dread por mes (hasta `DreadCap`) | `GameEngine.MadnessDread` |
| Aceleración de sitio | Un sitio financiado, activo y con apoyo gana `+Madness / 100` meses extra de preparación al mes (fracción en `Site.Quickening`) | `GameEngine.MadnessQuickens` / `MadnessHaste` |
| Reclutamiento | Bono pequeño `1 + Madness / 500` | `Derived.RecruitmentPerMonth` |
| Presión de amenazas | Suma `+Madness / 400` a la presión regional | `Director.ThreatPressure` |
| Umbral alto (`≥ 50`) | Una célula oculta sin sitio atrae sociedades ocultistas en lugar de investigadores y la región suma `+0,05` de awareness mundial al mes | `GameEngine.MadnessHigh`, `Director.ScheduleThreat` |

`GameEngine.MadnessText` resume en vivo qué produce la Madness en esa región.

### Pérdida de seguidores y colapso de célula

Entregar nombres en el censo mueve 40 personas de `Followers` a `Losses` en una sola región.
La capacidad regional y el umbral del altar se conservan. Si Oceanía entrega por África,
ninguna persona se muda a África. El expediente registra el favor entre congregaciones.

`Derived.LoseFollowers` traslada seguidores a `Losses`. Si una región cae a 0 seguidores, la
célula colapsa: termina el culto público, se cancela la dispersión y cualquier sitio ritual en
esa región se destruye por completo, incluida su inversión.

---

## 6. Visibilidad, exposición y awareness

**27 de diciembre de 2026 · Demo 0.15.0 · `alignment-13`**

**Prototipo local 0.16.0 · D29.** [Lo que sabe el mundo](gdd/02_Game_Design/Contrarritual.md#lo-que-sabe-el-mundo)
distingue la visibilidad de la organización de las pruebas que permiten descifrar el rito.
La demo conserva la derrota al llegar a 100 de Awareness.

Cada orden puede dejar evidencia en una región, aumentar el conocimiento mundial o hacer ambas cosas.

| | **Exposure (Exposición)** | **Awareness (Conocimiento global)** |
| --- | --- | --- |
| Alcance | Por región | Global (todo el mundo) |
| Qué representa | Evidencia local | Cuánto sabe la humanidad sobre el culto |
| Rango | 0–100 | 0–100 |
| Efecto | Frecuencia y severidad de amenazas locales | Frena ingresos y reclutamiento (`AwarenessDrag`), eleva severidad y **causa derrota** |
| Cómo baja | `conceal`, `scatter` (−10) y deriva natural de células ocultas hasta su piso | `conceal` (con descanso mundial), `bury`, *Scapegoats* y *The world forgets*. Sacrificar solo reduce su crecimiento futuro |
| ¿Es fatal? | No | **Sí, derrota inmediata al llegar a 100** |

### Exposición regional (`Exposure`)

Reclutar deja 10 de exposición, sacrificar 12, silenciar 6, enterrar 8 y restaurar 10.
Cada mes una célula pública gana 0,6 y una oculta pierde 0,36 hasta su piso de evidencia.

En el censo, falsificar deja 8 de exposición en la región investigada. Entregar los nombres
allí no añade exposición. Si otra célula paga, solo esa célula recibe 8, hasta el tope de 100.
Ninguna de las dos entregas eleva directamente la Awareness mundial. Callar programa la visita
de Vale a la región investigada.

**Pisos de evidencia:** una célula clandestina sin sitio puede bajar hasta 0; el culto público
impone un piso intermedio y un **sitio ritual financiado impone un piso alto permanente** (un
sitio nunca puede ocultarse por completo). La exposición alimenta tanto la probabilidad de
amenaza como su **severidad (1–3)**.

### Awareness mundial (condición de derrota)

Es la condición de derrota contra el crecimiento codicioso. Sube por tres vías:

1. **Tamaño del culto (`Derived.CultShare`):** cada mes suma `cultShare × 1,5`
   (`Balance.AwarenessPerCapita`). Con el talento **Open worship**, los seguidores de las
   células públicas dejan de contarse en este término (`Derived.OpenWorshipShare`).
2. **Actos llamativos (mostrados como precio rojo en la UI vía `GameEngine.AwarenessCost`):**
   - `expand` (fundar una célula): las cuatro primeras no suman. La quinta suma **+2**, la sexta
     **+4**, la séptima **+6** y la octava **+8** (`Balance.QuietCells`, `Balance.CellAwareness`).
     Cuenta las células activas en ese momento. *Desde 0.16.0.*
   - `reveal` (hacerse público): **+5 solo la primera vez** en cada región (0 con *Open
     worship*).
   - `manifest`: **6 a 10** según el `Mysticism` de la región.
   - `prepare` (financiar sitio) y `reveal_figure`: **+8**.
   - Una amenaza sin responder en una célula sin altar: **+2 por cada punto de severidad después
     del primero**, o sea 0, +2 o +4 (`Balance.UnansweredAwareness`). Con altar no suma.
     *Desde 0.16.0.*
   - `silence` (silenciar amenaza): **+3 por severidad** (**+2** con *Mute witnesses*).
   - `sacrifice` durante el rito con *Dreams of R'lyeh* (cuando adelanta el rito): **+2**.
3. **Visibilidad sostenida mensual:** sitios financiados, células públicas (0 con *Open
   worship*), regiones con célula y `Madness ≥ 50` (**+0,05/mes** cada una), y regiones
   públicas durante *The Great Procession* (**+0,3/mes** cada una).

#### Consecuencias

- **Lastre (`Derived.AwarenessDrag`):** `max(0, 1 − awareness / 150)`. Multiplica a la vez los
  ingresos de Influence y el reclutamiento (salvo células públicas con *Open worship*). Crea
  una espiral palpable mucho antes de llegar a 100.
- **Derrota (`world_awareness`):** al alcanzar `100`, la partida termina inmediatamente ese mes.

### Herramientas para gestionar y bajar la awareness

A diferencia de las primeras versiones, hoy existen varias palancas con costes distintos:

1. **Ocultar evidencia (`conceal`):** limpia hasta 25 de exposición local (12 meses de cooldown
   regional). Además quita **−3 de awareness mundial**, pero ese efecto mundial tiene un
   **descanso global de 6 meses** (`9` en Hard, `GameEngine.ConcealWorldCooldown`). Cuando el
   efecto mundial está listo y hay awareness, cuesta `20 + awareness/2` Influence; mientras
   descansa, cuesta solo `20` y limpia únicamente exposición local.
2. **Enterrar el registro (`bury`):** quita **−5 de awareness mundial** al instante desde
   cualquier célula, sin compartir el descanso de `conceal`. Cuesta `50 + BuryStep × usos`
   (`+15` Easy, `+35` Normal, `+40` Hard), suma +8 exposición y tiene 6 meses de cooldown
   regional.
3. **Talentos:**
   - **Open worship** (*Congregation*): evita el goteo y el conteo por tamaño de las células
     públicas y elimina el +5 al revelarse.
   - **Scapegoats** (*Harbinger*): cada amenaza que golpea baja la awareness en `1 × severidad`. En una
     célula sin altar el saldo queda en −1, 0 o +1 según la severidad.
   - **The world forgets** (*Hidden hand*, remate invocable una vez): quita **−25 de awareness**
     y disuelve todas las amenazas activas, dispersando toda la red durante 6 meses.
4. **Reducir el culto (`sacrifice`):** no resta awareness acumulada, pero reduce el goteo futuro.

### Culto público (`reveal` / `hide`)

Hacerse público duplica el reclutamiento automático (`×2,5` con *Open worship*), pero suma
exposición, impone un piso de evidencia, aplica `backlash` temporal y convierte futuras
amenazas en redadas (`raid`, con más bajas). `hide` termina el culto público pero deja la
exposición ya generada para que decaiga sola. Durante *The Great Procession*, ninguna célula
pública puede volver a la clandestinidad.

---

## 7. Oposición, amenazas y oportunidades

**27 de diciembre de 2026 · Demo 0.15.0 · `alignment-13`**

El mundo no es una IA rival independiente, sino un sistema de presión determinista
(`Director.Tick`) que reacciona a lo visible y arriesgado que se vuelve tu culto.

**Prototipo local 0.16.0 · D29.** [De las pistas al sello](gdd/02_Game_Design/Contrarritual.md#de-las-pistas-al-sello)
explica cómo una prueba verificada permite a las logias descubrir cómo contener
a Cthulhu. El jugador puede impedir el hallazgo o sabotear los círculos en el mapa.

### El censo y la visita de Vale

Al callar, el jugador cita a Vale en la congregación activa más numerosa en 12 meses.
Entregar los nombres en otra región deja allí evidencia que influye en la presión local.
El traslado por sí mismo no ordena una visita. Una visita con fecha y el riesgo de una
investigación futura son señales distintas.

### Cadencias del Director

Al cierre del mes, cada región con seguidores, sin amenaza pendiente, sin dispersión y
fuera de la tregua puede recibir una amenaza según su presión regional. La tirada puede
dejar todas las regiones en calma o activar varias a la vez.

| Dificultad | Preparación, meses 1 a 199 | Desde la alineación, mes 200 |
| --- | --- | --- |
| Normal | Cada 7 meses, del 7 al 196 | Cada 4 meses, empezando en el 200 |
| Easy y Hard | Cada 4 meses, del 4 al 196 | Cada 4 meses, empezando en el 200 |

En Normal, `Director.Tick` usa `Balance.NormalPreparationThreatMonths` hasta la alineación.
En los demás casos usa `Balance.ThreatRollMonths`. Se cuentan los meses desde el inicio
de la partida. Si una célula obstruye en el mes 7, su tregua de 5 meses vence en el 12.
La siguiente tirada llega en el 14 y la célula podrá volver a obstruir en el 19.

Este calendario rige las investigaciones, las redadas y las amenazas ocultistas aleatorias.
Financiar un sitio, usar una visión o atraer a Vale puede desencadenar una amenaza entre
tiradas. Vale conserva su ciclo de 12 meses. Las oportunidades también se revisan cada
12 meses y duran 8 meses.

En el mes 176 (`PreparationMonths − 24`), el director emite un aviso anunciando que al abrirse
la alineación (mes 200) se intensificará la caza contra los sitios rituales.

### Presión regional de amenazas (`Director.ThreatPressure`)

```
presión = ( 0,02
          + Exposure / 500
          + 0,10 si es pública
          + 0,12 si tiene sitio financiado
          + 0,60 extra en sitio financiado desde el mes 200 (caza de sitios)
          + Awareness / 1500
          + (Believers / poblaciónViva) × 0,15
          + Madness / 400
          + 0,05 desde el mes 100 )
          × dificultad.Pressure
          × (0,6 + InstitutionalResistance / 150)
```

Multiplicadores de `dificultad.Pressure`: **Easy ×1,0**, **Normal ×1,45**, **Hard ×1,15**
(Hard compensa su multiplicador más bajo con avisos más cortos, menos reclutamiento, menos
sellos y descansos más largos).

### Tipos de amenaza y severidad

Determinados al programarse (`Director.ScheduleThreat`):

| Tipo (`Kind`) | Cuándo aparece | Consecuencia adicional si golpea |
| --- | --- | --- |
| `investigation` | Célula clandestina sin sitio y `Madness < 50` | Bajas estándar (`8 %` × severidad, mín. `6 × sev.`) |
| `raid` | Célula con culto público (sin sitio) | Bajas mayores (`12 %` × severidad, mín. `8 × sev.`) |
| `occult` | Región con **sitio financiado**, o célula clandestina sin sitio con **`Madness ≥ 50`** | Si hay sitio, **quita meses de preparación** (`5` en Easy, `6` en Normal/Hard) |

Financiar un sitio dispara inmediatamente una amenaza `occult` en esa región.

- **Ventana de aviso:** Normal **10 meses** hasta el mes 60 y **7** después; Easy
  siempre 12 y Hard siempre 4. *Quiet friends* y un político secreto suman 2 cada uno.
- **Una a la vez al inicio:** hasta el mes 48 las tiradas aleatorias no abren otra amenaza si hay
  una pendiente. Si varias regiones la atraen, cae en la de mayor presión.
- **Severidad (`1–3`):** `clamp(1 + floor((Exposure + Awareness) / 60), 1, 3)`. Escala tanto el
  daño del golpe como el coste de obstruir o silenciar.

### Las tres respuestas y el respiro

Cada amenaza admite tres respuestas garantizadas (`Threats.Responses`), pagadas en monedas
distintas:

| Respuesta | Precio y coste secundario | Cooldown / respiro |
| --- | --- | --- |
| **Obstruir (`counter`)** | `30 × severidad` Influence (`×⅔` con *Quiet friends*) | 12 meses regional · deja **5 meses de respiro** |
| **Dispersar (`scatter`)** | Gratis en monedas; la célula queda oculta **8 meses** (**5** con *Sleeper cells*): no recluta, no ingresa, deja de ser pública, **detiene su sitio y el rito si lo sostiene**, baja −10 exposición y no atrae amenazas mientras dura | 24 meses regional · sin respiro extra al volver |
| **Silenciar (`silence`)** | `20 × severidad` Dread (`13` con *Red altars*), `+3 × severidad` awareness (`+2` con *Mute witnesses*) y `+6` exposición | 12 meses regional · deja **5 meses de respiro** |

- **Respiro (`Balance.ThreatGraceMonths` = 5):** tras obstruir o silenciar, la región queda
  exenta de nuevas tiradas de amenaza durante 5 meses (`GameEngine.ThreatGraceLeft`) para
  evitar cadenas de golpes imposibles sobre un mismo sitio.
- **Amenaza acorralada (`Threats.Cornered`):** al aparecer una amenaza, `Threats.Options`
  evalúa las tres respuestas; si no puedes obstruir ni silenciar en ese momento, la UI marca la
  amenaza como acorralada (solo queda dispersar o soportar el golpe).
- **Soportar el golpe (`Director.ResolveWorld`):** aplica `Threats.Consequences` (la misma
  función que muestra el pronóstico), suma +5 exposición. En una célula sin altar, el golpe sale
  en los periódicos y suma `2 × (severidad − 1)` de awareness mundial: nada con severidad 1, +2 con
  severidad 2 y +4 con severidad 3 (`Balance.UnansweredAwareness`). Con altar el precio sigue siendo
  su preparación y su apoyo. El pronóstico lo muestra antes de que caiga. Después registra en
  `Site.Recoverable` los meses perdidos por una amenaza ocultista (para `restore`), y activa
  *Martyrs* (+Dread por bajas) o *Scapegoats* (−1 de awareness por severidad, que se resta de lo
  anterior) si están tomados.
- **Células mártires (0.16.0):** con *Martyrs*, cada golpe que cuesta fieles deja 8 meses sin
  amenazas aleatorias nuevas a las células vecinas (`Balance.MartyrGraceMonths`). La célula
  golpeada no recibe ese respiro. La decisión es qué célula junto a los altares se entrega y
  cuáles se defienden. Las amenazas ya anunciadas siguen su curso.
- **Disolución global:** invocar *The world forgets* cancela todas las amenazas activas del mapa
  a cambio de dispersar toda la red 6 meses.

### Oportunidades

Desde el mes 60 llega un presagio al año y dura 8 meses (`Director.Omen`). Los tipos se turnan y se
salta el que el culto no puede usar o pagar; el azar elige la región:

| Oportunidad | Acción | Efecto |
| --- | --- | --- |
| `nightmare` (Pesadilla compartida) | `exploit` (10 Inf) | Entrega un bloque inmediato de Dread |
| `eclipse` (Eclipse sin luz) | `exploit` (10 Inf) | Adelanta varios meses la preparación de un sitio incompleto |
| `celebrity` (Artista célebre) | `convert` (45 Inf) → `reveal_figure` | Secreta: `+1,2` Influence/mes. Al revelarse: hasta 60 reclutas y `+8` meses de sitio (+8 awareness, exposición y backlash) |
| `politician` (Ministro estudioso) | `convert` (45 Inf) → `reveal_figure` | Secreto: `+2` meses de aviso ante amenazas. Al revelarse: mismo efecto que artista y termina el bono secreto |

Su nivel real de uso frente a las amenazas queda como observación activa para la beta pública
([09 — Open problems](gdd/09-open-problems.md)).

---

## 8. Sitios rituales, árbol de talentos y rito final

**Estado:** calendario de `alignment-12` conservado en `alignment-13` (Unity `0.15.0`). Fuente de verdad en código: `Balance.cs`, `GameData.cs`, `GameEngine.cs` y `Forecast.cs`.

Tres sitios rituales preparados y sostenidos son la base para ganar. Todo el resto de la
economía y la defensa existe para financiar esos sitios, mantenerlos vivos y completar el rito
antes del cierre de la alineación.

**Prototipo local 0.16.0 · D29.** [La carrera durante la alineación](gdd/02_Game_Design/Contrarritual.md#la-carrera-durante-la-alineación)
describe un segundo rito que las logias solo pueden iniciar si descubren cómo restaurar
el sello. El pronóstico compara ambos plazos y el efecto de interrumpir un círculo.
Cada 6 meses con un altar listo antes de la alineación retienen un punto de ese sello.

### Apoyo regional (`Derived.SiteRequirement` / `Derived.Supported`)

El [sacrificio y el censo](gdd/02_Game_Design/Experiencia_y_loops.md#quién-paga-el-costo) anticipan
el apoyo restante con este mismo umbral. Perder apoyo interrumpe la preparación. Perder la
última persona en un sacrificio destruye la célula y su sitio.

Un sitio cuenta como apoyado cuando la célula **no está dispersa** y mantiene suficientes
seguidores locales respecto a la población total de la región:

```
requisito = max(60, round(Capacity(r) × 0,25))
```

Va de 75 seguidores en Oceanía a 450 en Asia del Sur. Esa es la principal asimetría del
mapa: las regiones pobladas rinden mejor para reclutar y sacrificar, mientras las regiones
pequeñas son mucho más baratas de sostener como sedes de sitios rituales. El apoyo se verifica
de forma continua: si cae por debajo del requisito, el sitio deja de progresar y deja de
contar para el rito hasta recuperar seguidores.

### Financiación y mantenimiento (`prepare`)

Financiar un sitio cuesta **40 Influence** más un coste creciente en Dread
(`Balance.SiteDreadCosts`: **60, 100 y 160** para el 1.º, 2.º y 3.º). Además:

- Impone un piso alto permanente de exposición local y suma **+8 de awareness**.
- Programa inmediatamente una amenaza ocultista (`occult`) en esa región.
- Exige **1 Influence/mes** de mantenimiento (`Balance.SiteUpkeep`). Si no alcanza la Influence
  para cubrirlo, el sitio queda `Dormant` ese mes (no avanza ni sostiene el rito).

Al financiar, `GameEngine.PreviewAction` usa `Forecast.NewSiteMonths` para contar los meses
de preparación con la Madness actual y los bonos disponibles. El último inicio del rito es el
mes 212 o el 216 con *The Great Procession* activa. En Normal, sin aceleración, se puede
financiar hasta el mes 188 o el 192 respectivamente.

### Preparación, aceleración y restauración (`restore`)

- **Duración:** **24 meses** en Normal y Hard; **20 meses** en Easy (`GameEngine.SiteMonths`).
  Un sitio gana 1 mes de preparación cada mes que esté activo, financiado y apoyado. Si pierde
  apoyo o se dispersa, se pausa sin perder lo ya avanzado.
- **Aceleración:**
  - **Madness regional:** suma `+Madness / 100` meses extra de preparación al mes mientras el
    sitio avanza (`Site.Quickening`; con 50 de Madness gana 1 mes extra cada 2 meses).
  - **Oportunidades:** explotar un eclipse (`eclipse`) o revelar una figura convertida
    (`reveal_figure`, +8 meses).
- **Daño y restauración (`restore`):** una amenaza ocultista ignorada quita preparación (`5`
  meses en Easy, `6` en Normal/Hard) y guarda esa última pérdida en `Site.Recoverable`.
  `restore` recupera la mitad redondeando hacia arriba (**todos** con *Contingency*) a **30
  Influence por mes** y +10 exposición (0 exposición con *Contingency*), una vez por pérdida.
- **Destrucción:** si una región cae a 0 seguidores, la célula y su sitio se destruyen por
  completo.

### Árbol de talentos y remates (`alignment-5` / `alignment-6` / `alignment-7`)

El árbol vive dentro de cada partida sin metaprogresión (D05). Tiene **3 ramas × 4 nodos** (12
en total): una raíz (tier 1), dos nodos medios mutuamente excluyentes (tier 2) y un remate
(tier 3) que requiere la raíz y cualquiera de los dos medios. Los sellos se abren por
calendario (**6 en Easy, 5 en Normal, 4 en Hard**), con coste creciente en Influence, de modo
que ninguna partida completa el árbol. Cada talento tomado registra y muestra lo que rindió
(`GameEngine.TalentYieldText`).

Entre partidas solo queda un registro: qué finales de Cthulhu se alcanzaron (cuatro despertares y
cuatro derrotas) y qué talentos se tenían al llegar a uno. Invita a probar otra rama o a buscar
otro final. Ninguna regla lo lee y no concede ventajas (D05). Abandonar una partida no anota nada.

| Rama | Raíz (tier 1) | Medios excluyentes (tier 2) | Remate (tier 3) — cambia cómo cierras |
| --- | --- | --- | --- |
| **Congregation** | *Swelling flock* (+35 % reclutamiento automático) | *Open worship* (público ×2,5, inmune al lastre y sin awareness por tamaño/goteo/revelar) vs. *Martyrs* (1 Dread por cada 3 bajas de amenaza; cada golpe deja a las células vecinas 8 meses sin amenazas nuevas, 0.16.0) | **The Great Procession:** con 5+ regiones públicas al iniciar, el rito pide **8 meses** (no 12); durante el rito cada región pública suma +0,3 awareness/mes y no puede ocultarse |
| **Hidden hand** | *Quiet friends* (+2 meses aviso, obstruir ⅔) | *Sleeper cells* (dispersar dura 5 meses, no 8) vs. *Contingency* (`restore` devuelve todos los meses sin exposición) | **The world forgets** (invocable 1 vez): **−25 awareness** y disuelve todas las amenazas, dispersando toda la red 6 meses (detiene el rito si corre) |
| **Harbinger** | *Red altars* (sacrificio 35 Dread, manifestar 15, silenciar 13/sev.) | *Mute witnesses* (silenciar suma +2 awareness/sev., no +3) vs. *Scapegoats* (amenaza que golpea quita 1 awareness/sev.) | **Dreams of R'lyeh:** sacrificios dejan doble Madness; regiones con 30+ contagian +2/mes a vecinas con célula; durante el rito cada sacrificio que deja 3 sitios apoyados adelanta el rito **1 mes** (**2** con 30+ Madness) a +2 awareness |

### El rito final y su previsión (`Forecast`)

1. Al llegar el mes 200 (`alignment`), el reloj pausa. Para iniciar (`CthulhuRite.StartAwakening`)
   se requieren **3 sitios listos** (`Derived.ReadySites`), **100 Dread** y estar dentro de la
   ventana. La duración requerida (`RiteMonthsRequired`: 12 u 8) se fija al comenzar.
2. El progreso es **acumulativo**: cada mes con 3 sitios listos avanza 1 mes. Desde el mes 200
   opera la caza de sitios (`+0,6` presión).
3. **Previsión y margen (`Forecast.Margin`):** calcula el inicio más temprano, el último inicio
   posible (`Deadline − RiteMonthsFor`) y el margen en meses sin aceleración. Para decidir si
   ofrece el cierre voluntario, `Fits` también considera los meses recuperables con una
   restauración asequible, la fracción acumulada de Madness y las células que se pueden
   hacer públicas este mes. Si falta el talento de la procesión, cuenta los sellos y la
   Influence para cada compra de la rama, incluidos los prerrequisitos. El jugador debe
   completar las compras y tener cinco regiones públicas antes de iniciar el rito corto.
   Los altares preparados pero dispersos o inactivos esperan el reagrupamiento o el próximo pago.
   Es una estimación optimista con los recursos actuales, sin predecir eventos futuros.
4. **Rito detenido (`Forecast.Rite`):** mientras el rito corre, indica si avanza este mes o qué
   sitios lo bloquean (`destroyed`, `dormant`, `scattered`, `unsupported`, `unprepared`). La
   vista previa de `scatter` y `sacrifice` avisa explícitamente si ejecutarlos detendrá el rito.

---

## 9. Mapa estratégico y ritmo de partida

**Versión 0.6 · 2026-12-27 · Demo 0.15.0 · `alignment-13`.** Duración objetivo de 15–30 min con pausas, pendiente de validación.

### Decisiones territoriales en 0.15.0

La [comparación de sacrificios](gdd/07_UI_UX/Interfaz_y_accesibilidad.md#comparar-antes-de-confirmar)
sustituye temporalmente los recuentos. El pacto también usa la red de ocho regiones. Cuenta
el mínimo de órdenes de expansión desde cualquier célula hasta el puerto disponible, pasando
por regiones con población reclutable. Si el puerto ya es vecino, lo indica. El vapor lleva
45 fieles en una travesía. En Oceanía aún faltarían 30 para los 75 del altar. La distancia se
expresa en órdenes, sin prometer una fecha de llegada.

### Comparar antes de confirmar

- En **Rites**, activa la comparación al pasar el puntero sobre **Sacrifice followers**,
  enfocar la orden con las flechas o tocar la fila. Cada cifra de la carta indica fieles restantes / requisito del
  altar. **STOP** indica que un altar financiado quedaría sin apoyo. **CELL LOST** indica pérdida
  de la célula. **LOCKED** indica una orden bloqueada. El expediente explica el motivo.
- **G** o **Compare on chart** abre la lista en pausa con las alertas regionales. Elegir una región
  solo cambia el expediente. Al cambiar de orden, salir de Rites o cerrar el expediente se recuperan
  los recuentos normales. La carta conserva el orden geográfico y no jerarquiza las opciones.
- Clic en la orden, Intro o **Review sacrifice** abre la confirmación con la misma previsión.
  Solo **Sacrifice · 40 faithful** cobra el precio. **Withdraw** o Esc cancela.
- En el censo, **Compare lists** muestra cada célula elegible, el apoyo resultante y la exposición
  adicional. Elegir una abre la revisión. Esc vuelve a la lista y luego a la página sin reanudar
  el reloj. **Submit list** abre Rites en la región que pagó. Si falta apoyo, el encabezado marca
  el altar detenido. Sin otra célula elegible se conserva la respuesta directa de la página.

### Función del mapa

La partida se desarrolla en un mapa mundial de ocho regiones conectadas. Las conexiones
limitan la expansión mientras exista alguna célula activa. Si toda la red cae, `expand`
permite reconstruir en cualquier región elegible siempre que haya recursos y población
reclutable. Desde 0.16.0, cada célula después de la cuarta suma Awareness mundial, 2 puntos
más cada vez, así que ocupar todo el mapa es una apuesta y no el plan por defecto. No hay secuencia de niveles lineales.

Las capacidades son abstracciones de juego (fotografía de
[GameData.cs](../unity/Assets/Awakening/Core/Rules/GameData.cs) al 2026-11-25; no
describen demografía ni instituciones reales):

| Región visible | ID | Peso poblacional | Mysticism | Resistencia institucional | Seguidores para apoyar un sitio |
| --- | --- | ---: | ---: | ---: | ---: |
| North America | `north_america` | 14 | 35 | 75 | 350 |
| South America *(antes Latin America en 0.9.0)* | `latin_america` | 12 | 65 | 45 | 300 |
| Europe | `europe` | 13 | 30 | 80 | 325 |
| Africa | `africa` | 15 | 70 | 35 | 375 |
| West Asia | `middle_east` | 10 | 60 | 70 | 250 |
| South Asia | `south_asia` | 18 | 65 | 50 | 450 |
| East Asia | `east_asia` | 15 | 35 | 85 | 375 |
| Oceania | `oceania` | 3 | 55 | 45 | 75 |

La capacidad regional es `PopulationWeight × 100` (10.000 personas en todo el mundo) y el
requisito de apoyo de un sitio es `max(60, round(capacidad × 0,25))`. Las adyacencias viven en [GameData.cs](../unity/Assets/Awakening/Core/Rules/GameData.cs).
La geometría usa [Natural Earth](../unity/Assets/Awakening/Licenses/NATURAL_EARTH.md).

Las regiones pobladas sirven mejor para reclutar, generar Influence y sacrificar; las
regiones pequeñas exigen menos seguidores para sostener un sitio ritual. Escepticismo,
resistencia institucional y `Mysticism` cambian el muro inicial de negadores, la presión de
amenazas y el coste/efecto de manifestar (`alignment-5`).

### Fases y cadencia actuales

1. **Colocación (`placing`):** elegir región inicial; el tiempo no avanza.
2. **Preparación (`playing`):** meses 0–199 (enero 1908 – agosto 1924). Expandir la red,
   tomar talentos al abrirse sellos, acumular Dread, gestionar `Madness` y preparar 3 sitios.
   En Normal, las tiradas aleatorias de amenazas se espacian 7 meses (14 segundos a 1×).
   En Easy y Hard se mantienen cada 4 meses (8 segundos a 1×).
3. **Alineación (`alignment`):** mes 200 (septiembre 1924). Pausa automática para revisar si
   el rito puede empezar. Desde aquí todas las dificultades tienen tiradas cada 4 meses.
   La ventana dura 24 meses (hasta mes 224, septiembre 1926).
4. **Rito final (`awakening`):** sostener 3 sitios listos durante **12 meses acumulados**
   (u **8 meses** con *The Great Procession*, y adelantable con *Dreams of R'lyeh*), mientras
   sube la caza de sitios (`+0,6` de presión).
5. **Resultado (`won` / `lost`):** victoria (`awakened`) o derrota (`world_awareness`,
   `deadline`, o cierre voluntario `conceded` cuando el rito ya no cabe).

Fotografía vigente en [Balance.cs](../unity/Assets/Awakening/Core/Rules/Balance.cs) y
[GameData.cs](../unity/Assets/Awakening/Core/Rules/GameData.cs):

- **Preparación de cada sitio:** **24 meses** en Normal y Hard; **20 meses** en Easy
  (`alignment-7`). Se acelera con `Madness`, eclipses o figuras reveladas.
- **Velocidad:** a 1× cada mes dura 2 segundos reales (~7,5 minutos de simulación completa
  sin pausas); la velocidad 2× acorta los tramos de espera y las pausas permiten planificar
  sin presión de reflejos.
- **Cualquier cambio de calendario** debe mover junto con él las cadencias del director,
  los avisos, las derivas mensuales y los meses de apertura de sellos de talentos.

### Objetivo de duración y medición en beta abierta

**Confirmado por dirección (D02):** partidas de **15–30 minutos incluyendo la pausa y la
planificación**. En las pruebas internas de `0.6.0` y `0.7.0` las partidas duraron 14 y 22
minutos. Con la beta pública abierta en itch.io toca medir con jugadores externos: tiempo
real de sesión, tiempo en pausa, momentos sin decisiones claras y si el ritmo de las cuatro
fases se siente bien antes de cualquier ajuste fino tardío (D25).

La [referencia de rituales](gdd/06-ritual-sites.md) detalla el margen, la aceleración y las
interrupciones; [08 — Design rationale](gdd/08-rationale.md) conserva el historial de la
compresión del calendario.

---

## 10. Mundo, narrativa y eventos escritos

**Versión 1.0 · 2026-12-27 · Agenda de Cthulhu (`alignment-13`, local).**

**Prototipo local 0.16.0 · D29.** [El primer altar y la reliquia](gdd/02_Game_Design/Contrarritual.md#el-primer-altar-y-la-reliquia)
abre la investigación de Vale. *They Know His Name* anuncia el descubrimiento de Cthulhu.
[El último manuscrito](gdd/02_Game_Design/Contrarritual.md#el-último-manuscrito) pone en juego el tercer círculo.

### Premisa e identidad del jugador (D04)

Juegas como un Old God (Dios Antiguo). Hoy encarnas a Cthulhu y, con el
financiamiento del grant, podrás elegir también a Nyarlathotep o Shub-Niggurath
([Old_Gods.md](gdd/02_Game_Design/Old_Gods.md)). Entre enero de 1908 y septiembre de 1926
decides qué hacer con tus cultistas, cuándo manifestarte ante los mortales y a quién controlar
para despertar durante la alineación astral (alrededor del 23 de marzo de 1925, fecha del
surgimiento de R'lyeh en *The Call of Cthulhu*).

La humanidad responde a las señales, al tamaño del culto, a la locura regional y a los
rituales; si te descubre por completo, la red cae. Las figuras convertibles son arquetipos
genéricos (*celebrated artist* y *minister*).

### Crónica y desenlace

- **Crónica sistémica:** la historia de cada partida sale de tus acciones, manifestaciones,
  amenazas, respuestas, oportunidades, sitios interrumpidos, talentos y desenlace.
- **Marco de época (D09):** la interfaz presenta el archivo secreto de 1908–1926 (expedientes,
  recortes de prensa, telegramas, libro mayor y fechas reales), sin renombrar mecánicas para
  que todo siga siendo legible.
- **Hecho fechado al cierre:** la pantalla final resume la causa de victoria o derrota con un
  dato fechado sacado de la propia partida (`Notes.DatedFact`).

### Decisiones en la partida local

Desde `alignment-10` los primeros años siguen una agenda anunciada. Abre un pacto: un mecenas
(una contralto, un actor o una violinista) o un vapor hacia otro continente. Solo uno llevará tu
sueño, y el rechazado lo recuerda. Siguen el pabellón de los que no duermen, la pintora, el censo
de los desaparecidos y el visitante de la puerta. Los plazos y precios están en
[Experiencia y loops](gdd/02_Game_Design/Experiencia_y_loops.md).

#### Calendario de las primeras decisiones

| Evento | Cuándo | Elección | Consecuencia posterior |
| --- | --- | --- | --- |
| The Salon and the Steamer | Con 45 Influence, o en el mes 14 | Mecenas (45 Influence, +1,2/mes), célula lejana (30 Influence, 45 fieles, +2 awareness) o ninguno | El puerto rechazado cuesta 50 hasta el mes 36. El mecenas rechazado encarece el censo |
| The Sleepless Ward | Mes 18 | +30 Dread y +5 awareness por 10 Influence, o +20 Madness | La Madness acelera un altar y atrae ocultistas |
| The Painter | Mes 28 | +80 fieles y Madness, un profeta (+1 Dread/mes, +6 awareness) o quemar los cuadros | El visitante cobra esta elección. Quemar retrasa a Vale al mes 90 |
| The Census of the Missing | Mes 38 | 25 o 40 Influence, 40 fieles o callar | Callar trae a Vale en 12 meses. Desde [D28](gdd/02_Game_Design/Experiencia_y_loops.md#quién-paga-el-costo) se puede trasladar la entrega |
| The Thirteenth Visitor | 24 meses después del pintor | +45 Dread y +4 awareness, o −4 awareness y 12 meses de tregua | Se pierde hasta 30 fieles, el profeta o la ventaja sobre Vale |

Reglas de la agenda:

- El azar solo elige el puerto y el mecenas. Pasan al menos 8 meses entre eventos (12 en Easy).
- Siempre hay una opción que un culto pobre puede tomar. En el pacto, cada Influence que falta
  cuesta 2 fieles y la célula conserva al menos 20.
- Las opciones del pacto se excluyen. No hay forma de volver por la rechazada.

#### El censo de los desaparecidos

A partir del mes 38, cuando lo permite el intervalo de la agenda, el funcionario llega a la
célula activa más numerosa. Por ejemplo, si es África y se rechazó al mecenas, este se ofrece
a declarar. El jugador tiene tres respuestas.

| Respuesta | Consecuencia si África recibe el censo |
| --- | --- |
| Falsificar | África gana 8 de exposición. Cuesta 40 de influencia por el testimonio, o 25 si el mecenas es aliado. |
| Entregar cuarenta nombres | Si paga África, pierde 40 fieles. Si paga Oceanía, pierde allí los 40 y suma hasta 8 de exposición local. En ambos casos deben quedar al menos 20 en la célula que paga. |
| Callar | Vale visitará África en 12 meses. |

Si el altar de Oceanía tenía 110 fieles, la lista lo deja en 70 de los 75 necesarios.
La preparación se detiene y se conserva lo avanzado. Recuperar cinco fieles restablece
el apoyo. Con 120 quedarían 80 y se mantendría el apoyo. El censo nunca otorga Dread ni Madness.

En el censo, la crónica distingue a la congregación a la que buscaba el funcionario de la que
entregó los nombres. Si Oceanía pagó por África, al volver a Oceanía el expediente recuerda
el favor incluso si el altar ya recuperó el apoyo o la crónica descartó esa entrada. La deuda
es un recuerdo persistente. No modifica la lealtad ni añade otra moneda.

#### Otras decisiones y sus consecuencias

Desde el mes 28, Inez presenta sus cuadros en Buenos Aires si hay una célula activa en
Latinoamérica. En otro caso se dirige a la congregación activa más numerosa. Inspirarla
aumenta seguidores y locura, ungirla produce Dread mensual y quemar sus cuadros elimina
evidencia. Dos años después reaparece la puerta de sus pinturas. La primera elección cambia
el relato y lo que cobra el visitante si le abres.

El primer expediente de Vale y la emisión de radio al llegar a 40 de awareness abren otras dos
decisiones. El rito añade tres páginas, una por fase. La interfaz detiene el reloj y conserva
las elecciones al guardar. La victoria incluye un cierre distinto para la Procesión, Sueños,
Olvido y el rito común.

Esta versión puede presentar hasta diez páginas. Varias tienen dos alternativas. Queda por
validar el ritmo con jugadores y ampliar la variedad hasta el objetivo de D13.

### Diseño confirmado de eventos escritos y epílogos (D13)

La visión original de D13, del 25 de noviembre, sirve para comparar el ritmo deseado con las diez páginas posibles de la agenda actual. Las cifras siguientes son objetivos históricos.

- **Frecuencia:** 5 a 8 eventos por partida (uno cada 25 a 35 meses) para sumar narrativa y
  horror sin estirar la partida fuera de los 15–30 minutos.
- **Interactividad y claridad mecánica:** cada evento pausa el reloj y muestra una hoja o
  telegrama en voz lovecraftiana sobre un suceso ficticio de 1908–1926 (sin hechos históricos
  reales), con entre 3 y 5 opciones. Cada opción muestra su coste, efecto y riesgo exactos
  antes de hacer clic.
- **Dos pools de contenido:**
  1. **Pool compartido de época (1908–1926):** sucesos disparados por hitos globales o
     regionales válidos para cualquier dios (umbrales de `Awareness` 25/50/75, primera región
     con `Madness ≥ 50`, financiación del primer sitio, apertura de la alineación).
  2. **Eventos propios de cada Old God:** sucesos exclusivos que refuerzan la identidad de
     cada dios (Cthulhu primero; luego Nyarlathotep y Shub-Niggurath).
- **Epílogos diferenciados:** una hoja final escrita según el Old God, el remate con el que
  ganaste (*The Great Procession*, *The world forgets*, *Dreams of R'lyeh* o rito estándar) o
  la causa de derrota (`world_awareness`, `deadline`, `conceded`).
- **Feedback visual y auditivo progresivo (D06):** al incorporar al diseñador gráfico/ilustrador
  y al ingeniero de audio, el aspecto del escritorio, las viñetas de eventos, la música
  adaptativa y el ambiente sonoro reaccionarán al avance de `Awareness`, `Madness` y la
  cercanía de 1925.

#### Ejemplo de referencia (no implementado aún)

> **TELEGRAMA · MARZO 1914: «Un vapor ballenero regresa sin tripulación al Pacífico Sur»**
> *(Disparador: primera región con `Madness ≥ 50`, pool de Cthulhu)*
> Un casco a la deriva aparece frente a las costas de Oceanía con diarios llenos de geometría
> imposible. Los periódicos locales ya preguntan qué ocurrió cerca de `47°9′S`.
> - **1. Reivindicar el presagio:** +15 `Madness` en Oceanía, +40 `Believers`, +6 `Awareness`.
> - **2. Hundir el expediente en la capitanía:** −35 `Influence`, −10 `Exposure`, 0 `Awareness`.
> - **3. Alimentar los sueños de los estibadores:** −20 `Followers` locales, +20 `Dread`.
> - **4. Dejar que la historia se enfríe:** sin coste; +3 `Awareness` y aparece una oportunidad de `nightmare` en la región.

### Comprobación en beta abierta

Durante la beta pública (dic. 2026 – feb. 2027) revisaremos partidas reales y comentarios para
ver en qué tramos se aplana el ritmo y ubicar ahí los disparadores de eventos escritos.

Fuentes: [01. Overview](gdd/01-overview.md), [Old_Gods.md](gdd/02_Game_Design/Old_Gods.md),
[GameData.cs](../unity/Assets/Awakening/Core/Rules/GameData.cs),
[Director.cs](../unity/Assets/Awakening/Core/Rules/Director.cs) y
[Dialogs.cs](../unity/Assets/Awakening/UI/Screens/Dialogs.cs).

---

## 11. Dirección visual

**Versión:** 0.4 · **Fecha:** 2026-11-25 · **Estado:** dirección de época confirmada (D09); arte procedural actual marcado explícitamente como **temporal** (D06).

### Dirección estética confirmada (D09)

El archivo secreto de un culto sobre un escritorio iluminado por una lámpara entre **1908 y
1926**. El mapa es una carta de navegación antigua (mar oscuro, doble filete, pergamino,
rosa de los vientos y marca de R'lyeh en el Pacífico Sur) y cada panel funciona como un
documento físico: expediente (región), recortes de prensa (amenazas), telegramas (avisos),
libro mayor (barra inferior) y hojas impresas (diálogos y árbol de talentos).

El tono de época vive en el marco; los nombres de las mecánicas no cambian. La paleta asigna
un acento semántico por función (verdín para el culto, sangre de buey para peligro, violeta
para presagios/Dread/Madness, ocre para advertencias) en
[Palette.cs](../unity/Assets/Awakening/UI/Kit/Palette.cs). Tipografía actual:
IM Fell English, Old Standard TT y Courier Prime.

### Base temporal implementada (0.5.0–0.9.0)

Todo el prototipo actual se dibuja mediante código en Unity UI Toolkit (`Painter2D` para el
mapa, grano de papel y luz de lámpara generados en memoria al iniciar), sin ilustraciones ni
assets artísticos dedicados. Incluye indicadores legibles en mapa para seguidores, alertas,
regiones con `Madness` (`MAD N%`, velado violeta) y sitios acelerados (anillo y `>>`).

### Plan de arte final (D06 y D26 — futuro)

**Decisión confirmada el 2026-11-25:** el arte procedural actual es **temporal**. El objetivo
es contratar artistas profesionales para llevar la identidad visual a calidad de lanzamiento:

- **En Camino 2 (Unity Fellowship de 50.000 USD):** contratar **1 diseñador gráfico /
  ilustrador** (equipo en Ecuador: **$3.000 USD · 2 meses**) para cubrir con una sola línea
  visual coherente tanto la UI como las ilustraciones del juego, con alcance cerrado para no
  salirse del presupuesto:
  1. **UI del archivo 1908–1926:** piezas reutilizables 9-slice para expedientes, libro mayor,
     recortes de amenazas, marco del árbol de talentos, 16 iconos de acciones, 12+ iconos y
     sellos de talentos, estampas de amenazas/presagios y medidores, conservando el layout ya
     validado (60/60 combinaciones escritorio/táctil).
  2. **Arte e ilustraciones del juego:** carta cartográfica ilustrada, emblemas/presencias de
     los **3 Old Gods** (Cthulhu, Nyarlathotep y Shub-Niggurath), **feedback visual progresivo
     de horror** (capas/viñetas al subir `Awareness` y `Madness`), 4–6 ilustraciones de
     finales/despertar y viñetas para eventos escritos futuros (D13).
- **En Camino 1 (sin grant):** mantener la base visual actual pulida (o con mejoras puntuales
  de bajo coste) para cerrar una experiencia completa de Cthulhu en itch.io.

### Principios que el arte final debe preservar

- Reconocer de un vistazo la región seleccionada, sus amenazas, su `Madness` y los sitios
  detenidos o acelerados.
- No depender únicamente del color para estados críticos (etiquetas, símbolos y jerarquía).
- Mantener legibles todos los plazos a 1280×720, 1600×900 y pantallas compactas.

Fuentes: [WorldMap.cs](../unity/Assets/Awakening/UI/Map/WorldMap.cs),
[Palette.cs](../unity/Assets/Awakening/UI/Kit/Palette.cs),
[PaperGrain.cs](../unity/Assets/Awakening/UI/Kit/PaperGrain.cs) y licencias en
[Licenses](../unity/Assets/Awakening/Licenses).

---

## 12. Dirección de audio

**Versión:** 0.4 · **Fecha:** 2026-12-17 · **Estado:** SFX y música adaptativa procedurales implementados (0.11.2); banda sonora y diseño sonoro contratados en Camino 2 (D06, D26).

### Base temporal actual

El juego sintetiza efectos de sonido al iniciar en
[Sfx.cs](../unity/Assets/Awakening/UI/Audio/Sfx.cs): clic, acción, rechazo, amenaza,
presagio, sitio y final, sobre cuatro reproductores simultáneos. El menú permite silenciar y
ajustar volumen, y controla también la música. No hay voces.

Desde 0.11.2, [Music.cs](../unity/Assets/Awakening/UI/Audio/Music.cs) sintetiza también
una música adaptativa de nueve capas, sin archivos de audio. Sus entradas son el mes,
Awareness, la Madness regional más alta y la amenaza pendiente más próxima:

| Capa | Responde a |
| --- | --- |
| Mar | Siempre presente; se retira al subir la tensión |
| Bordón | Awareness lo aclara; Madness sobre 50 suma un tritono |
| Armonio (re frigio) | El acorde cambia cada 9 s en el inicio, 7 s en calma, 5 s en tensión y 4 s en la alineación; Madness lo desafina |
| Caja de música | Solo en calma; calla en la alineación |
| Péndulo | Medio mes por golpe mientras corre el reloj; más fuerte al acercarse 1924 |
| Campana | Cada enero; cada seis meses en la alineación y el rito |
| Susurros | Madness desde 35 |
| Ascenso (tono de Shepard) | Alineación y rito |
| Alertas | Latido durante la gracia de una amenaza y golpe si vence sin respuesta |

Amenaza, presagio, sitio listo y final bajan la música unos 10 dB (punto 1 de abajo). Es
la base del Camino 1 y un brief audible para el ingeniero de audio del Camino 2. No
reemplaza la banda sonora contratada.

### Plan de audio final (D06 y D26 — futuro)

- **En Camino 2 (Unity Fellowship de 50.000 USD):** contratar **1 ingeniero de audio**
  (equipo en Ecuador: **$3.000 USD · 2 meses**) para banda sonora y efectos de sonido con
  paquete acotado de entregas:
  - **Banda sonora original (3–4 pistas adaptativas en bucle):** menú/inicio, preparación,
    tensión alta (`Awareness`/`Madness`) y alineación/rito final, acorde al tono lovecraftiano
    de 1908–1926 y pensada para no fatigar en sesiones de 15–30 minutos.
  - **Banco de SFX y capas ambientales (25–35 efectos con feedback progresivo de horror):**
    archivo/papel, sellos del árbol de talentos, amenazas, sacrificios, susurros/ambiente de
    `Madness` y `Awareness` crecientes, eventos escritos y desenlaces de los 3 Old Gods.
- **En Camino 1 (sin grant):** conservar y afinar el sistema ligero actual para no bloquear
  el cierre de la versión base de Cthulhu.

### Función sonora y comprobación

1. **Jerarquía de lectura:** advertencias de plazo o amenaza > hitos de fase (alineación,
   rito detenido/completado, sello de talento) > confirmaciones de acción > ambiente/música.
2. **Sin dependencia exclusiva del audio:** toda señal crítica debe seguir siendo legible en
   texto y gráficos con el juego silenciado.
3. **Pruebas futuras:** verificar varias amenazas simultáneas, repetición de acciones y
   transición al rito para evitar fatiga auditiva o pérdida de alertas.

---

## 13. Base técnica y límites

**Versión 0.9 · 2026-12-27 · Juego 0.15.0 · Unity 6.3 LTS · `alignment-13`**

### Motor y módulos

El juego vive en `unity/` desde 0.5.0. Usa C#, UI Toolkit y Unity 6000.3.25f1.
Las pruebas de regresión usan las trazas de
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

### Cómo montar otro Old God

En [OldGod.cs](../unity/Assets/Awakening/Core/Rules/OldGod.cs), `OldGods.All`
enumera los dioses jugables. Hoy solo contiene a Cthulhu. Cada partida conserva su
propia referencia `GameState.God`. El catálogo se comparte entre partidas, así que
la definición de un dios nunca debe guardar contadores, decisiones ni referencias a una partida.

1. Crea una clase de reglas junto a [CthulhuRules.cs](../unity/Assets/Awakening/Core/Rules/CthulhuRules.cs).
   Elige un ID estable e independiente del nombre visible. Para cambiar la presión de las
   instituciones, usa `PressureFactor`. Para el reclutamiento manual, usa `Gathering`.
   `OnFounded`, `OnMonth` y `OnSacrifice` reciben el estado de la partida que se está resolviendo.
   Usa el RNG de la simulación y las transferencias de población de `Derived`.
2. Define las ramas y talentos en un `TalentTree`. El orden de las definiciones es el orden
   de presentación. Adjunta cada `Invocation` a su remate. El árbol valida requisitos y
   exclusiones tanto al comprar como al cargar una partida.
3. Añade poderes y decisiones con [ActionRules.cs](../unity/Assets/Awakening/Core/Rules/ActionRules.cs).
   `Power` alimenta el expediente regional y `Choice` identifica respuestas narrativas.
   Cada grupo enlaza una previsión de solo lectura con su efecto. El motor descuenta
   Influence y Dread, registra el uso, aplica el tiempo de espera y suma la atención
   indicada en la previsión. El efecto transfiere los seguidores y actualiza la región.
   Los IDs duplicados fallan al construir el catálogo.
4. Define `NextPage`, `CurrentPage` y `Ending` según la agenda. Las decisiones se consultan
   en `GameState.ActionCounts`, incluso si el jugador rechazó el playtest. Si el dios
   necesita datos adicionales, implementa `GodProgress` y `CreateProgress`. Clona las
   colecciones mutables y valida los datos antes de leerlos. [CthulhuProgress.cs](../unity/Assets/Awakening/Core/Rules/CthulhuProgress.cs)
   conserva el pacto, el pintor, la agenda, la protección y el progreso del rito.
5. Pasa una [VictoryCondition](../unity/Assets/Awakening/Core/Rules/VictoryCondition.cs)
   al constructor de `OldGod`. Define `Title` para la portada, `Goal(s)` para el objetivo
   y su progreso, `VictoryReason` para el desenlace e `IsSatisfied(s)` para decidir si ganó.
   El predicado debe ser de solo lectura y funcionar también con `status == "won"`.
   El guardado vuelve a comprobarlo al cargar una victoria.
6. Registra la instancia en `OldGods.All` cuando pueda jugarse. Con dos o más entradas,
   la pantalla inicial muestra la selección. Continuar y repetir conservan el dios.
   Revisa los textos, el mapa, el panel regional, la guía y el desenlace con su contenido.
   Alinea el contrato de playtest antes de abrir una ronda con otro dios.
7. Usa [OldGodTests.cs](../core-tests/Tests/OldGodTests.cs) para probar aislamiento,
   comandos rechazados y recarga. Añade una partida reproducible del nuevo dios y verifica
   su interfaz con `--check-ui` y `layout-check.sh`.

#### Resolución de la partida y límites actuales

El motor comprueba el objetivo después de un comando aceptado y al cierre de cada
mes. `AdvanceMonth` actualiza el progreso antes de comprobar la victoria, que tiene
prioridad sobre la atención mundial al 100 % y el fin del mes 224. `CanConcede`
permite al dios ofrecer una rendición si su objetivo se ha vuelto imposible.

[CthulhuRite.cs](../unity/Assets/Awakening/Core/Rules/CthulhuRite.cs) desactiva
`CheckAfterCommands`. Incluso si un sacrificio completa el canto, los sitios tienen
que sobrevivir al siguiente cierre mensual. Solo Cthulhu pausa al llegar al mes 200,
habilita las acciones de sitio y guarda `riteMonthsRequired`, `riteSites`, `finalProgress`
y el campo regional `site`. Los otros dioses pueden ganar desde `playing`.

El calendario, los recursos, la población y Vale siguen compartidos. Los talentos
pasivos activan reglas por ID en `CommonActions`, `Derived`, `Director` y `GameEngine`.
Usa IDs distintos para efectos diferentes. Las estrategias de medición del bot y la
captura de `awakening-8` corresponden a Cthulhu.

### Datos, guardado y telemetría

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

### Validación y pendientes técnicos aplazados

El [README de Unity](../unity/README.md) documenta pruebas (`dotnet test`), capturas
automatizadas (`unity/shots.sh --check-ui 1`), chequeo de layout (`unity/layout-check.sh`,
60/60 combinaciones) y exportación WebGL/Linux.

**Aplazado hasta acercarse al cierre (D07 / D26):**
- Exportación y pruebas en **Windows** para Steam.
- Integración de **Steamworks** (si entra en Camino 2).
- Soporte completo de **mando/teclado** y equivalencia de **lector de pantalla** (regresión
  conocida del port desde Godot).
- Localización, contenido de los próximos dioses y ampliación del repertorio de eventos (D13).

---

## 14. Alcance, roadmap de 12 meses y validación

**27 de diciembre de 2026 · Demo 0.15.0 · `alignment-13`**

### Alcance jugable y validación

Cthulhu es el único dios jugable. La partida incluye ocho regiones, tres ramas de talentos,
poderes que se abren al preparar altares, amenazas, oportunidades, el recorrido de Vale,
la agenda de decisiones y las tres fases del rito final. El prototipo 0.15.0 añade la
previsión del sacrificio, la comparación en el mapa y la elección de quién paga el censo.

La [demo pública](https://shamanllamagames.itch.io/the-awakening-of-cthulhu) usa la 0.15.0
(`alignment-13`). La captura `awakening-8` requiere el consentimiento del jugador.
El [registro de versión](playtests/versiones.md) documenta 463 pruebas de .NET, la integración
de interfaz de Linux y 60 combinaciones de pantalla, escala y controles. Queda por comprobar
con jugadores si la comparación mejora la decisión y si recuerdan a la célula que pagó.

Los dos escenarios de financiación y el cronograma siguientes conservan la planificación D26.
Las cifras de pruebas de cada hito se refieren a la versión que se entregó en ese momento.

### Dos caminos de producción (D26)

| Dimensión | Camino 1 (base propia, sin grant) | Camino 2 (Unity Fellowship, $50.000 USD en 12 meses) |
| --- | --- | --- |
| Contenido jugable | Completar y pulir Cthulhu (1 Old God) con mejoras de la beta abierta | Todo lo del Camino 1 + Nyarlathotep y Shub-Niggurath ([Old_Gods.md](gdd/02_Game_Design/Old_Gods.md)) + eventos escritos (D13) y epílogos |
| Arte y UI | Base procedural actual pulida | Contratar 1 diseñador gráfico/ilustrador ($3.000 por 2 meses en Ecuador) para UI, mapa, ilustraciones y feedback visual de horror |
| Audio | SFX procedurales actuales | Contratar 1 ingeniero de audio ($3.000 por 2 meses en Ecuador) para OST adaptativa, SFX y ambiente de horror |
| Plataforma | itch.io (web/descargable), posiblemente gratis | Steam (escritorio Windows/Linux, Q1 2028) + itch.io como demo |
| Legal y tienda | Sin estructura societaria adicional | Recibido en Shaman Llama SAS (Régimen General, Ecuador); registro de marca en Ecuador y EE. UU. y Steam Direct; Steam paga directamente a la SAS |
| Difusión | Orgánica en comunidad y beta abierta | Campaña orgánica en redes, gamescom latam 2027 (abr. 2027), gamescom Alemania 2027 (ago. 2027) y Steam Next Fest |

### Roadmap y cronograma (Pre-Grant + 12 meses de Fellowship)

| Etapa | Ventana | Estado | Qué ocurre y qué se entrega |
| --- | --- | --- | --- |
| Base entregada | Sep – nov 2026 | Completado | Migración a Unity 6.3 LTS, vertical slice completo de Cthulhu (`0.5.0` a `0.9.1`), demo público en itch.io, telemetría `awakening-6`, 310 tests y 60/60 layout checks. |
| Pre-Grant (beta abierta) | Dic 2026 – feb 2027 | En curso | Seguir iterando el juego con feedback real de la beta pública (decisiones, dificultades elegidas, ramas de talentos y victorias/derrotas) y dejar cerrados los briefs de contratación. |
| Meses 1–3 (producción creativa) | Mar – may 2027 | Con grant | Arranque del Fellowship (GDC mar. 2027). Contratos de 2 meses: diseñador gráfico/ilustrador ($3k) e ingeniero de audio ($3k). Presencia en gamescom latam 2027 (22–25 abr. 2027). Arquitectura multi-dios y motor de eventos escritos (D13). |
| Meses 4–6 (integración y Dios #2) | Jun – ago 2027 | Con grant | Integración de UI final, mapa ilustrado, OST y SFX con feedback progresivo de horror. Implementación de Nyarlathotep (2.º Old God) y primera tanda de eventos escritos. Presencia en gamescom Alemania 2027 (23–29 ago. 2027). |
| Meses 7–9 (Dios #3, narrativa y tienda) | Sep – nov 2027 | Con grant | Implementación de Shub-Niggurath (3.er Old God), pool completo de eventos y epílogos diferenciados. Registro legal EC/US, página *Coming Soon* en Steam y campaña orgánica. |
| Meses 10–12 (polish, Steam y 1.0) | Dic 2027 – mar 2028 | Con grant | Pase tardío de sensación y balance (D25), build de Windows, Steamworks, accesibilidad (mando, teclado y lector de pantalla), localización, Steam Next Fest y lanzamiento 1.0 en Q1 2028. |

Hoja editable con fórmulas: [The_Awakening_Scope_Budget_Timeline.ods](../Grant-Unity/The_Awakening_Scope_Budget_Timeline.ods).

### Filosofía de balance y criterios de la beta abierta (D17, D25)

- **Definición de «completo» (D17):** árbol probado, gente externa jugando, balance que se
  sienta satisfactorio, varios caminos para ganar y varias formas de perder.
- **Filosofía de balance (D25):** el ajuste fino va al final. Como juego single-player, la
  meta es que se sienta bien, dé opciones reales y haga sentir inteligente al jugador cuando
  resuelve la partida.
- **Qué medimos en las pruebas con jugadores:** decisiones de los jugadores,
  modalidades/dificultades elegidas, nodos del árbol de talentos y tasa de victorias/derrotas
  (junto con duración real frente al objetivo de 15–30 minutos con pausas).

### Riesgos principales y mitigación

| Riesgo | Contexto | Mitigación |
| --- | --- | --- |
| Pocos datos externos todavía | Partidas humanas previas son internas; el demo público abrió el 2026-11-24 | Tres meses de beta abierta (dic. 2026 – feb. 2027) antes de arrancar el Fellowship |
| Retención fiscal US sobre el grant | Ecuador no tiene tratado con EE. UU. y el FAQ de Unity advierte posible *withholding tax* | Consulta enviada a `fellowship@unity3d.com` y reserva bancaria/IVA/ISD (~$1.500) en Shaman Llama SAS |
| Crecimiento de alcance con 3 Old Gods | Nyarlathotep y Shub-Niggurath deben dar variedad sin duplicar el motor | Ambos corren sobre el mismo núcleo `Core/Rules` y mapa de 8 regiones, y entran solo con financiamiento |
| Sensibilidad del respiro y `Madness` nueva | Medido solo con bot en `0.9.0` | Observar en beta abierta y ajustar en el pase tardío de balance (meses 10–12) |

Los ítems diferidos y el backlog de futuras features están en [09. Open problems](gdd/09-open-problems.md).

---

## 15. Público, distribución y negocio

**27 de diciembre de 2026 · Demo pública 0.15.0**

### Estado actual de distribución

La [demo gratuita en inglés](https://shamanllamagames.itch.io/the-awakening-of-cthulhu)
está abierta desde el 24 de noviembre de 2026. La [versión publicada](playtests/versiones.md) usa
`alignment-13` e incluye la comparación de sacrificios y el traslado del censo. Esta demo
recibe comentarios en itch.io y ofrece un playtest opcional de GTC. Los escenarios de D26 que siguen corresponden a la planificación de noviembre.

### Dos caminos de publicación y negocio (D26)

1. **Camino 1 (publicación base, sin grant):**
   - **Canal:** itch.io.
   - **Alcance:** experiencia completa y probada con Cthulhu (un solo Dios Antiguo).
   - **Precio:** posiblemente gratuito (en línea con D08 original).

2. **Camino 2 (publicación comercial en Steam con Unity Fellowship de $50.000 USD en 12 meses):**
   - **Canal principal:** Steam (escritorio Windows y Linux, Q1 2028), manteniendo itch.io como
     demo/beta.
   - **Propuesta ampliada:** UI e ilustraciones por 1 diseñador gráfico/ilustrador ($3.000 por
     2 meses), OST y SFX por 1 ingeniero de audio ($3.000 por 2 meses), Nyarlathotep y
     Shub-Niggurath como futuros Old Gods, y eventos escritos con epílogos.
   - **Estructura legal y costos base (Shaman Llama SAS, Régimen General, Ecuador):**
     - el grant entra a la cuenta de Shaman Llama SAS y se declara contra los gastos deducibles
       facturados del proyecto (usando NIC 20 si cruza de año fiscal), con ~$1.500 reservados
       para SWIFT ($25–$60), IVA local no recuperable y margen de ISD;
     - registro del juego e IP en Ecuador (≤$1.000 USD);
     - registro de la marca en EE. UU. ante la USPTO, con abogado estadounidense (~$3.780 USD),
       revisión legal de contratos (~$500 USD) y Steam Direct ($100); Steam paga directamente a
       Shaman Llama SAS.
   - **Promoción y eventos:** campaña orgánica en redes, Steam Next Fest, gamescom latam 2027
     (22–25 abr. 2027, ~$2.150 USD) y gamescom Alemania 2027 (23–29 ago. 2027, ~$3.950 USD como
     asistente Business; +$3.670 opcional si Indie Arena Booth).

### Hipótesis de audiencia

Jugadores de estrategia single-player que disfrutan gestionar recursos bajo presión de reloj,
probar distintas ramas en partidas de 15 a 30 minutos y la temática lovecraftiana. La beta
pública servirá para contrastar esta hipótesis con jugadores reales.

### Trabajo de tienda aplazado (D07)

Queda para el tramo final del desarrollo:
- Idiomas de publicación (hoy solo inglés).
- Build de Windows, compatibilidad de mando, lector de pantalla y logros/cloud de Steamworks.
- Precio final en Steam (en Camino 2), fecha exacta y activos finales de tienda (tráiler,
  cápsulas con el arte definitivo, capturas y clasificación).

Véanse [Decisiones pendientes](gdd/00_Indice_y_Control/Decisiones_pendientes.md) y
[Alcance, roadmap y validación](gdd/09_Produccion/Alcance_y_validacion.md).

---

## 16. Problemas abiertos y futuras features

**27 de diciembre de 2026 · Demo 0.15.0 · `alignment-13`**

### Prueba pendiente de D29

[Pruebas del contrarritual](gdd/02_Game_Design/Contrarritual.md#qué-comprobar-en-el-prototipo). Evaluar si el primer
altar cambia dónde se recluta, si se puede evitar el descubrimiento y si se entiende qué
bando terminará primero. Mantener la derrota a 100 de Awareness en esta prueba.

### Prueba pendiente de D28

En Normal, presentar dos situaciones con África como mayor célula y Oceanía con altar financiado.
Alternar 110 y 120 fieles en Oceanía. Antes de confirmar, pedir que el jugador señale qué altar
seguirá activo, dónde quedará la evidencia y qué tasa de ingreso espera tras un sacrificio.
Después, comprobar si recuerda quién presentó la lista sin consultar la crónica.

La [prueba propuesta para seis a ocho personas](gdd/02_Game_Design/Propuestas_de_diseno.md#prueba-con-jugadores)
compara 0.14.1 y 0.15.0. Revisar el traslado si una región paga siempre, incluso cuando hacerlo
interrumpe un altar imprescindible. Las propuestas de facciones, rasgos y sueños inciertos
quedan abiertas y se pueden evaluar por separado.

### Ritmo e investigaciones desde 0.11.0

En Normal, observar si el jugador puede completar un plan de expansión entre avisos.
Distinguir las interrupciones por tiradas aleatorias de las que provocan Vale o las acciones
del propio jugador. Revisar si la vuelta a 4 meses desde la alineación se entiende a tiempo.

Comprobar si el jugador entiende a tiempo cómo formar la protección de 48 meses y si puede
anticipar la próxima visita de Vale. Observar si sacrifica una cuarta célula durante el rito,
si detecta cuándo perdería el tercer altar y si cambia su expansión según la región de inicio.
La estrategia de la Mano Oculta sigue ganando con frecuencia en la ruta fija del bot. Falta
medir otras rutas y decisiones humanas.

### 1. Preguntas para las sesiones con jugadores

Según D25, el ajuste fino de balance se deja para una fase tardía: hoy la prioridad es observar
con personas reales si las opciones se entienden, se sienten divertidas y hacen sentir
inteligente al jugador.

1. **Duración y comprensión.** Separar las sesiones de cada versión. La demo pública permite
   estudiar la cadencia de investigaciones. La nueva prueba debe medir cuánto se tarda en
   comparar riesgos y si la partida completa se mantiene entre 15 y 30 minutos con pausas.

2. **Adopción y lectura de `Madness`.** Recién pasó de decorativa a recurso en `0.9.0`. Falta
   ver si los jugadores la buscan a propósito para acelerar sitios o generar Dread, y si las
   amenazas ocultistas desde 50 se perciben justas.
3. **Sensibilidad del respiro y diferencias entre dificultades (bot).**
   - En Normal el bot gana 83/144 (`early` 27, `late` 35, `terror` 21 de 48): *Hidden hand*
     sigue siendo la rama más cómoda.
   - El respiro de 5 meses salta por escalones respecto a la cadencia de 4 meses (4 meses →
     50/144; 6 meses → 93/144); Normal subió presión a ×1,45 y Hard quedó en ×1,15.
   - En Hard, *late* gana casi lo mismo que en Normal (31 vs. 35/48).
   - En Easy, *Harbinger* con `Dreams of R'lyeh` dispara la Madness en cadena (Dread al tope,
     awareness mediana 93).
   - `Mute witnesses` y `Contingency` no tienen política de bot que los recorra (solo pruebas
     unitarias). `Martyrs` se midió fuera del repositorio en 0.16.0, con una política que deja
     caer los golpes donde no hay altar.
4. **Oportunidades infrautilizadas.** `exploit`, `convert` y `reveal_figure` pasaron de 0 usos
   en `alignment-1` a 2–5 usos por partida en `0.3.x`, pero siguen compitiendo con poca
   visibilidad frente a las amenazas (solo aparece una cada 12 meses y la cadena de figuras
   requiere dos pasos). Falta ver en la beta pública si los jugadores las aprovechan o las
   ignoran.
5. **Accesibilidad del port a Unity.** Falta restaurar equivalencia de lector de pantalla
   (`accessibility_name` de Godot), validar teclado completo/mando y probar en teléfono físico
   y ejecutable de Windows — todo aplazado al tramo final (D07).

---

### 2. Futuras features y mejoras (backlog de diseño)

Decisión de dirección (2026-11-25): todas las ideas siguientes permanecen registradas como
**futuras features** (sin descartes prematuros) para analizarse y priorizarse conforme avancen
el diseño, los datos de la beta abierta y el camino de producción activo:

| # | Futura feature / mejora | Qué aportaría | Nota de diseño |
| --- | --- | --- | --- |
| A | **Eventos escritos que pausan (D13)** | Capa principal de narrativa y horror lovecraftiano (1908–1926); quiebra la monotonía del medio juego | Hasta diez páginas en 0.15.0. Falta validar el ritmo y ampliar opciones |
| B | **Eventos de umbral de awareness (p. ej. 25 / 50 / 75)** | Hace sentir que el mundo escala su reacción a medida que descubre al culto | La emisión de radio se activa a 40 en 0.10.0 |
| C | **Mejorar visibilidad y peso de oportunidades (`exploit` / `convert`)** | Aprovecha 3 de los 16 verbos ya programados que hoy pasan desapercibidos | Bajo coste en reglas y UI; evaluar tras datos de la beta pública |
| D | **Investigador persistente que persigue tu región más fuerte** | Antagonista reconocible para la narrativa y tensión táctica continua | Vale sigue evidencia entre regiones en 0.10.0. Validar si se entiende su recorrido |
| E | **Cultos rivales** | Otro actor en el mapa compitiendo por regiones o seguidores | Alto impacto en reglas, UI y balance; evaluar más adelante |
| F | **Eventos exclusivos por región** | Refuerza identidad geográfica (p. ej. R'lyeh en Oceanía, expediciones en África/Europa) | Se acopla bien de forma acotada dentro de (A) |
| G | **Escenarios o variantes entre partidas** | Rejugabilidad adicional más allá de semilla, dificultad y talentos | En Camino 2 se combina o potencia con los **1–2 nuevos Old Gods** |
| H | **Epílogos diferenciados y representación visual del despertar** | Cierre memorable acorde al remate usado (Procesión, Olvido, Sueños) o a la derrota | Cuatro cierres de victoria en texto en 0.10.0. Quedan los cierres por derrota y la presentación audiovisual |

---

### 3. Problemas históricos ya resueltos o superados (referencia)

- **Influence sin destino en el medio/final juego (`alignment-1`):** resuelto con mantenimiento
  de sitios (`alignment-2`), árbol de talentos, `bury` y `restore` (`alignment-5`) y precios
  ajustados (`alignment-6`/`7`).
- **Textos de reglas desfasados con los números del código:** mitigado derivando cifras y
  previsiones desde `Balance.cs` / `GameData.cs` / `PreviewAction` en Unity.
- **Dificultades sin medir ni diferenciadas:** desde `alignment-5`–`7` cambian reglas reales
  (sellos, pérdida ocultista, paso de `bury`, descanso mundial de `conceal`, meses de sitio en
  Easy y precio de talentos) y las tres se miden con `core-tests/Tools`.
- **Rito detenido sin aviso claro y partidas ya perdidas que no se podían cerrar:** resuelto en
  `alignment-4` (`Forecast.Margin`, `CanConcede`) y `alignment-6` (`Forecast.Rite` y avisos
  en rojo al dispersar/sacrificar durante el rito).

---

## 17. Glosario

**27 de diciembre de 2026 · Demo 0.15.0 · `alignment-13`**

Los términos en español ayudan a conversar sobre el diseño; los términos en inglés reflejan
la interfaz y el código actuales sin comprometer todavía una localización.

| Término del juego | Uso en el GDD |
| --- | --- |
| Influence | Influencia: moneda operativa global para reclutar, expandirse, contener amenazas, comprar talentos y sostener sitios |
| Dread | Pavor/Horror ritual: moneda para manifestaciones, sitios, silenciar amenazas y el rito final. Procede de sacrificios, pesadillas compartidas (`nightmare`), `Martyrs` y, desde `alignment-7`, ingreso pasivo por `Madness` regional (`Madness/20` al mes) |
| Followers | Seguidores locales: producen Influence, sostienen sitios, alimentan sacrificios y elevan la awareness global |
| Believers | Creyentes que aceptan lo imposible pero aún no pertenecen al culto; se reclutan antes que `Unaware` y elevan la presión regional |
| Deniers | Negadores: rechazan lo sobrenatural; solo las manifestaciones los convierten en creyentes |
| Unaware | Población ajena a lo sobrenatural y disponible para reclutamiento |
| Losses | Bajas permanentes por sacrificios, entregas de fieles en decisiones narrativas u oposición |
| Cell | Congregación regional. Para el censo está activa si conserva seguidores y no está dispersa |
| Sacrifice followers | Sacrificar 40 fieles para obtener Dread y Madness. La confirmación anticipa el apoyo y la tasa neta mensual |
| The Census of the Missing | Decisión de la agenda que permite falsificar, entregar 40 nombres o callar |
| Compare lists | Elección de una célula activa con al menos 60 fieles. Si otra congregación paga, recibe hasta 8 de exposición adicional |
| STOP | En la comparación de sacrificios, el altar financiado quedaría sin apoyo |
| Exposure | Exposición: evidencia local (0–100) que eleva frecuencia y severidad de amenazas; no causa derrota por sí sola |
| Awareness | Conocimiento global del mundo sobre el culto (0–100); frena ingresos/reclutamiento y causa derrota inmediata al llegar a 100 |
| Mysticism | Rasgo regional fijo que mide la apertura a lo imposible; reduce la awareness y aumenta las conversiones al manifestar (`alignment-5`) |
| Madness | Locura regional (0–100) generada por `manifest` (+20) y `sacrifice` (+10, ×2 con *Dreams of R'lyeh*); baja 1/mes. Rinde Dread pasivo, acelera sitios y, desde 50, atrae ocultistas y +0,05 awareness/mes (`alignment-7`) |
| Site | Sitio ritual financiado; cuesta 1 Influence/mes de mantenimiento y exige apoyo continuo de seguidores locales |
| Supported | Con suficientes seguidores locales (y sin estar dispersa) para sostener el sitio |
| Prepared | Con la preparación completa (24 meses en Normal/Hard, 20 en Easy); para contar en el rito requiere además apoyo activo y mantenimiento al día |
| Alignment | Ventana de alineación astral (meses 200–224, sept. 1924 – sept. 1926) en la que puede iniciarse y completarse el rito |
| Talent tree | Árbol de talentos dentro de cada partida (`alignment-5`): 3 ramas (*Congregation*, *Hidden hand*, *Harbinger*) de 4 nodos — raíz, dos medios excluyentes y remate. No se completa en una partida |
| Seal | Sello: permiso temporal para comprar un talento (6 en Easy, 5 en Normal, 4 en Hard) con coste creciente en Influence |
| Capstone | Remate: último nodo de una rama; abre una forma distinta de resolver el cierre (*The Great Procession*, *The world forgets*, *Dreams of R'lyeh*) |
| Bury | Enterrar el registro (`bury`): baja 5 de awareness mundial con Influence creciente por uso y +8 de exposición local |
| Restore | Restaurar el sitio (`restore`): recupera meses de preparación perdidos ante una amenaza ocultista a cambio de Influence y exposición |
| Obstruct | Obstruir (`counter`): anular una amenaza con Influence; 12 meses de cooldown regional y 5 meses de respiro |
| Scatter | Dispersar (`scatter`): ocultar la célula 8 meses (5 con *Sleeper cells*); evita la amenaza gratis, pero frena ingresos, reclutamiento y sitio |
| Silence | Silenciar (`silence`): anular una amenaza con Dread a cambio de awareness mundial y exposición; 12 meses de cooldown y 5 meses de respiro |
| Cornered | Amenaza acorralada: amenaza que no puede obstruirse ni silenciarse en ese momento; solo queda dispersar o recibir el golpe |
| Grace | Respiro: 5 meses sin nuevas tiradas de amenaza en una región tras obstruir o silenciar (`alignment-7`) |
| Doctrine | Especialización de una partida hasta `alignment-4`; reemplazada por las raíces del árbol de talentos |
| Director | Sistema determinista con semilla (`Director.cs`) que programa amenazas y oportunidades |
| Seed | Semilla aleatoria que hace reproducible una partida junto con la secuencia de acciones |
| Old God | Dios Antiguo jugable. Hoy solo existe Cthulhu; en el Camino 2 (Unity Grant) se planea sumar 1 o 2 adicionales para variar reglas y rejugabilidad (futuro) |
| `alignment-13` | Reglas de la demo pública 0.15.0. El historial completo vive en [versiones.md](playtests/versiones.md) |

---

## 18. El contrarritual y la progresión de la humanidad

**D29 · 1 de enero de 2027 · Prototipo local de Cthulhu 0.16.0**

**¿Prefieres que el mundo te crea un criminal o que descubra que tus rituales funcionan?**

Una religión de masas puede ocultar para qué reúne a sus fieles. Una secta de apenas
unas decenas de personas puede haber dejado en manos de un investigador la única prueba
que necesita para detener a Cthulhu.

**Dirección aprobada.** Separar la visibilidad del culto del conocimiento sobrenatural.
La humanidad puede descubrir cómo restaurar el sello de R’lyeh y ganar mediante un
contrarritual. Ambos bandos pueden sabotearse. Si el jugador mantiene el secreto, las
logias pueden llegar a la alineación sin saber cómo detenerlo. El culto aún debe
completar el despertar a tiempo.

**Nombre provisional del contrarritual.** *The Elder Sign*.

**Estado de la demo.** En 0.15.1 (`alignment-13`) alcanzar 100 de Awareness causa derrota
inmediata. Ya existen Vale, investigaciones ocultistas, poderes de Deep y la protección
contra la Brecha. No hay círculos de contención ni contrarritual. La demo sigue publicada con esas reglas.

### Reglas de la prueba local · 0.16.0

En `alignment-14` las partidas nuevas de Cthulhu conservan la derrota a 100 de
Awareness. Los guardados de `alignment-10` a `alignment-13` continúan sin D29.
Estos son los valores jugables. Las secciones siguientes conservan también las
alternativas del diseño original para contrastarlas con la prueba.

- **Primer altar sostenido.** La reliquia detiene el reloj una vez. Silenciar a los
  testigos cuesta 40 fieles y suma 6 de Awareness. Despertarla cuesta 25 Dread y
  suma 20 Madness local. Dejar investigar a Vale conserva sus planes de visita o,
  si no tiene un destino, le da 12 meses para llegar.
- **Pistas.** Un rastro falso en otra célula cuesta 10 Influence y suma 10 de Exposure
  allí. Lleva a Vale a esa región una vez y descarta la pista sin cambiar la fecha.
  Reclutar ya no lo desvía. Un susurro en el destino aplaza la visita cuatro meses
  una vez. Interceptar la prueba en origen cuesta 30 Influence y mantiene la visita.
- **Conocimiento.** Tras la reliquia, Vale y los ocultistas pueden verificar pruebas.
  La primera genera sospechas. La segunda cuesta hasta 15 Dread. Con la tercera
  Vale prioriza altares. La cuarta permite reconstruir el sello. Reducir Awareness
  conserva los descubrimientos.
- **Círculos.** Dos logias priorizan regiones con pruebas y luego la resistencia
  institucional. Europa empieza seis meses después. Cada círculo requiere 24 meses.
  Cuando los dos primeros terminan, Bell puede retrasar a Europa otros 6 meses por
  50 Influence, 12 por 40 fieles o 18 por 45 Dread y 20 Madness local.
  Dejar pasar el barco mantiene el calendario.
- **Carrera final.** Entre los cierres 201 y 224 cada círculo activo aporta un punto.
  Con tres altares listos, desde el mes 193 se puede suspender un círculo durante
  ocho cierres por 30 Dread y 15 Madness local, incluso sin célula en la región.
  A 48 puntos gana la humanidad. Si ambos ritos terminan a la vez, gana Cthulhu.
- **Vigilia del altar.** Cada mes previo a la alineación con al menos un altar listo suma
  un mes de vigilia. Cada 6 meses retienen un punto del sello: los primeros puntos de los
  círculos gastan la vigilia antes de contar. El primer altar abre la investigación, así
  que también empieza antes a resistirla. Es independiente de los 48 meses de protección
  contra la Brecha, que dejan de crecer al completarse.
- **Guardia de los tres altares.** Entre el tercer altar listo y la alineación, cada 8 meses
  seguidos con tres altares listos adelantan un mes el rito final, hasta 3 de 12, o 2 de 8 con
  *The Great Procession*: el tope es un cuarto del rito para que la primera fase siempre se
  juegue. Al bajar de tres altares se pierde el tramo sin completar y se conservan los meses
  ganados. El rito empieza con ese avance ya contado, así que también retrasa su último inicio
  posible. Ignorarla deja el rito en su duración normal. Es la quinta meta sugerida: muestra el
  avance, la recompensa y el plazo de septiembre de 1924. Las partidas heredadas no la usan.
  Después se resuelven el sello, Awareness y el límite de tiempo, en ese orden.

### Lo que sabe el mundo

| Señal | Qué significa | Cómo interviene el jugador |
| --- | --- | --- |
| Exposure · regional | Evidencia que señala a una célula | Ocultar rastros locales o dispersar la congregación |
| Madness · regional | Efecto de lo sobrenatural sobre la población | Aprovecharla para generar Dread y acelerar altares, con riesgo de atraer ocultistas |
| Awareness · global | Cuánto se conoce la organización, sus miembros y sus actividades | Administrar el culto público, sobornar y enterrar registros |
| Occult Knowledge · global en 0.16.0 | Qué han logrado demostrar los investigadores sobre Cthulhu y el despertar | Interceptar pruebas, desviar investigaciones o corromper a quienes las interpretan |

Una manifestación puede convertir vecinos en creyentes y dejar una fotografía. La
creencia de esos vecinos afecta el reclutamiento. La fotografía solo cambia lo que
saben las logias si alguien consigue estudiarla. Destruir el original antes de que
salga del puerto puede detener la investigación. Sobornar al periódico después de que
una universidad reciba copias reduce la publicidad, pero el hallazgo sobrevive.

| Situación | Poco conocimiento sobrenatural | Mucho conocimiento sobrenatural |
| --- | --- | --- |
| Awareness baja | Sociedad secreta. La policía apenas reconoce células aisladas. | Conspiración. Un puñado de expertos sabe dónde buscar los altares. |
| Awareness alta | Religión de masas. Hay testigos por todas partes y el propósito sigue oculto. | Cacería coordinada. Las autoridades aportan recursos a las logias que conocen el ritual. |

**Primera prueba confirmada.** Empezar por la reliquia y las pistas de Vale para
observar si cambia la siguiente decisión de reclutamiento. Mantener la derrota al
llegar a 100 de Awareness. La carrera por el sello se probará después.

**Variante posterior.** Evaluar por separado si conviene reemplazar esa derrota por
persecución mundial, confiscaciones y presión económica. Comprobar cómo conservar el
valor de *Open worship* y *The world forgets*. Incluso con conocimiento máximo, las
logias tendrían que completar el sello para ganar por contención.

### El primer altar y la reliquia

Antes del primer altar, el jugador decide dónde conseguir fieles y qué congregación
puede perderlos. Después, puede pagar para que Vale visite una segunda célula.
El ciclo propuesto es **crecer → dejar una pista → anticipar quién la seguirá → ocultarla,
desviarla o aprovecharla → ajustar la próxima expansión**.

Cuando el primer altar esté listo y tenga apoyo, pausar y abrir *The Relic Beneath
the Altar*. Si el altar pierde el apoyo y lo recupera, la escena no se repite.

> Un fiel desenterró una piedra bajo los cimientos del altar. Esta mañana su cama estaba
> vacía. En la oficina de Vale esperan un paquete y tres fotografías de la ceremonia.
> Desde el interior del paquete, una voz recita los nombres de los presentes.

| Decisión | Qué se salva | Qué se arriesga |
| --- | --- | --- |
| Silenciar a los testigos | Sin testimonio, Vale no puede vincular las imágenes con el rito | Mueren fieles. Las desapariciones elevan Awareness y el altar puede perder apoyo. Mostrar el saldo antes de confirmar. |
| Dejar que Vale investigue | Se conserva la congregación sin gastar Dread | Vale obtiene una pista. Anunciar dónde y cuándo podrá verificarla y qué descubrirá si nadie interviene. |
| Despertar la reliquia | Entrar en los sueños del investigador e intentar corromperlo | Gastar Dread y generar Madness. Un nuevo fenómeno puede atraer a otra logia. |

Debe existir una salida para un culto sin Dread ni fieles de sobra. Si Vale ya sigue
otra pista, mostrar qué pasa con su destino y plazo antes de elegir. La visita del
censo y *The Man with the Broken Watch* deben seguir teniendo consecuencias.

**La siguiente reunión.** Con Vale tras la pista, el jugador elige entre dejarlo llegar,
interceptar la prueba en su origen o pagar un rastro falso en otra célula, que recibirá la
visita. Se puede reclutar donde faltan fieles sin mover a Vale o enviar *Abyssal whispers*
a la región necesitada. El susurro deja Madness en origen y destino. Probar si conviene sembrar
creyentes a distancia y convertirlos después. Hoy el susurro recluta directamente.

### De las pistas al sello

Probar un expediente con cinco estados. Cada avance debe mostrar la prueba que lo
provocó, qué puede hacer ahora la oposición y qué se puede impedir todavía.

| Estado | Descubrimiento | Respuesta de la humanidad |
| --- | --- | --- |
| 0 · Ignorancia | Hay indicios de una organización | Investigación convencional |
| 1 · Sospechas | Varias personas describen el mismo fenómeno imposible | Seguimiento de anomalías y reuniones |
| 2 · Evidencia | Un ritual produjo un efecto verificable | Localización y confiscación de reliquias |
| 3 · Revelación | Cthulhu existe | Las logias identifican y sabotean altares, buscan fragmentos del ritual de contención |
| 4 · Comprensión | Saben qué pretende el culto y cómo restaurar el sello | Pueden preparar círculos y ejecutar el contrarritual durante la alineación |

*They Know His Name* anuncia la revelación. Un telegrama interceptado del Museo
Británico contiene una palabra que ningún erudito vivo debería conocer. **Cthulhu.**
Quedan inscripciones por traducir. Todavía hay tiempo para intervenir.

**La investigación recuerda la partida.** Usar el historial para elegir pistas
plausibles. Las reuniones y el culto público dejan testigos o fotografías. Los
sacrificios dejan desaparecidos. La Madness puede producir sueños idénticos en varias
costas. Una red clandestina puede delatarse por su correspondencia. Si nada de eso
ocurrió, basta la reliquia para abrir una investigación limitada. No atribuir al
jugador actos que nunca realizó.

A la hora del despertar, recuperar la historia de la congregación. Por ejemplo, sus
reuniones públicas podrían haber reunido a una multitud dispuesta a defender el altar.
Las mismas fotografías de la multitud ayudarían a las autoridades a localizarlo.

La partida ya conserva los recuentos globales de `recruit`, `reveal` y `sacrifice`.
`Revealed` identifica regiones que hicieron público el culto alguna vez. Contar
reuniones mientras una región era pública requeriría un registro específico. El total
de fieles perdidos en `Telemetry.Sacrificed` también incluye pagos de eventos. Para
contar sacrificios rituales, usar la acción correspondiente.

### Dos redes sobre la carta

Las logias eligen dónde preparar círculos según las pruebas recuperadas, las
investigaciones que prosperaron y las condiciones de la región. Al identificar un
círculo, la carta revela el lugar, su preparación, el plazo y las intervenciones
posibles. Mientras tanto, las logias pueden investigar nuestras células, confiscar
reliquias e interrumpir el apoyo o la preparación de los altares.

| Altares listos y sostenidos | Intervenciones que se podrían probar | Precio o riesgo |
| --- | --- | --- |
| Ninguno | Infiltrar una logia para conocer plazos, sobornar, robar una reliquia o asesinar a un investigador | Influence, pérdida de fieles, Exposure local o Awareness por la desaparición |
| Uno | Invadir sueños y detener temporalmente una investigación | Dread y Madness |
| Dos | Conectar células para corromper a un ocultista, obtener información o desviar una pesquisa | Dread y un rastro que Vale puede seguir |
| Tres | Manifestar a Cthulhu para dañar un círculo | Se gana tiempo y se dejan pruebas difíciles de ocultar |

Estas opciones amplían los poderes de Deep. Probar primero si los poderes existentes
pueden servir contra las logias. Cada altar debería cambiar qué se puede hacer ante
una investigación. Un ataque sobrenatural que salve una región puede enseñar al
enemigo cómo atacar la siguiente.

#### El último manuscrito

**Mes 170 · The Last Translation.** Dos altares están listos y el tercero sigue en
preparación. Con 65 de Awareness, el culto tiene el Dread que necesita para su plan.
Las logias sostienen dos círculos. En seis meses llegará a Londres el vapor que lleva
la traducción del profesor Arthur Bell. Sin ella las logias no pueden terminar el
tercer círculo en Europa.

¿Desviar recursos para interceptar el manuscrito, sacrificar fieles para desatar una
tormenta, corromper al profesor durante el viaje o dejar pasar el vapor y terminar
nuestro altar? Avisar cuánto perdería cada bando. En la alineación, la crónica debe
permitir reconocer qué ocurrió con el manuscrito y qué círculo depende de él.

**Variante narrativa.** El sello podría exigir sacrificios humanos a las propias
logias. El culto podría publicar las pruebas, enfrentar a los gobiernos con sus
aliados o atraer a un investigador que se niegue a pagar ese precio.

### La carrera durante la alineación

Conservar para la primera prueba los **200 meses de preparación y 24 de alineación**.
En Normal, ensayar hasta tres círculos con 24 meses de preparación cada uno. Las
logias pueden prepararlos antes de la alineación. Solo acumulan contención durante
la ventana, aunque el jugador aún no haya iniciado su rito.

- **Despertar.** Mantener los requisitos actuales de tres altares listos y sostenidos,
  100 Dread para empezar y 12 meses de rito. Conservar los 8 meses de *The Great
  Procession* y la aceleración de *Dreams of R'lyeh*.
- **Contención.** Cada círculo terminado y activo aporta un punto al cierre de cada
  mes de la ventana. Al reunir 48 puntos, la humanidad restaura el sello y vence.
  Interrumpir un círculo suspende su aporte y conserva lo acumulado. La vigilia retiene
  los primeros puntos y se gasta al hacerlo.
- **Cierre.** Probar prioridad para el jugador si ambos completan su objetivo el mismo
  mes. Si se agota la ventana sin despertar, el culto pierde por calendario aunque
  la humanidad nunca haya descubierto el contrarritual.

| Círculos activos desde el inicio | Puntos por mes | Meses para llegar a 48 desde cero |
| --- | --- | --- |
| 3 | 3 | 16 |
| 2 | 2 | 24, al cierre de la ventana |
| 1 | 1 | 48, fuera de la ventana |
| 0 | 0 | Progreso detenido |

**Ejemplo.** Tras diez meses con tres círculos, las logias tienen 30 puntos. Al culto
le faltan ocho meses de rito. Si nada cambia, el sello se cierra en seis. Si se
interrumpe un círculo durante los próximos ocho meses, las logias llegan a 46 y el
culto despierta a Cthulhu. Mostrar ambos pronósticos antes de gastar los recursos.

Los **48 puntos de contención** pertenecen a las logias. Los **48 meses de protección**
que el culto puede acumular antes de la alineación ya existen y sirven para evitar el
ataque coordinado de *The Breach*. Mantenerlos separados al probar el final. Revisar
la carga de amenazas para que el jugador tenga tiempo de intervenir.

### Qué comprobar en el prototipo

1. Comparar dos partidas con igual Awareness y pruebas sobrenaturales distintas. Pedir
   al jugador que identifique qué sabe Vale, cómo lo averiguó y qué puede impedir.
2. Observar si el primer altar cambia la siguiente decisión de reclutamiento. Registrar
   si el jugador elige un señuelo, un susurro o la reunión habitual y por qué.
3. Jugar una ruta clandestina que evita la contención y otra que llega con tres
   círculos. Comprobar si el jugador reconoce cuándo sabotear y cuándo acelerar su rito.
4. Verificar interrupciones, recuperación, inicio tardío, empate y último mes.
   Conservar pruebas, plazos, decisiones y progreso de ambos bandos al guardar y cargar.

**Por definir.** Qué prueba basta para cada descubrimiento, qué información puede
perder una logia, cómo elige regiones, cuánto cuesta cada sabotaje y cuánto dura,
cómo interactúan Vale y las amenazas existentes, y si llegar a 100 de Awareness
debe seguir causando una derrota inmediata. Revisar los plazos y la dificultad con jugadores antes de fijar cifras.

### Origen y límites de la revisión

En *GTC Knowledge*, «Core loop and verbs» recoge la distinción
de Raph Koster en *Game Design Is Simple, Actually* entre repetir una acción y volver
al mismo problema bajo condiciones distintas.

En 144 simulaciones de referencia
(`alignment-13`, Normal, 48 semillas por estrategia), el bot ya tenía células en sus
tres destinos al sostener el primer altar. Ganó 138 sin usar los cinco poderes de Deep.
En 37 casos llegó al primer altar sin sacrificios rituales ni culto público.

En otras dos series con las mismas semillas y estrategias se permitió un uso de un
poder entre el primer altar y el segundo. En una serie el bot usó un susurro cuando
podía alcanzar el mínimo de fieles de un destino. En la otra usó la primera visión
disponible. En 62 de las 130 partidas en que pudo usar la visión, el segundo altar
llegó antes y el tercero después que en la partida de referencia. Ganar tiempo en un
altar puede costarlo en otro. Las tres series usan una ruta fija y las reglas de 0.15.1.
No prueban el contrarritual ni anticipan cómo reaccionarán las personas.
