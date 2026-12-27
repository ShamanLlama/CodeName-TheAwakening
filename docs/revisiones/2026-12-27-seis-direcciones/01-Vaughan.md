# Por dónde viaja el sueño

**01 de 06** · Interpretación del trabajo de **James Vaughan** en *Plague Inc. y Rebel Inc.*\
[Comparación y prototipo](README.md)

## Diagnóstico y dirección

**La misma conexión que salva un altar puede guiar a Vale hasta otro.** Haría que el jugador viera ambas cosas sobre la carta antes de dar la orden.

En [el editor de escenarios de *Plague Inc.*](https://cdn.ndemiccreations.com/en/news/196-plague-inc-scenario-creator-intermediate-tutorial), Ndemic muestra cómo cambiar las rutas y las respuestas de los gobiernos obliga a replantear una estrategia. En [su conversación sobre *Rebel Inc.* en el Foro de Estocolmo](https://thedocs.worldbank.org/en/doc/392581559859815932-0200022019/render/VettedTranscriptBaileyVaughninterviewSIPRI.pdf#page=5), Vaughan explica por qué mantuvo la vista global y dio importancia a conocer las necesidades locales. Mi interpretación para Cthulhu es que cada orden debería cambiar qué lugar merece atención a continuación.

**Fortaleza del GDD.** En *Mapa estratégico y ritmo*, «Función del mapa», el apoyo necesario varía de 75 fieles en Oceanía a 450 en Asia del Sur. *Experiencia y loops*, cambios de `alignment-8`, añade ventajas regionales, poderes entre células y un investigador que sigue la evidencia. Ya hay razones para fundar el culto en un lugar, reunir poder en otro y defender un tercero.

**Problema prioritario.** *Interfaz, aprendizaje y accesibilidad*, revisión 0.12.3, permite comparar las ocho regiones con **G**. El expediente también enumera las vecinas de un sueño compartido. Para decidir dónde lanzarlo aún hay que reconstruir mentalmente la red después de la orden. Es una hipótesis de fricción, coherente con la pregunta abierta de *09 — Problemas abiertos* sobre si las alertas dejan planificar una expansión. Buscaría el placer de descubrir una maniobra al mirar dos costas distantes.

## Bucle jugable

**Situación ilustrativa con reglas locales 0.14.1.** África y Asia Occidental tienen altares listos. En Europa, el tercer altar quedó sin apoyo con 309 de 325 fieles. Vale llegará allí en un mes. Asia Occidental conserva tres meses de tregua. Sus únicas vecinas activas son Europa y África, ambas con suficientes reclutas y sin exposición al máximo. África tiene 34 de locura. Dispones de 55 de Influence y 25 de Dread.

- **Extender el sueño desde Asia Occidental.** Seleccionas *Shared dream* en **Deep**. Pagas 25 de Dread y recuperas 20 por la ventaja regional. Cada vecina gana 20 fieles, 20 de locura y 10 de exposición. Europa vuelve a sostener el altar con 329 fieles. Vale cambia de rumbo, conserva el plazo y encontrará la tregua al llegar. África alcanza 54 de locura y empieza a sumar conocimiento mundial cada mes que siga en 50 o más. Europa apenas tiene cuatro fieles de sobra.
- **Contener el rastro.** En Europa ordenas una reunión por 32 de Influence. Con 60 reclutas llegas a 369 y sumas 10 de exposición local. Aprovechas el descuento europeo para sobornar a Vale por 20 de Influence y 3 de conocimiento mundial. Conservas el Dread y evitas alterar África, pero quedan solo 3 de Influence para atender otro frente.

**Ampliación propuesta.** Al comparar las órdenes en pausa, la carta dibuja los destinos del sueño y el cambio de rumbo del inspector. Al confirmar, el sello europeo recupera el apoyo y la cuenta de Vale cambia de lugar o desaparece. Si lo desviaste, al mes siguiente la crónica confirma que encontró la sala vacía. Esa confirmación permite aprender la maniobra.

## Progresión

**Inicio.** La primera célula enseña a comparar acceso y apoyo. Si empiezas en África y el pacto ofrece Oceanía, el vapor deja 45 de los 75 fieles necesarios allí, a cambio de 30 de Influence y 2 de conocimiento mundial. El mecenas financia una expansión más lenta. La carta señalaría el trayecto ordinario por Sudamérica y el sobreprecio temporal del puerto rechazado. Abrir otro frente expone una célula más a investigaciones.

**Mitad.** Con un altar listo puedes saltar fronteras con susurros. Con dos puedes enlazar células. Los presagios anuales desde el mes 60 y las visitas de Vale cambian el valor de cada conexión. Aprendes a guardar una tregua para el momento de atraerlo y a dejar pasar un presagio que comprometería tu defensa.

**Despertar.** Con tres altares puedes desviar una investigación hacia una vecina elegible. Desde el mes 200, en Normal, las comprobaciones aleatorias pasan de cada siete meses a cada cuatro y se intensifica la caza de sitios. Una cuarta célula sin altar puede valer más como destino de una falsa profecía que como ofrenda. La carta mostraría qué refugio pierdes si la consumes.

## Mapa, paneles y alertas

La carta destacaría solo las conexiones de la orden seleccionada, con flechas y nombres. **Regions** repetiría los cambios en texto para teclado y pantalla compacta. **Deep** conservaría el precio y la confirmación. **Vale** distinguiría su destino actual de una posible pista posterior. El aviso de un eclipse llevaría directo a **Omens** e indicaría cuántos meses útiles gana el sitio. El libro mayor conservaría el margen del rito. Así se evitan recorridos por ocho expedientes sin automatizar decisiones, como pide D11.

## Tres cambios y una prueba

| Prioridad | Qué aporta | Esfuerzo individual | Riesgo |
|---|---|---|---|
| 1. Comparar el alcance de *Shared dream* sobre la carta | Hace visibles apoyo recuperado, umbrales cruzados y destino de Vale antes de pagar. | Medio. Compartir el cálculo de destinos entre reglas y mapa y probar treguas. | Las flechas pueden ocultar otros plazos. |
| 2. Mostrar el recorrido alternativo al vapor en el pacto | Permite valorar meses de ahorro frente a otra costa expuesta. | Bajo. Consultar conexiones, precio y apoyo en la página existente. | Una ruta destacada puede parecer obligatoria. |
| 3. Permitir enviar un eclipse a un altar vecino | Cambia la regla local. Por los mismos 10 de Influence, elegir ocho meses aquí o hasta seis en otra sede con diez de exposición adicional en destino. Se consume una sola vez. | Medio-alto. Nuevo destino, previsión del rito, pruebas y registro de órdenes. | Podría eliminar el costo de elegir mal la tercera sede. |

**Prototipo 1.** Repetir la situación europea con y sin tregua en Asia Occidental, alternando el orden entre participantes. Antes de confirmar, pedir que señalen dónde llegará Vale y qué altar recuperará apoyo. Registrar aperturas de expedientes, predicciones y cambios de plan. Si dicen que Vale «desaparece» o creen que la tregua viaja con él, corregir la representación antes de añadir rutas nuevas.

**Capítulos del GDD** · [Mapa y ritmo](../../gdd/03_Mapa_Estrategico/Mapa_y_ritmo.md) · [Experiencia](../../gdd/02_Game_Design/Experiencia_y_loops.md) · [UI](../../gdd/07_UI_UX/Interfaz_y_accesibilidad.md) · [Oposición](../../gdd/05-opposition.md)
