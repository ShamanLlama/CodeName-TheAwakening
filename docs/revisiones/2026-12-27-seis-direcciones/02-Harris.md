# ¿Qué deja de funcionar si doy esta orden?

**02 de 06** · Interpretación del trabajo de **Cliff Harris** en *Democracy 4*\
[Comparación y prototipo](README.md)

## Diagnóstico y dirección

**Que el jugador pueda seguir una consecuencia en ambos sentidos.** Desde una orden, ver qué va a cambiar. Desde un altar detenido, averiguar qué decisión lo dejó así y dónde intervenir.

En *Democracy 4*, [Positech describe cada variable por las influencias que recibe y los efectos que produce](https://www.positech.co.uk/democracy4/mod_simulation.html). [Cliff Harris explica cómo incorporó al historial financiero el impacto de la corrupción y de los ministros](https://www.positech.co.uk/cliffsblog/2021/05/05/updated-democracy-4-to-build-1-28-lots-of-super-cool-balance-tweaks/). Mi interpretación para Cthulhu es colocar la explicación junto al dato que desconcierta al jugador.

La fortaleza del GDD está en *Economía → El sacrificio como intercambio central* y *Población → Madness*. Una misma orden convierte seguidores en poder, debilita los ingresos y puede acelerar un altar o dejarlo sin apoyo. *Interfaz → Menos datos a la vista* documenta una queja por exceso de información. *Problemas abiertos → Adopción y lectura de Madness* deja pendiente saber si alguien busca esa aceleración deliberadamente.

Primero corregiría una discrepancia de lectura en la versión local 0.14.1. El sacrificio de 40 fieles anuncia una caída mensual de 0,56 de influencia, su aporte bruto. Con 30 de conocimiento mundial (*Awareness*), una célula activa que conserva seguidores pierde alrededor de 0,45 al mes, si lo demás sigue igual. El mundo ya reduce ese ingreso un 20 %. El [texto de la vista previa](../../../unity/Assets/Awakening/UI/Text/Prose.cs) usa el valor bruto y el [cálculo de ingreso](../../../unity/Assets/Awakening/Core/Rules/Derived.cs) aplica la reducción mundial. La propuesta conserva las reglas y cambia cómo se explican. La satisfacción vendría de anticipar el daño y encontrar dónde pagarlo.

## Bucle jugable

Escenario de prueba en Normal, durante la preparación, sin talentos. Tienes 75 de *Dread* y los 40 de influencia para financiar el segundo sitio. Faltan 25 de *Dread*. Pausas y comparas **Sacrifice followers** en dos células clandestinas con 110 fieles en Oceanía y 385 en África. En ambas pierdes 40 fieles, ganas los 25 que faltan y dejas 12 puntos de exposición local. El conocimiento mundial permanece en 30 al dar la orden.

- **Sacrificar en Oceanía** deja 70 de los 75 seguidores que necesita el primer altar. Se detiene la preparación hasta reunir cinco más. La locura pasa de 0 a 10, pero el altar solo aprovechará la aceleración cuando recupere apoyo. Conviene si puedes reponerlos pronto y quieres financiar África de inmediato.
- **Sacrificar en África** deja 345 de los 375 necesarios para abrir el segundo sitio allí. El de Oceanía sigue avanzando. La locura africana pasa de 42 a 52 y aporta 2,6 de *Dread* en el siguiente cobro si la célula sobrevive. El [ciclo del motor](../../../unity/Assets/Awakening/Core/Rules/GameEngine.cs) acredita la locura antes de descontar un punto, aunque el capítulo 01 del GDD describe el orden inverso. Mientras siga en 50 o más, añade 0,05 de conocimiento mundial por mes y una nueva amenaza ordinaria allí sería ocultista. Conviene si te urge terminar el primer altar para abrir los poderes del abismo.

Eliges África. El sello de Oceanía sigue activo y la ficha africana cambia a «Faltan 30 fieles». Al avanzar el mes, el desglose muestra cuánto aportó la locura. Se entiende por qué crece la atención aun con menos fieles. Disminuyó la contribución por tamaño del culto, pero apareció otra fuente de atención.

## Progresión

**Inicio.** Al comparar reunir fieles con reservar influencia para el pacto, se aprende a separar dinero disponible, ingreso mensual y evidencia local. Las primeras investigaciones enseñan cuánto cuesta defender una célula expuesta.

**Mitad.** Con un altar listo se puede acelerar otro mediante una visión. La vista previa distingue la investigación de gravedad 3 que provoca la visión del aumento de riesgo por locura. Vale sigue pistas entre regiones. El jugador ya puede decidir dónde concentrar la evidencia y qué célula proteger.

**Despertar.** En Normal las comprobaciones aleatorias pasan de cada siete a cada cuatro meses desde la alineación y se intensifica la caza de sitios. Con tres altares listos puedes desviar una investigación. La comparación muestra quién heredaría el plazo y si un golpe allí interrumpiría el canto.

## Mapa, paneles y alertas

| Superficie | Cambio propuesto |
| --- | --- |
| Mapa y **Regions** | Al seleccionar una orden para comparar, cada destino muestra solo la diferencia decisiva, como «Pierde apoyo» o «Cruza 50 de locura». Elegir la fila abre el expediente. |
| Cabecera | Al consultar influencia, separar aporte de células activas, reducción por conocimiento mundial y mantenimiento. Al consultar *Awareness*, separar cambios instantáneos de aportes mensuales por tamaño, visibilidad y locura. |
| **Region → Cult / Rites / Deep / Omens** | Reemplazar texto repetido por «Ahora», «Por mes» y «Riesgo». Mostrar primero cambios de apoyo o plazos. Un toque o el foco de teclado revela el detalle sin ejecutar la orden. |
| **Threat / Vale** y crónica | Mantener sus plazos independientes. Distinguir una orden que convocó a los ocultistas de los factores que hicieron más probable una tirada. Registrar el cambio de estado una sola vez. |
| Franja del rito | Desde el bloqueo, abrir el expediente en la causa y mostrar el déficit actualizado. Evita recorrer las ocho fichas o restar seguidores a mano. |

## Propuestas y prueba

| Prioridad | Aporte | Esfuerzo individual estimado | Riesgo |
| --- | --- | --- | --- |
| 1. Vista previa del sacrificio con ingreso efectivo y apoyo resultante | Permite detectar qué altar se detendría antes de pagar. | Bajo, 1–2 días para reutilizar los cálculos del motor y comprobar redondeos y topes. | Confundir la tasa actual con una garantía futura. |
| 2. Desglose de los dos indicadores globales | Explica por qué crece la atención y cae el rendimiento. | Medio, 3–5 días para agrupar aportes reales y validar talentos. | Que el desglose eclipse la alerta más urgente. |
| 3. Comparación por orden en **Regions** | Permite elegir dónde asumir el costo. | Medio, 3–5 días para adaptar filas, foco y vista compacta. | Que el resaltado parezca recomendar una jugada. |

**Prototipo 1.** Dar a cinco personas el escenario anterior, sin explicar la regla. Antes de confirmar, pedir que anticipen qué altar avanza, cuál queda bloqueado y qué pasa con la atención mundial. Repetir con 120 fieles en Oceanía. Buscar que al menos cuatro reconozcan que ahora quedarían 80 y reconsideren su plan sin ayuda. Registrar también si confunden la posibilidad de una investigación con una llegada segura.

**Capítulos del GDD** · [Economía](../../gdd/02-economy.md) · [Población](../../gdd/03-population.md) · [Visibilidad](../../gdd/04-visibility.md) · [UI](../../gdd/07_UI_UX/Interfaz_y_accesibilidad.md)
