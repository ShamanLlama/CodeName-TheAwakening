# Seis propuestas de diseño para The Awakening of Cthulhu

**27 de diciembre de 2026 · Diseño de juego · D28**
[Índice del GDD](../README.md) · [Comparación](#comparación) · [Decisión del prototipo](#decisión-del-prototipo) · [Prueba con jugadores](#prueba-con-jugadores) · [Primeros diez minutos](#los-primeros-diez-minutos)

**¿Qué congregación puede perder cuarenta fieles sin poner en peligro el despertar?** En el
sacrificio recibes poder. En el censo decides a quién exponer para mantener a otra célula a
salvo. La misma cifra cambia de significado según quién pague y qué altar sostenga.

Seis agentes revisaron por separado la versión **0.14.1** (`alignment-12`). Cada informe
interpreta el trabajo público del diseñador citado y enlaza sus referencias. Los diseñadores
no participaron en la revisión. Los diagnósticos y las estimaciones corresponden a esa versión.
La [revisión original](../../revisiones/2026-12-27-seis-direcciones/README.md) conserva el contexto.

## Comparación

La primera columna lleva a cada propuesta completa. Los plazos de desarrollo son estimaciones
para una persona. Las pruebas descritas en los informes son propuestas de evaluación.

| Informe y referencia | Pregunta que mueve la partida | Qué probaría primero | Cómo se sentiría y qué podría perder |
|---|---|---|---|
| [James Vaughan](#vaughan) · *Plague Inc.* y *Rebel Inc.* | ¿Desde qué costa salvo Europa sin llevar a Vale a otro altar? | Dibujar el recorrido de *Shared dream* y los cambios de apoyo antes de lanzarlo. | Descubrir una maniobra sobre la carta. Demasiadas rutas taparían los plazos. |
| [Cliff Harris](#harris) · *Democracy 4* | ¿Dónde puedo sacrificar cuarenta sin detener el rito? | Comparar apoyo e ingreso efectivo tras la orden. | Entender por qué funcionó un plan. Mostrar todas las causas a la vez volvería a saturar la pantalla. |
| [Tim Keenan](#keenan) · *Duskers* | ¿Qué sabe Vale y qué solo sospecho que hará? | Un sueño insinúa hasta dos destinos posteriores a la visita confirmada. | Sentir que alguien sigue el mismo rastro. Una sospecha que parezca una cuenta regresiva provocaría falsas alarmas. |
| [Jakub «Kuba» Stokalski](#stokalski) · *Frostpunk* | ¿Quiénes son los cuarenta que salvarán Oceanía? | Ver las bajas que causaría una falsa profecía y la posibilidad de rescatar al señuelo. | Alivio al salvar el altar e incomodidad al reconocer a quién se abandonó. Una reprimenda explícita debilitaría el dilema. |
| [John J. Lumpkin](#lumpkin) · *Terra Invicta* | ¿Me conviene que la policía descubra al otro culto antes que la logia? | Hacer que la visibilidad determine qué local registra la policía tras la emisión. | Manipular intereses ajenos. Si ocultarse siempre resuelve la disputa, los actores serían predecibles. |
| [Tynan Sylvester](#sylvester) · *RimWorld* | ¿Quién firmará por Tomás y qué perderá por hacerlo? | Un favor entre dos responsables del culto, condicionado por el censo y un rasgo. | Recordar una deuda cuando llegue la siguiente amenaza. Si prestar contactos siempre conviene, la defensa pierde tensión. |

## Decisión del prototipo

En **0.15.0** (`alignment-13`) el mapa sirve para elegir dónde pagar. El expediente permite
anticipar el resultado de la orden y la crónica permite recordar quién asumió la pérdida.
La [regla vigente](Experiencia_y_loops.md#quién-paga-el-costo) y los [controles](../07_UI_UX/Interfaz_y_accesibilidad.md#comparar-antes-de-confirmar)
se mantienen en sus capítulos del GDD.

| Orden | Implementado en el prototipo local | Qué queda fuera de esta prueba |
| --- | --- | --- |
| 1. Anticipar el sacrificio | Rites y la confirmación muestran el apoyo restante y el ingreso neto mensual antes y después. Se separan el poder obtenido, la exposición y el posible freno del rito. | El desglose completo de los indicadores globales de Harris. |
| 2. Comparar regiones | La carta y Regions (G) comparan el mismo sacrificio. En el pacto se comparan el recorrido del vapor y el apoyo al desembarcar. | Las rutas de *Shared dream* y el traslado de eclipses de Vaughan. |
| 3. Elegir quién entrega la lista | Otra célula activa puede entregar los 40 nombres, conservar al menos 20 y recibir hasta 8 de exposición local. El expediente recuerda a quién protegió. | Los contactos prestados de Sylvester y el rescate del señuelo de Stokalski. La memoria del censo pertenece a las congregaciones. |

**Esfuerzo y riesgo para un desarrollador.** La previsión tenía un costo bajo porque el motor
ya calculaba ingresos y apoyo. El peligro era presentar la tasa actual como ingreso garantizado
del mes siguiente. La comparación exigía un esfuerzo medio por la interacción entre foco, tacto
y alertas. Conviene observar si alguien interpreta un color como recomendación. El traslado
también exigía un esfuerzo medio por las reglas de población y la persistencia del favor.
Si una región se convierte siempre en la que paga, conviene repetir la prueba conservando
la comparación y retirando solo el traslado.

El traslado es una decisión de síntesis. Las sospechas de Keenan sobre el siguiente destino de
Vale y la competencia entre facciones de Lumpkin siguen como alternativas independientes.
Introducirlas a la vez dificultaría saber si el jugador comprende el costo de su propia orden.

## Dónde coinciden y qué elegir

**Las seis lecturas quieren que una orden importe dos veces.** El primer efecto se ve al confirmar. El segundo aparece cuando debes defender la nueva costa, cuando el testigo declara o cuando necesitas los contactos que gastaste. Ese segundo momento justifica conservar un nombre o un rastro.

**Precisión o incertidumbre.** Harris permite calcular el costo y Keenan deja espacio para temer lo que sucederá después. Reservaría «Confirmado» para precios, pérdidas directas, apoyo resultante y visitas ya anunciadas. Un sueño puede insinuar el próximo expediente de Vale. El informe debe decir qué observó la célula y cuándo. Ocultar un vencimiento convertiría una derrota evitable en una sorpresa. Mostrar la ruta futura como segura permitiría resolver la persecución de memoria.

**Control o autonomía.** Vaughan premia encontrar una ruta. Lumpkin y Sylvester permiten que los humanos la compliquen. Mantendría las órdenes de Cthulhu fiables. Si una rivalidad deja una copia en manos de la policía, se sabrá antes de firmar. Una logia puede cambiar de objetivo después, mediante una regla visible. Probaría un solo conflicto por vez. Una campaña diplomática y una plantilla de personajes competirían con el objetivo de [15–30 minutos con pausas y sin automatizar decisiones](../00_Indice_y_Control/Decisiones_pendientes.md).

**Pérdida o castigo.** Stokalski y Sylvester aportan el costo humano. Sacrificar ya elimina seguidores, debilita ingresos y puede interrumpir el rito. Añadir una penalización moral general empujaría a evitar una de las acciones centrales. Prefiero que una persona vuelva a firmar un documento cuando la deuda se haga efectiva. La pregunta del cierre sería «¿Qué congregación salvó tu altar?».

## Prueba con jugadores

Comparar 0.14.1 con 0.15.0. Los criterios siguientes son hipótesis.
Las pruebas automáticas verifican los cálculos y los controles. Falta observar las decisiones de personas.

Probar con seis a ocho personas, como plantea el registro de 0.12.0. Alternar el orden de la versión de referencia y el prototipo en dos situaciones equivalentes. Usar una partida completa por persona para observar el ritmo y un estado breve para comprobar la otra interfaz. Evitar enseñar la combinación óptima.

1. **Antes de dar la orden**, pedir que señalen qué altar seguirá activo, cómo cambiará el ingreso y qué peligro está confirmado. Contar cuántos expedientes abren y si distinguen exposición de conocimiento mundial.
2. **En el censo**, preparar una partida donde África es la congregación mayor y Oceanía ya financió su altar. Con 120 fieles en Oceanía, entregar 40 deja 80 y el altar continúa. Repetir con 110, de modo que queden 70 y se interrumpa. Observar si cambia el destino o si el jugador puede defender por qué acepta la interrupción. Comprobar también que identifique a quién perjudica el silencio.
3. **Después del primer altar**, pedir que cuenten qué hizo el mecenas y qué quieren conseguir con el siguiente sueño. Al cierre, preguntar quién pagó por el altar sin abrir la crónica. Registrar duración y pausas. Si recuerdan la cifra pero confunden las células, revisar el parte antes de sumar personajes.

Conservaría la comparación si al menos tres de cada cuatro participantes anticipan el apoyo sin ayuda y disminuyen los recorridos entre paneles respecto a 0.14.1. Mantendría el traslado solo si aparecen al menos dos planes defendibles al variar el apoyo. Son criterios propuestos para una prueba pequeña. No se ha realizado un playtest humano de estas variantes.

---

## Vaughan

**Por dónde viaja el sueño**

**01 de 06** · Interpretación del trabajo de **James Vaughan** en *Plague Inc. y Rebel Inc.*

### Diagnóstico y dirección

**La misma conexión que salva un altar puede guiar a Vale hasta otro.** Haría que el jugador viera ambas cosas sobre la carta antes de dar la orden.

En [el editor de escenarios de *Plague Inc.*](https://cdn.ndemiccreations.com/en/news/196-plague-inc-scenario-creator-intermediate-tutorial), Ndemic muestra cómo cambiar las rutas y las respuestas de los gobiernos obliga a replantear una estrategia. En [su conversación sobre *Rebel Inc.* en el Foro de Estocolmo](https://thedocs.worldbank.org/en/doc/392581559859815932-0200022019/render/VettedTranscriptBaileyVaughninterviewSIPRI.pdf#page=5), Vaughan explica por qué mantuvo la vista global y dio importancia a conocer las necesidades locales. Mi interpretación para Cthulhu es que cada orden debería cambiar qué lugar merece atención a continuación.

**Fortaleza del GDD.** En *Mapa estratégico y ritmo*, «Función del mapa», el apoyo necesario varía de 75 fieles en Oceanía a 450 en Asia del Sur. *Experiencia y loops*, cambios de `alignment-8`, añade ventajas regionales, poderes entre células y un investigador que sigue la evidencia. Ya hay razones para fundar el culto en un lugar, reunir poder en otro y defender un tercero.

**Problema prioritario.** *Interfaz, aprendizaje y accesibilidad*, revisión 0.12.3, permite comparar las ocho regiones con **G**. El expediente también enumera las vecinas de un sueño compartido. Para decidir dónde lanzarlo aún hay que reconstruir mentalmente la red después de la orden. Es una hipótesis de fricción, coherente con la pregunta abierta de *09 — Problemas abiertos* sobre si las alertas dejan planificar una expansión. Buscaría el placer de descubrir una maniobra al mirar dos costas distantes.

### Bucle jugable

**Situación ilustrativa con reglas locales 0.14.1.** África y Asia Occidental tienen altares listos. En Europa, el tercer altar quedó sin apoyo con 309 de 325 fieles. Vale llegará allí en un mes. Asia Occidental conserva tres meses de tregua. Sus únicas vecinas activas son Europa y África, ambas con suficientes reclutas y sin exposición al máximo. África tiene 34 de locura. Dispones de 55 de Influence y 25 de Dread.

- **Extender el sueño desde Asia Occidental.** Seleccionas *Shared dream* en **Deep**. Pagas 25 de Dread y recuperas 20 por la ventaja regional. Cada vecina gana 20 fieles, 20 de locura y 10 de exposición. Europa vuelve a sostener el altar con 329 fieles. Vale cambia de rumbo, conserva el plazo y encontrará la tregua al llegar. África alcanza 54 de locura y empieza a sumar conocimiento mundial cada mes que siga en 50 o más. Europa apenas tiene cuatro fieles de sobra.
- **Contener el rastro.** En Europa ordenas una reunión por 32 de Influence. Con 60 reclutas llegas a 369 y sumas 10 de exposición local. Aprovechas el descuento europeo para sobornar a Vale por 20 de Influence y 3 de conocimiento mundial. Conservas el Dread y evitas alterar África, pero quedan solo 3 de Influence para atender otro frente.

**Ampliación propuesta.** Al comparar las órdenes en pausa, la carta dibuja los destinos del sueño y el cambio de rumbo del inspector. Al confirmar, el sello europeo recupera el apoyo y la cuenta de Vale cambia de lugar o desaparece. Si lo desviaste, al mes siguiente la crónica confirma que encontró la sala vacía. Esa confirmación permite aprender la maniobra.

### Progresión

**Inicio.** La primera célula enseña a comparar acceso y apoyo. Si empiezas en África y el pacto ofrece Oceanía, el vapor deja 45 de los 75 fieles necesarios allí, a cambio de 30 de Influence y 2 de conocimiento mundial. El mecenas financia una expansión más lenta. La carta señalaría el trayecto ordinario por Sudamérica y el sobreprecio temporal del puerto rechazado. Abrir otro frente expone una célula más a investigaciones.

**Mitad.** Con un altar listo puedes saltar fronteras con susurros. Con dos puedes enlazar células. Los presagios anuales desde el mes 60 y las visitas de Vale cambian el valor de cada conexión. Aprendes a guardar una tregua para el momento de atraerlo y a dejar pasar un presagio que comprometería tu defensa.

**Despertar.** Con tres altares puedes desviar una investigación hacia una vecina elegible. Desde el mes 200, en Normal, las comprobaciones aleatorias pasan de cada siete meses a cada cuatro y se intensifica la caza de sitios. Una cuarta célula sin altar puede valer más como destino de una falsa profecía que como ofrenda. La carta mostraría qué refugio pierdes si la consumes.

### Mapa, paneles y alertas

La carta destacaría solo las conexiones de la orden seleccionada, con flechas y nombres. **Regions** repetiría los cambios en texto para teclado y pantalla compacta. **Deep** conservaría el precio y la confirmación. **Vale** distinguiría su destino actual de una posible pista posterior. El aviso de un eclipse llevaría directo a **Omens** e indicaría cuántos meses útiles gana el sitio. El libro mayor conservaría el margen del rito. Así se evitan recorridos por ocho expedientes sin automatizar decisiones, como pide D11.

### Tres cambios y una prueba

| Prioridad | Qué aporta | Esfuerzo individual | Riesgo |
|---|---|---|---|
| 1. Comparar el alcance de *Shared dream* sobre la carta | Hace visibles apoyo recuperado, umbrales cruzados y destino de Vale antes de pagar. | Medio. Compartir el cálculo de destinos entre reglas y mapa y probar treguas. | Las flechas pueden ocultar otros plazos. |
| 2. Mostrar el recorrido alternativo al vapor en el pacto | Permite valorar meses de ahorro frente a otra costa expuesta. | Bajo. Consultar conexiones, precio y apoyo en la página existente. | Una ruta destacada puede parecer obligatoria. |
| 3. Permitir enviar un eclipse a un altar vecino | Cambia la regla local. Por los mismos 10 de Influence, elegir ocho meses aquí o hasta seis en otra sede con diez de exposición adicional en destino. Se consume una sola vez. | Medio-alto. Nuevo destino, previsión del rito, pruebas y registro de órdenes. | Podría eliminar el costo de elegir mal la tercera sede. |

**Prototipo 1.** Repetir la situación europea con y sin tregua en Asia Occidental, alternando el orden entre participantes. Antes de confirmar, pedir que señalen dónde llegará Vale y qué altar recuperará apoyo. Registrar aperturas de expedientes, predicciones y cambios de plan. Si dicen que Vale «desaparece» o creen que la tregua viaja con él, corregir la representación antes de añadir rutas nuevas.

**Capítulos del GDD** · [Mapa y ritmo](../03_Mapa_Estrategico/Mapa_y_ritmo.md) · [Experiencia](../02_Game_Design/Experiencia_y_loops.md) · [UI](../07_UI_UX/Interfaz_y_accesibilidad.md) · [Oposición](../05-opposition.md)

[Volver a la comparación](#comparación)

---

## Harris

**¿Qué deja de funcionar si doy esta orden?**

**02 de 06** · Interpretación del trabajo de **Cliff Harris** en *Democracy 4*

### Diagnóstico y dirección

**Que el jugador pueda seguir una consecuencia en ambos sentidos.** Desde una orden, ver qué va a cambiar. Desde un altar detenido, averiguar qué decisión lo dejó así y dónde intervenir.

En *Democracy 4*, [Positech describe cada variable por las influencias que recibe y los efectos que produce](https://www.positech.co.uk/democracy4/mod_simulation.html). [Cliff Harris explica cómo incorporó al historial financiero el impacto de la corrupción y de los ministros](https://www.positech.co.uk/cliffsblog/2021/05/05/updated-democracy-4-to-build-1-28-lots-of-super-cool-balance-tweaks/). Mi interpretación para Cthulhu es colocar la explicación junto al dato que desconcierta al jugador.

La fortaleza del GDD está en *Economía → El sacrificio como intercambio central* y *Población → Madness*. Una misma orden convierte seguidores en poder, debilita los ingresos y puede acelerar un altar o dejarlo sin apoyo. *Interfaz → Menos datos a la vista* documenta una queja por exceso de información. *Problemas abiertos → Adopción y lectura de Madness* deja pendiente saber si alguien busca esa aceleración deliberadamente.

Primero corregiría una discrepancia de lectura en la versión local 0.14.1. El sacrificio de 40 fieles anuncia una caída mensual de 0,56 de influencia, su aporte bruto. Con 30 de conocimiento mundial (*Awareness*), una célula activa que conserva seguidores pierde alrededor de 0,45 al mes, si lo demás sigue igual. El mundo ya reduce ese ingreso un 20 %. El [texto de la vista previa](../../../unity/Assets/Awakening/UI/Text/Prose.cs) usa el valor bruto y el [cálculo de ingreso](../../../unity/Assets/Awakening/Core/Rules/Derived.cs) aplica la reducción mundial. La propuesta conserva las reglas y cambia cómo se explican. La satisfacción vendría de anticipar el daño y encontrar dónde pagarlo.

### Bucle jugable

Escenario de prueba en Normal, durante la preparación, sin talentos. Tienes 75 de *Dread* y los 40 de influencia para financiar el segundo sitio. Faltan 25 de *Dread*. Pausas y comparas **Sacrifice followers** en dos células clandestinas con 110 fieles en Oceanía y 385 en África. En ambas pierdes 40 fieles, ganas los 25 que faltan y dejas 12 puntos de exposición local. El conocimiento mundial permanece en 30 al dar la orden.

- **Sacrificar en Oceanía** deja 70 de los 75 seguidores que necesita el primer altar. Se detiene la preparación hasta reunir cinco más. La locura pasa de 0 a 10, pero el altar solo aprovechará la aceleración cuando recupere apoyo. Conviene si puedes reponerlos pronto y quieres financiar África de inmediato.
- **Sacrificar en África** deja 345 de los 375 necesarios para abrir el segundo sitio allí. El de Oceanía sigue avanzando. La locura africana pasa de 42 a 52 y aporta 2,6 de *Dread* en el siguiente cobro si la célula sobrevive. El [ciclo del motor](../../../unity/Assets/Awakening/Core/Rules/GameEngine.cs) acredita la locura antes de descontar un punto, aunque el capítulo 01 del GDD describe el orden inverso. Mientras siga en 50 o más, añade 0,05 de conocimiento mundial por mes y una nueva amenaza ordinaria allí sería ocultista. Conviene si te urge terminar el primer altar para abrir los poderes del abismo.

Eliges África. El sello de Oceanía sigue activo y la ficha africana cambia a «Faltan 30 fieles». Al avanzar el mes, el desglose muestra cuánto aportó la locura. Se entiende por qué crece la atención aun con menos fieles. Disminuyó la contribución por tamaño del culto, pero apareció otra fuente de atención.

### Progresión

**Inicio.** Al comparar reunir fieles con reservar influencia para el pacto, se aprende a separar dinero disponible, ingreso mensual y evidencia local. Las primeras investigaciones enseñan cuánto cuesta defender una célula expuesta.

**Mitad.** Con un altar listo se puede acelerar otro mediante una visión. La vista previa distingue la investigación de gravedad 3 que provoca la visión del aumento de riesgo por locura. Vale sigue pistas entre regiones. El jugador ya puede decidir dónde concentrar la evidencia y qué célula proteger.

**Despertar.** En Normal las comprobaciones aleatorias pasan de cada siete a cada cuatro meses desde la alineación y se intensifica la caza de sitios. Con tres altares listos puedes desviar una investigación. La comparación muestra quién heredaría el plazo y si un golpe allí interrumpiría el canto.

### Mapa, paneles y alertas

| Superficie | Cambio propuesto |
| --- | --- |
| Mapa y **Regions** | Al seleccionar una orden para comparar, cada destino muestra solo la diferencia decisiva, como «Pierde apoyo» o «Cruza 50 de locura». Elegir la fila abre el expediente. |
| Cabecera | Al consultar influencia, separar aporte de células activas, reducción por conocimiento mundial y mantenimiento. Al consultar *Awareness*, separar cambios instantáneos de aportes mensuales por tamaño, visibilidad y locura. |
| **Region → Cult / Rites / Deep / Omens** | Reemplazar texto repetido por «Ahora», «Por mes» y «Riesgo». Mostrar primero cambios de apoyo o plazos. Un toque o el foco de teclado revela el detalle sin ejecutar la orden. |
| **Threat / Vale** y crónica | Mantener sus plazos independientes. Distinguir una orden que convocó a los ocultistas de los factores que hicieron más probable una tirada. Registrar el cambio de estado una sola vez. |
| Franja del rito | Desde el bloqueo, abrir el expediente en la causa y mostrar el déficit actualizado. Evita recorrer las ocho fichas o restar seguidores a mano. |

### Propuestas y prueba

| Prioridad | Aporte | Esfuerzo individual estimado | Riesgo |
| --- | --- | --- | --- |
| 1. Vista previa del sacrificio con ingreso efectivo y apoyo resultante | Permite detectar qué altar se detendría antes de pagar. | Bajo, 1–2 días para reutilizar los cálculos del motor y comprobar redondeos y topes. | Confundir la tasa actual con una garantía futura. |
| 2. Desglose de los dos indicadores globales | Explica por qué crece la atención y cae el rendimiento. | Medio, 3–5 días para agrupar aportes reales y validar talentos. | Que el desglose eclipse la alerta más urgente. |
| 3. Comparación por orden en **Regions** | Permite elegir dónde asumir el costo. | Medio, 3–5 días para adaptar filas, foco y vista compacta. | Que el resaltado parezca recomendar una jugada. |

**Prototipo 1.** Dar a cinco personas el escenario anterior, sin explicar la regla. Antes de confirmar, pedir que anticipen qué altar avanza, cuál queda bloqueado y qué pasa con la atención mundial. Repetir con 120 fieles en Oceanía. Buscar que al menos cuatro reconozcan que ahora quedarían 80 y reconsideren su plan sin ayuda. Registrar también si confunden la posibilidad de una investigación con una llegada segura.

**Capítulos del GDD** · [Economía](../02-economy.md) · [Población](../03-population.md) · [Visibilidad](../04-visibility.md) · [UI](../07_UI_UX/Interfaz_y_accesibilidad.md)

[Volver a la comparación](#comparación)

---

## Keenan

**¿Quién soñó con el inspector?**

**03 de 06** · Interpretación del trabajo de **Tim Keenan** en *Duskers*

### Diagnóstico y dirección

**Cthulhu percibe el miedo de quienes lo sueñan. Para saber qué descubrieron los humanos, necesita que alguien despierte y se lo cuente.** Haría jugable esa distancia durante la persecución de Vale.

En [*Duskers*, de Misfits Attic](https://store.steampowered.com/app/254320/Duskers/), un sensor puede detectar movimiento sin identificar la causa. Tim Keenan explicó a [PC Gamer](https://www.pcgamer.com/duskers-the-game-about-piloting-drones-through-derelict-spaceships-will-leave-early-access-in-may/) cómo un crujido previo a una posible fuga de radiación permitió prepararse sin revelar dónde ocurriría. Mi interpretación es que la tensión aparece cuando una señal incompleta llega a tiempo para cambiar una orden.

**Fortaleza del GDD.** En «Experiencia y loops», cambios de `alignment-8`, Vale sigue la evidencia entre regiones. «Interfaz y accesibilidad», revisión 0.12.3, distingue su visita de una amenaza simultánea. Esto permite razonar incluso en pausa. **Problema prioritario.** La fecha de la visita se entiende mejor que el motivo de su itinerario. Es una hipótesis que «09 — Problemas abiertos», pruebas de 0.11.0, invita a comprobar. El jugador podría preparar una emboscada y, al reconocer su propia huella en un telegrama, sentir que también lo están cazando.

### Bucle jugable

**Observar.** Propongo tres fuentes con límites constantes.

- **Sueño.** Los fieles de dos regiones recuerdan la misma mano escribiendo direcciones. El sueño señala hasta dos de las pistas más fuertes que Vale podría seguir al terminar su visita. Cada pista corresponde a una célula que Vale podría visitar. Si solo hay una, el sueño muestra una. Si no queda ninguna, el sueño calla. El orden en que aparecen no indica preferencia.
- **Informe del culto.** Un telegrama fechado confirma lo observado en la región. «El secretario pidió copia del plano del altar». Identifica una fuente local de evidencia. Si la situación cambia, el expediente marca el informe como desactualizado. La célula dispersa deja de informar.
- **Visión.** Con un altar listo, Cthulhu puede mirar a través de los ojos del secretario. Ve qué expediente elegiría Vale **ahora** y por qué. Una nueva orden puede cambiar ese resultado. Esta lectura propuesta es independiente del poder vigente *Vision of R’lyeh*, que acelera altares y atrae ocultistas.

**Decidir y ordenar.** Escenario de prueba en Normal, mes 114. Vale llega en un mes a Europa, célula clandestina sin altar, tregua ni investigación. Solo tienes 20 de Influence. El sueño une sus dos vecinas activas. África tiene un altar y Asia Occidental celebra culto público sin altar. Ambas tienen 60 de Exposure, sin Madness y sin haber usado manifestaciones. El efecto mundial de ocultar sigue en descanso. La visión muestra el plano africano encima de los recortes asiáticos.

1. **Sobornar en Europa.** La ventaja europea permite gastar tus 20 de Influence para apartar a Vale durante 24 meses por la vía ordinaria. Sumas 3 de Awareness. Proteges la red si necesitas tiempo para preparar el altar. Una página narrativa aún podría convocarlo.
2. **Ocultar en África.** Gastas los mismos 20. La exposición baja de 60 a su piso de 40 y conservas el margen mundial. Aceptas que Vale investigue Europa y dejas a la congregación pública en la ruta más probable. Conviene si sumar atención mundial te acerca a la derrota.

**Descubrir.** Si eliges ocultar y nada más cambia, al avanzar el mes Vale añade 12 de Exposure en Europa tras la deriva mensual y se abre una investigación con siete meses de aviso sin bonificaciones. El siguiente despacho dice «Vale pidió la lista de asistentes de Asia Occidental. Llega en 12 meses». La crónica compara las pistas antes y después de ocultar el plano. Quedan dos problemas con plazos distintos. Este resultado se explica por la selección vigente de vecinos y evidencia en `Inspector.Tick`. Los indicios y la explicación son nuevos.

### Progresión

**Inicio.** En el censo, callar puede traer a Vale en 12 meses. El jugador aprende que ese destino está confirmado y el sueño posterior solo sugiere adónde seguirá. Puede contener el reclutamiento en una vecina para no dejar más evidencia. Las primeras amenazas aleatorias llegan de una en una.

**Mitad.** Un altar listo permite contrastar las pistas mediante la visión. Con dos, *Shared dream* extiende el culto entre vecinos y puede atraer a Vale al origen. El jugador aprende a usar su propio rastro como señuelo mientras la presión humana aumenta desde el mes 100.

**Despertar.** Desde el mes 200, en Normal, las tiradas pasan de cada siete meses a cada cuatro y se intensifica la caza de altares. Con tres listos, *False prophecy* permite desviar la visita confirmada y la investigación si coinciden. El destino recibe 15 de Exposure y conserva los plazos. Elegir dónde dejar evidencia puede decidir si seguirá en pie el tercer altar.

### Mapa, paneles y alertas

La carta mantiene el plazo de Vale en su destino confirmado. Solo al abrir **Vale** se dibujan rutas punteadas con la etiqueta «Posible». El expediente reúne los informes, la visión y los costos. **Regions** conserva los plazos simultáneos. **Rites** mantiene visible el margen. Al cambiar de destino se actualiza el aviso existente y queda una línea en la crónica. Evitaría abrir ocho expedientes, pedir informes manualmente o pausar por cada pista. Ningún dato crítico depende del color o del sonido.

### Propuestas y prueba

| Prioridad | Aporte | Esfuerzo individual | Riesgo |
|---|---|---|---|
| 1. Sueño de dos destinos | Permite anticiparse sin cambiar la ruta real. | Bajo a medio. Reutilizar la selección de Vale y probar empates y células dispersas. | Confundir una pista con otra amenaza. |
| 2. Telegrama y desenlace | Explica qué rastro inclinó la elección. | Medio. Fechar y conservar la observación al guardar. | Saturar la crónica con repeticiones. |
| 3. Visión desde el altar | Premia una preparación temprana con información precisa. | Medio. Mostrar la preferencia actual y actualizarla al cambiar el estado. | Convertir la persecución en un cálculo resuelto. |

**Prototipo.** Probaría solo el sueño. Alternaría la interfaz actual y la variante en dos escenarios equivalentes con cinco jugadores. Antes de reanudar, les pediría señalar dónde llegará Vale, dónde podría ir después y qué orden cambiaría su ruta. Buscaría que al menos cuatro distingan la visita confirmada de los dos destinos posibles. Si nadie cambia de plan o responden a dos amenazas inexistentes, revisaría la señal antes de añadir la visión.

**Capítulos del GDD** · [Experiencia](../02_Game_Design/Experiencia_y_loops.md) · [Oposición](../05-opposition.md) · [UI](../07_UI_UX/Interfaz_y_accesibilidad.md) · [Problemas](../09-open-problems.md)

[Volver a la comparación](#comparación)

---

## Stokalski

**Los cuarenta que salvaron a Oceanía**

**04 de 06** · Interpretación del trabajo de **Jakub «Kuba» Stokalski** en *Frostpunk*

### Diagnóstico y dirección

Haría que el culto recuerde **quién pagó por mantener abierto cada altar**. La decisión más inquietante de *The Awakening of Cthulhu* podría ser ordenar la desaparición de una congregación que ya salvó el rito una vez. Quiero que el jugador sienta primero alivio al encontrar la salida y después cierta incomodidad al reconocer de quién volvió a echar mano.

En [una entrevista con *PC Gamer*](https://www.pcgamer.com/frostpunk-developers-on-hope-misery-and-the-ultimately-terrifying-book-of-laws/), Jakub «Kuba» Stokalski, diseñador principal de *Frostpunk*, explica que una ventaja concreta puede tentar al jugador a cruzar un límite personal. El cierre repasa las decisiones y deja al jugador juzgar si sobrevivir valió ese precio. Mi interpretación cambia la pregunta porque aquí encarnas a Cthulhu. Quizá nunca te importe salvar a la humanidad, pero puedes llegar a sentir que **le debes algo a una célula**.

La versión local 0.14.1 (`alignment-12`) ya tiene una fortaleza para lograrlo. Según «El sacrificio como intercambio central» de *02 — Economía* y «Pérdida de seguidores y colapso de célula» de *03 — Población*, los mismos fieles generan ingresos, sostienen sitios y pueden convertirse en bajas permanentes. El sacrificio básico entrega 25 Dread y deja 10 de Madness por 40 fieles. Reclutar reemplaza su trabajo, aunque jamás devuelve a los muertos.

El riesgo es que la cuarta célula siempre pague las pérdidas del culto por el simple hecho de carecer de altar. *09 — Problemas abiertos*, en «Pruebas pendientes de la rama local 0.11.0», ya pide observar esa conducta. Es una hipótesis pendiente de prueba humana.

### Observar, decidir, ordenar y descubrir

**Observar.** Escenario de prueba con reglas vigentes, en Normal y sin talentos que alteren los costos. Mes 218 de 224. El rito lleva 7 de 12 meses. Hay tres altares listos. Una investigación ocultista de gravedad 2 golpeará Oceanía el próximo mes. Allí hay 115 fieles y el altar exige 75. Quedan 30 Dread y 20 Influence. Sudamérica, con 250 fieles y sin altar, es la única vecina elegible para recibir el desvío.

**Decidir.** Obstruir cuesta 60 Influence y silenciar cuesta 40 Dread. Dispersar Oceanía durante ocho meses agotaría el plazo. Con tres altares activos, considera estas dos opciones.

**Ordenar.**

- **Devorar el recuerdo.** Gastas 15 Dread y sacrificas a 40 fieles de Oceanía. La investigación desaparece junto con la evidencia que todavía se puede borrar. Conservas 15 Dread para otra emergencia y el altar queda justo en 75. Otra baja antes de reclutar interrumpiría el apoyo.
- **Falsa profecía.** Gastas los 30 Dread. Oceanía conserva sus 115 fieles. Sudamérica recibe la investigación con el mismo vencimiento y suma 15 de exposición. Si dejas que golpee sin cambiar la población, pierde el 16 % de 250. Son cuarenta personas distintas. Conservas el margen del altar y entregas a quienes estaban lejos del peligro.

**Descubrir.** El desvío todavía permite rescatar a los señalados. Si está disponible, dispersar Sudamérica evita las bajas a cambio de ocho meses sin ingresos ni reclutamiento allí. Abandonarla es dejar vencer el aviso sabiendo que podías esconderlos. Propongo que, si recibe el golpe, llegue una copia del parte desde Oceanía. «Hemos recibido la lista de los cuarenta. Al pie figura nuestra dirección, tachada».

### Qué aprende el culto

**Al inicio**, el pacto enseña que expandirte puede ganarte enemigos. Por 30 Influence, el vapor funda una célula lejana con 45 fieles y suma 2 de Awareness. El mecenas rechazado se ofrece a declarar y falsificar el censo pasa de 25 a 40 Influence. Esta reacción ya existe en *Experiencia y loops*, «Cambios de alignment-10». Conservaría el nombre del puerto en el expediente de la congregación fundada por el vapor.

**A mitad de partida**, un altar listo permite enviar susurros a distancia. Con tres puedes desviar amenazas. Vale puede seguir tus conexiones y desde el mes 100 aumenta la presión de las investigaciones. Aprendes a distribuir el peligro. Como ampliación, si una célula sufrió bajas por un desvío, sus sobrevivientes pedirían refuerzos al altar que protegieron. En la próxima reunión de Oceanía podrías dividir los reclutas entre ambas regiones o conservarlos en el altar. Pagarías lo mismo. Cada célula reclutaría de su propia reserva y entre las dos respetarían el límite habitual de la reunión.

**Cerca del despertar**, las sociedades ocultistas intensifican la caza de altares. En *The Waking*, consumir una célula entera adelanta hasta dos meses, tres con *Dreams of R’lyeh*, y suma cinco de Awareness. Destruye también su altar. Aun con el canto completo, tres altares deben seguir listos al cierre mensual. Así lo establecen «Cambios de alignment-8» y la sección de resolución de *Base técnica*. Si abandonaste a la célula de Sudamérica y ahora te dispones a consumirla, sus delegados podrían escribir «Esta vez, ¿a qué dirección enviamos la lista?».

### Lo que debe mostrar el archivo

Conservaría los avisos ordenados por vencimiento, la comparación regional con **G** y los plazos separados de Vale y la investigación, descritos en *Interfaz y accesibilidad*, «Revisión de la interfaz local». La profecía ya anuncia destino, plazo y exposición. Añadiría al mismo panel las bajas previstas en destino y si allí se puede dispersar. Al confirmar, el aviso trasladado abriría directamente las respuestas de Sudamérica. El mapa conservaría un solo aviso para esa investigación.

Tras el golpe, la crónica vincularía la orden, el altar protegido y las bajas reales. Si hubo rescate, registraría cuándo vuelve la célula. Evitaría otra pausa obligatoria y cualquier medidor de culpa.

### Prioridades y prueba

| Prioridad y cambio propuesto | Aporte | Esfuerzo individual estimado | Riesgo de diseño |
|---|---|---|---|
| 1. Prever las bajas en destino y enlazar el aviso | Permite decidir si proteger a ambas células | Bajo, 1–2 días | Confundir una proyección con una pérdida inevitable |
| 2. Recuperar el parte en la última ofrenda | Hace reconocible a la congregación | Medio, 3–4 días con guardado y pruebas | Repetir el recurso hasta volverlo previsible |
| 3. Compartir la próxima reunión | La deuda altera el reparto de apoyo | Alto, 5–8 días con validación y balance | Usar los desvíos para transportar reclutas |

Prototiparía el primer cambio. Repetiría la situación con la dispersión disponible y en espera. Observaría si el jugador identifica quién perdería a los cuarenta, busca cómo proteger a Sudamérica y cambia de orden cuando no puede dispersarla. Al terminar preguntaría «¿Quién sostuvo el altar de Oceanía?». Si solo recuerda el costo en Dread, probaría el parte antes de añadir reglas.

**Capítulos del GDD** · [Economía](../02-economy.md) · [Población](../03-population.md) · [Experiencia](../02_Game_Design/Experiencia_y_loops.md) · [Resolución](../08_Programacion_y_Technical_Design/Base_tecnica.md) · [Problemas](../09-open-problems.md)

[Volver a la comparación](#comparación)

---

## Lumpkin

**¿Quién guarda las voces de los desaparecidos?**

**05 de 06** · Interpretación del trabajo de **John J. Lumpkin** en *Terra Invicta*

### Diagnóstico y dirección

Propongo que cuatro grupos se disputen un disco donde los desaparecidos contestan al pasar lista. Busco que, como Cthulhu, sientas la satisfacción inquietante de salvar un altar ayudando al inspector que te persigue.

La fortaleza de la versión local 0.14.1 (`alignment-12`) está en las decisiones que alguien recuerda. Si rechazas al mecenas, falsificar el censo cuesta 40 Influence en vez de 25 porque declara en tu contra. El inspector Vale sigue rastros entre regiones y tiene su propio plazo. Véanse *Experiencia y loops*, cambios de `alignment-10` y `alignment-8`, y *Mundo y narrativa*, «Decisiones en la partida local».

El problema prioritario aparece al cerrar un expediente. En *Oposición*, «Tipos de amenaza y severidad», el sitio, el culto público y la Madness determinan quién interviene. Puedes calcular cuánto perderás, pero rara vez importa qué querría hacer una logia con lo que averiguó la policía. *Problemas abiertos*, apartado 2, distingue al investigador persistente ya implementado (D) de los cultos rivales todavía pendientes (E).

En su [presentación de Terra Invicta](https://www.reddit.com/r/Xcom/comments/jiqdog/hey_long_warriors_i_want_to_invite_you_to_check/), John J. Lumpkin describe siete facciones humanas que persiguen fines distintos ante una misma llegada extraterrestre. La [descripción de Pavonis](https://store.steampowered.com/app/1176470/Terra_Invicta/) añade un interés compartido que puede enfrentar a los aliados al decidir qué investigar. En mi interpretación, cada grupo puede cumplir su objetivo aunque Cthulhu despierte. Seguiríamos el destino de un único disco en 15 a 30 minutos.

### Observar, decidir, ordenar y descubrir

**Observar.** Imagina que, después del censo, en dificultad Normal se abre *The Wireless Choir*. Tienes 40 de Awareness. Tu célula clandestina de Oceanía es la más expuesta, con 60 fieles, 30 personas reclutables y 45 de Exposure. El altar exige 75 fieles. Ya resolviste el primer expediente de Vale y el inspector va rumbo a Oceanía. Llega en cuatro meses. En la radio, el locutor lee nombres del censo. Los oyentes reconocen las voces que responden.

**Decidir.** ¿Necesitas financiar ese altar ahora o te conviene reducir lo que sabe el mundo? Las órdenes y sus efectos inmediatos son los vigentes. La disputa por el disco es nueva.

**Ordenar.** Con *Sing their names* reclutas hasta 100 personas. Aquí sumas 30, alcanzas 90 fieles y cumples el requisito con 46 de Awareness. Con *Cut the wires* conservas 60 fieles, bajas a 35 de Awareness y subes a 60 de Exposure. El mundo sospecha menos, pero dejas más pistas locales.

**Descubrir.** La página anuncia qué pasará en seis meses. Si transmitiste, el Coro de las Viudas, un culto rival, intenta repetir la emisión para que todas las familias escuchen a sus muertos. El gobierno quiere impedir el pánico y solo tiene agentes para registrar un local. Si en ese momento tu congregación está oculta, la policía interviene la emisora del Coro y confisca el disco. Si celebras en público, registra tu templo, el Coro conserva el disco para transmitir y sumas 3 de Awareness. Ocultarte sacrifica el bono de reclutamiento público.

Si cortaste los cables, una sociedad ocultista recoge el disco. Sus miembros necesitan seis meses para ubicar el altar por el sonido de las mareas. Vale quiere identificar a los desaparecidos. Si llega antes de que pasen los seis meses y encuentra la célula activa y sin tregua, incauta el disco como prueba. Quizá te convenga dejarlo entrar, aun a riesgo de perder hasta tres meses de preparación en un altar ya financiado.

### Qué cambia a medida que despiertas

**Inicio.** Aprendes a anticipar las consecuencias de elegir mecenas o fundar una célula lejana. Ampliaría el censo. Si entregas cuarenta nombres, las familias fundan el Coro con esa lista. Si falsificas, callas o la radio se adelanta al censo, reúnen testimonios por su cuenta.

**Mitad.** Aprendes a distinguir quién busca publicidad y quién necesita silencio. Con un altar listo ya puedes enviar susurros a otra región. Propongo que, si la policía clausura la emisora, las Viudas se refugien en la primera célula que reciba esos susurros y publiquen allí su lista, con 10 de Exposure adicional. Puedes elegir dónde darles refugio o prescindir del poder.

**Cerca del despertar.** Con tres altares listos puedes desviar a Vale mediante *False prophecy*. Desde el mes 200 las sociedades intensifican la caza de altares. El valor de ese poder cambia según quién tenga el disco. Si Vale se lo quitó a la logia, su informe quedaría bajo llave y las logias omitirían el altar de la región grabada, aquí Oceanía, en el ataque coordinado de *The Breach*. Si la logia completa el análisis, comparte las coordenadas. En ese caso, o si el disco quedó con el Coro o el gobierno, el ataque sigue las reglas actuales. Gastar la protección de 48 meses sigue evitando todo el ataque. Se conservan los plazos y la exigencia de tres sitios de *Sitios rituales*, «El rito final y su previsión». La crónica diría quién logró difundir, identificar o silenciar las voces.

### Mapa, paneles y alertas

Usaría la lista de despachos y la comparación regional de *Interfaz y accesibilidad*, «Revisión de la interfaz local». Una sola línea junto a Oceanía diría «El Coro intentará emitir en 6 meses». Al abrirla verías quién tiene el disco, dónde intervendrá la policía y qué cambiaría al ocultarte. La pestaña de Vale conservaría su fecha independiente.

Antes de confirmar, mostraría el apoyo resultante, el costo mundial y qué depende de la próxima visita de Vale. Al resolverse, el mismo despacho pasaría a la crónica con fecha y causa. Así evitas revisar ocho expedientes o responder otra ventana obligatoria.

### Prioridades y prueba

| Prioridad | Aporte | Esfuerzo estimado para una persona | Riesgo de diseño |
| --- | --- | --- | --- |
| 1. Emisión y registro policial | Permite dirigir a la policía mediante la visibilidad | 3 a 5 días con aviso, guardado y pruebas | Ocultarse siempre podría resultar demasiado fácil |
| 2. Vale intercepta a la logia | Vuelve útil tolerar una visita | 4 a 6 días con previsión y ajuste de *The Breach* | Confundir la excepción local con la protección completa |
| 3. Refugio de las Viudas | Conecta el censo con la expansión | 2 a 4 días con textos y vista previa | Desalentar el uso de susurros |

Probaría primero la emisión en Oceanía con la misma semilla, una vez con 60 fieles y otra con 90. Observaría si la persona anticipa qué local registrarán, cambia de orden al variar el apoyo y explica después quién consiguió transmitir. Si todos se ocultan justo antes del registro y vuelven a abrir enseguida, revisaría esa salida antes de ampliar la campaña.

**Capítulos del GDD** · [Oposición](../05-opposition.md) · [Narrativa](../04_Narrativa/Mundo_y_narrativa.md) · [Experiencia](../02_Game_Design/Experiencia_y_loops.md) · [Problemas](../09-open-problems.md)

[Volver a la comparación](#comparación)

---

## Sylvester

**La firma de Adela en el expediente de Tomás**

**06 de 06** · Interpretación del trabajo de **Tynan Sylvester** en *RimWorld*

### Diagnóstico y dirección

Quiero que al terminar una partida de *The Awakening of Cthulhu* alguien cuente «Adela salvó el altar de Tomás. Cuatro meses después, cuando fueron por ella, ya había gastado sus contactos». El jugador dio una orden razonable. La historia nace cuando reconoce quién pagó por cumplirla.

**La fortaleza de la versión local 0.14.1** (`alignment-12`) está en «Decisiones en la partida local» de *Mundo y narrativa sistémica* y en *Experiencia y loops*, «Cambios de `alignment-10`». El mecenas rechazado ofrece su testimonio y falsificar el censo pasa de 25 a 40 de Influence. Si ungiste a Inez, abrir la puerta al visitante te cuesta a la profetisa y su ingreso mensual de Dread.

**El problema prioritario** aparece entre esas páginas. En «Las tres respuestas y el respiro» de *Oposición*, usar contactos hoy te deja doce meses sin poder volver a obstruir en esa región. El expediente recuerda cuánto tardan en recuperarse. Falta saber quién los arriesgó y por quién lo hizo.

La [descripción de *RimWorld*](https://rimworldgame.com/) destaca los vínculos que se forman y se rompen entre colonos. En [su presentación sobre *RimWorld* en la GDC de 2017](https://media.gdcvault.com/gdc2017/Presentations/Sylvester_Tynan_RimWorld_Contrarian_Ridiculous.pdf#page=10), Tynan Sylvester relaciona la interpretación del jugador con señales abstractas que conservan importancia a largo plazo. También propone diseñar desde la emoción del personaje. Mi interpretación para Cthulhu es darle a una firma dos momentos de lectura. Primero parece un favor. Después puede parecer una condena.

### Observar, decidir, ordenar y descubrir

**Ampliación propuesta.** En el censo, Tomás representa a la célula activa más numerosa y Adela a la segunda. Si hay una sola, el censo sigue igual. La semilla fija un rasgo de Adela que ves en la página del censo. Tomás, meticuloso con los registros, siempre conserva una copia de las firmas. Adela sabe dónde encontrarla. Si es protectora, respalda a Tomás cuando falsifica el censo para salvar a cuarenta fieles y lo culpa si entrega sus nombres. Si es fanática, admira que los entregue por el culto y considera cobarde la falsificación. Callar deja a ambos sin compromiso.

**Cambio de regla.** Una vez por partida, si los contactos de Tomás aún se recuperan, puedes ordenar que Adela use los suyos para obstruir en su lugar. Ambas células deben seguir activas y Adela debe tener contactos disponibles. Si es leal, firma con su nombre. Si es rival, exige que Tomás firme también y entrega la copia del registro a la policía de la región de Tomás. Eso suma 8 de Exposure allí. Sin compromiso, la ayuda queda fuera de la lista. Las tres respuestas habituales conservan sus condiciones.

**Observas** una investigación ocultista de severidad 2 contra el altar de Tomás en Oceanía. La provocaste al financiar el altar hace cinco meses. Vence en dos y sus contactos vuelven en cinco. Otra amenaza alcanzará a Adela en Sudamérica en cuatro meses. Falsificaste el censo y Adela es protectora. Sin talentos que modifiquen los precios, comparas dos órdenes.

- **Obstruir con la firma de Adela** cuesta 60 de Influence. Oceanía obtiene al menos cinco meses de tregua y los contactos de Tomás conservan su fecha de regreso. Sudamérica pierde la posibilidad de obstruir durante doce meses. Conservas el Dread reservado para iniciar el rito y puedes dispersar la célula de Adela si su altar aún puede esperar.
- **Silenciar en Oceanía** cuesta 40 de Dread, suma 6 de Awareness mundial y 6 de Exposure local. Obtienes la misma tregua y Adela conserva sus contactos. Conviene si el altar de Adela va justo de tiempo y puedes recuperar el Dread.

**Descubres** el resultado al abrir el aviso de Sudamérica. «Adela firmó por Tomás. Sus contactos vuelven ocho meses después del golpe previsto». El golpe todavía se puede evitar. Con una Adela fanática, la misma falsificación crea una rivalidad. Si usas su firma, la copia puede agravar una investigación futura contra Tomás.

### Cómo cambia la relación durante la campaña

**Inicio.** El pacto enseña que los testigos recuerdan. Al llegar al censo ya puedes pagar por ocultar ausencias, entregar cuarenta fieles o callar y atraer a Vale en doce meses. Añadiría la reacción de Adela a cada opción antes de elegir. Así descubres qué entiende ella por lealtad.

**Mitad.** Con un altar listo puedes enviar susurros a otra costa. Con dos puedes enlazar células vecinas, aunque Vale sigue el rastro. Aprendes a reservar la firma para proteger un altar en peligro. Si una célula colapsa, termina el vínculo. Refundarla deja atrás a sus antiguos responsables.

**Cerca del despertar.** Desde el mes 200, en Normal, las tiradas de amenazas pasan de cada siete meses a cada cuatro. Con tres altares listos puedes desviar una investigación mediante una falsa profecía. En *The Waking* puedes consumir una congregación entera desde **Rites**. Si eliges la de Adela después de su favor, la crónica recupera su firma junto a la última orden.

### Mapa, paneles y alertas

Conservaría el mapa y los avisos ordenados por vencimiento de «Carta de las mareas» en *Interfaz, aprendizaje y accesibilidad*. Al enfocar la firma en **Threat**, resaltaría ambas regiones. Una línea mostraría motivo, costo, exposición y fecha de recuperación junto al plazo que peligra en Sudamérica. Así evitas alternar expedientes para comparar fechas.

Tras confirmar, el aviso de Sudamérica explicaría el bloqueo y **C** abriría la crónica fechada. Guardaría el favor por separado porque la crónica conserva solo las últimas cien entradas.

### Prioridades y prueba

| Prioridad y cambio | Aporte | Esfuerzo individual estimado | Riesgo de diseño |
|---|---|---|---|
| 1. Censo y firma prestada | Una decisión cambia la defensa posterior | Medio, 4–6 días con previsión, guardado y pruebas | Que el favor vuelva trivial una amenaza |
| 2. Mostrar ambos plazos en Threat | Permite anticipar quién queda expuesto | Bajo, 1–2 días | Que el texto oculte el vencimiento |
| 3. Recuperar la firma al cierre | Conecta el favor con el destino de la célula | Bajo, 1–2 días | Atribuirle una pérdida que tuvo otra causa |

**Prototiparía el primero** desde el censo con dos escenarios que solo difieran en el rasgo de Adela. Antes de confirmar, pediría anticipar dónde quedará bloqueada la obstrucción. Observaría si cambia la orden al descubrir la rivalidad. Al terminar, cerraría la crónica y pediría contar qué pasó. Si recuerdan los doce meses pero confunden quién ayudó a quién, revisaría el texto del segundo aviso antes de sumar personajes.

**Capítulos del GDD** · [Narrativa](../04_Narrativa/Mundo_y_narrativa.md) · [Oposición](../05-opposition.md) · [Experiencia](../02_Game_Design/Experiencia_y_loops.md) · [UI](../07_UI_UX/Interfaz_y_accesibilidad.md)

[Volver a la comparación](#comparación)

---

## Los primeros diez minutos

Ejemplo en **Normal**, semilla **`sal`**, inicio en África. La revisión original simuló ambas ramas con el [motor](../../../unity/Assets/Awakening/Core/Rules/GameEngine.cs) de 0.14.1, sin comprar talentos ni usar presagios. Los minutos de lectura y pausa son ilustrativos. Los meses, precios y resultados de esta apertura salen de la simulación. La comparación y el traslado de nombres se incorporaron en 0.15.0. Esta apertura ilustra decisiones y no mide la duración de una sesión humana.

**0:00–1:30 · Una voz en el puerto.** Fundas la primera célula en África con 100 fieles, 35 de influencia y 20 de Dread. El actor Corvin Ashgrove ofrece sus salones. Un capitán zarpa hacia Oceanía. Puedes gastar 32 en reunir más fieles, pero decides ahorrar. A los siete meses, con 45,20 de influencia, llega el pacto.

**1:30–3:00 · La primera apuesta.** Corvin pide 45 y aporta 1,2 de influencia bruta al mes mientras permanezca secreto. El vapor pide 30 y deja 45 fieles en una costa que normalmente exigiría pasar por Sudamérica. También puedes rechazar a ambos. La hoja del pacto indica que llegarás con 45 de los 75 fieles necesarios en Oceanía. Eliges el vapor. Aparece una segunda célula, la exposición de Oceanía sube a 3 y el conocimiento mundial aumenta en 2. Ahora tienes un lugar al que quieres volver.

**3:00–5:00 · Los primeros cuarenta.** En el mes 18 gastas 10 de influencia en cosechar el sueño del pabellón. Obtienes 30 de Dread y sumas 5 de conocimiento mundial. Todavía faltan 10 de Dread para el primer altar. Sacrificar en Oceanía dejaría unos 16 fieles. Lo haces en África. La reserva llega a 75 de Dread, África queda con unos 86 fieles y allí aparecen 10 de locura y 12 de exposición. En el mes 23 reúnes 60 más en Oceanía por 32 de influencia. Ya puedes sostener el altar, pero te quedan apenas 8,15 de influencia para financiarlo.

**5:00–6:30 · La firma.** En el mes 28 inspiras a Inez en Oceanía. Sus cuadros atraen a 80 personas y suman 20 de locura. En el mes 38 llega el censo. Al pie está la firma de Corvin. Su testimonio encarece la falsificación de 25 a 40. Podrías entregar cuarenta nombres o callar y atraer a Vale. En 0.15.0 también puedes pedir la lista a África, que ya pagó el primer sacrificio. Decides falsificar. De los 65,18 de influencia quedan 25,18. El altar tendrá que esperar.

**6:30–8:30 · La logia encuentra la costa.** En el mes 42 pagas 40 de influencia y 60 de Dread. El altar queda financiado, suma 8 de conocimiento mundial y provoca una investigación ocultista que vence en el mes 52. Te quedan 3,08 de influencia. Puedes silenciar a los testigos ahora por 20 de Dread, 3 de conocimiento mundial y 6 de exposición. Prefieres reservar el Dread para el primer susurro. En el mes 50 aún tienes 29,51 de influencia. Dejas correr un mes más y pausas.

**8:30–10:00 · La puerta bajo el agua.** En el mes 51 ya puedes pagar 30 para obstruir. La investigación desaparece un mes antes del golpe. En el 52 sellas la puerta que pintó Inez. La tregua de doce meses impide que se abran nuevas investigaciones aleatorias en Oceanía durante ese plazo. Para el mes 66 el altar está listo y acumulas el primer mes de protección contra el ataque coordinado del rito.

| Si solo cambias la orden del mes 51 | Fieles en Oceanía al mes 66 | Influencia disponible | Primer altar | ¿Puedes enviar un susurro? |
|---|---:|---:|---|---|
| Obstruir | 225 | 56,79 | 24 de 24 meses | Sí |
| Aceptar el golpe | 207 | 83,39 | 18 de 24 meses | Todavía no |

Ahora puedes gastar 20 de tus 28,25 de Dread para que hasta 80 personas en Sudamérica sueñen con la misma ciudad. Las dos costas ganarían 15 de locura cada una. También puedes abrir allí una célula corriente por 30 de influencia y empezar con 35 fieles. Faltan dos altares. **¿Haces que el sueño cruce el océano esta noche o guardas el poder para el segundo altar?**
