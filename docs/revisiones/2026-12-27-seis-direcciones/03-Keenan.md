# ¿Quién soñó con el inspector?

**03 de 06** · Interpretación del trabajo de **Tim Keenan** en *Duskers*\
[Comparación y prototipo](README.md)

## Diagnóstico y dirección

**Cthulhu percibe el miedo de quienes lo sueñan. Para saber qué descubrieron los humanos, necesita que alguien despierte y se lo cuente.** Haría jugable esa distancia durante la persecución de Vale.

En [*Duskers*, de Misfits Attic](https://store.steampowered.com/app/254320/Duskers/), un sensor puede detectar movimiento sin identificar la causa. Tim Keenan explicó a [PC Gamer](https://www.pcgamer.com/duskers-the-game-about-piloting-drones-through-derelict-spaceships-will-leave-early-access-in-may/) cómo un crujido previo a una posible fuga de radiación permitió prepararse sin revelar dónde ocurriría. Mi interpretación es que la tensión aparece cuando una señal incompleta llega a tiempo para cambiar una orden.

**Fortaleza del GDD.** En «Experiencia y loops», cambios de `alignment-8`, Vale sigue la evidencia entre regiones. «Interfaz y accesibilidad», revisión 0.12.3, distingue su visita de una amenaza simultánea. Esto permite razonar incluso en pausa. **Problema prioritario.** La fecha de la visita se entiende mejor que el motivo de su itinerario. Es una hipótesis que «09 — Problemas abiertos», pruebas de 0.11.0, invita a comprobar. El jugador podría preparar una emboscada y, al reconocer su propia huella en un telegrama, sentir que también lo están cazando.

## Bucle jugable

**Observar.** Propongo tres fuentes con límites constantes.

- **Sueño.** Los fieles de dos regiones recuerdan la misma mano escribiendo direcciones. El sueño señala hasta dos de las pistas más fuertes que Vale podría seguir al terminar su visita. Cada pista corresponde a una célula que Vale podría visitar. Si solo hay una, el sueño muestra una. Si no queda ninguna, el sueño calla. El orden en que aparecen no indica preferencia.
- **Informe del culto.** Un telegrama fechado confirma lo observado en la región. «El secretario pidió copia del plano del altar». Identifica una fuente local de evidencia. Si la situación cambia, el expediente marca el informe como desactualizado. La célula dispersa deja de informar.
- **Visión.** Con un altar listo, Cthulhu puede mirar a través de los ojos del secretario. Ve qué expediente elegiría Vale **ahora** y por qué. Una nueva orden puede cambiar ese resultado. Esta lectura propuesta es independiente del poder vigente *Vision of R’lyeh*, que acelera altares y atrae ocultistas.

**Decidir y ordenar.** Escenario de prueba en Normal, mes 114. Vale llega en un mes a Europa, célula clandestina sin altar, tregua ni investigación. Solo tienes 20 de Influence. El sueño une sus dos vecinas activas. África tiene un altar y Asia Occidental celebra culto público sin altar. Ambas tienen 60 de Exposure, sin Madness y sin haber usado manifestaciones. El efecto mundial de ocultar sigue en descanso. La visión muestra el plano africano encima de los recortes asiáticos.

1. **Sobornar en Europa.** La ventaja europea permite gastar tus 20 de Influence para apartar a Vale durante 24 meses por la vía ordinaria. Sumas 3 de Awareness. Proteges la red si necesitas tiempo para preparar el altar. Una página narrativa aún podría convocarlo.
2. **Ocultar en África.** Gastas los mismos 20. La exposición baja de 60 a su piso de 40 y conservas el margen mundial. Aceptas que Vale investigue Europa y dejas a la congregación pública en la ruta más probable. Conviene si sumar atención mundial te acerca a la derrota.

**Descubrir.** Si eliges ocultar y nada más cambia, al avanzar el mes Vale añade 12 de Exposure en Europa tras la deriva mensual y se abre una investigación con siete meses de aviso sin bonificaciones. El siguiente despacho dice «Vale pidió la lista de asistentes de Asia Occidental. Llega en 12 meses». La crónica compara las pistas antes y después de ocultar el plano. Quedan dos problemas con plazos distintos. Este resultado se explica por la selección vigente de vecinos y evidencia en `Inspector.Tick`. Los indicios y la explicación son nuevos.

## Progresión

**Inicio.** En el censo, callar puede traer a Vale en 12 meses. El jugador aprende que ese destino está confirmado y el sueño posterior solo sugiere adónde seguirá. Puede contener el reclutamiento en una vecina para no dejar más evidencia. Las primeras amenazas aleatorias llegan de una en una.

**Mitad.** Un altar listo permite contrastar las pistas mediante la visión. Con dos, *Shared dream* extiende el culto entre vecinos y puede atraer a Vale al origen. El jugador aprende a usar su propio rastro como señuelo mientras la presión humana aumenta desde el mes 100.

**Despertar.** Desde el mes 200, en Normal, las tiradas pasan de cada siete meses a cada cuatro y se intensifica la caza de altares. Con tres listos, *False prophecy* permite desviar la visita confirmada y la investigación si coinciden. El destino recibe 15 de Exposure y conserva los plazos. Elegir dónde dejar evidencia puede decidir si seguirá en pie el tercer altar.

## Mapa, paneles y alertas

La carta mantiene el plazo de Vale en su destino confirmado. Solo al abrir **Vale** se dibujan rutas punteadas con la etiqueta «Posible». El expediente reúne los informes, la visión y los costos. **Regions** conserva los plazos simultáneos. **Rites** mantiene visible el margen. Al cambiar de destino se actualiza el aviso existente y queda una línea en la crónica. Evitaría abrir ocho expedientes, pedir informes manualmente o pausar por cada pista. Ningún dato crítico depende del color o del sonido.

## Propuestas y prueba

| Prioridad | Aporte | Esfuerzo individual | Riesgo |
|---|---|---|---|
| 1. Sueño de dos destinos | Permite anticiparse sin cambiar la ruta real. | Bajo a medio. Reutilizar la selección de Vale y probar empates y células dispersas. | Confundir una pista con otra amenaza. |
| 2. Telegrama y desenlace | Explica qué rastro inclinó la elección. | Medio. Fechar y conservar la observación al guardar. | Saturar la crónica con repeticiones. |
| 3. Visión desde el altar | Premia una preparación temprana con información precisa. | Medio. Mostrar la preferencia actual y actualizarla al cambiar el estado. | Convertir la persecución en un cálculo resuelto. |

**Prototipo.** Probaría solo el sueño. Alternaría la interfaz actual y la variante en dos escenarios equivalentes con cinco jugadores. Antes de reanudar, les pediría señalar dónde llegará Vale, dónde podría ir después y qué orden cambiaría su ruta. Buscaría que al menos cuatro distingan la visita confirmada de los dos destinos posibles. Si nadie cambia de plan o responden a dos amenazas inexistentes, revisaría la señal antes de añadir la visión.

**Capítulos del GDD** · [Experiencia](../../gdd/02_Game_Design/Experiencia_y_loops.md) · [Oposición](../../gdd/05-opposition.md) · [UI](../../gdd/07_UI_UX/Interfaz_y_accesibilidad.md) · [Problemas](../../gdd/09-open-problems.md)
