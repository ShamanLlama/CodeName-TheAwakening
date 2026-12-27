# Los cuarenta que salvaron a Oceanía

**04 de 06** · Interpretación del trabajo de **Jakub «Kuba» Stokalski** en *Frostpunk*\
[Comparación y prototipo](README.md)

## Diagnóstico y dirección

Haría que el culto recuerde **quién pagó por mantener abierto cada altar**. La decisión más inquietante de *The Awakening of Cthulhu* podría ser ordenar la desaparición de una congregación que ya salvó el rito una vez. Quiero que el jugador sienta primero alivio al encontrar la salida y después cierta incomodidad al reconocer de quién volvió a echar mano.

En [una entrevista con *PC Gamer*](https://www.pcgamer.com/frostpunk-developers-on-hope-misery-and-the-ultimately-terrifying-book-of-laws/), Jakub «Kuba» Stokalski, diseñador principal de *Frostpunk*, explica que una ventaja concreta puede tentar al jugador a cruzar un límite personal. El cierre repasa las decisiones y deja al jugador juzgar si sobrevivir valió ese precio. Mi interpretación cambia la pregunta porque aquí encarnas a Cthulhu. Quizá nunca te importe salvar a la humanidad, pero puedes llegar a sentir que **le debes algo a una célula**.

La versión local 0.14.1 (`alignment-12`) ya tiene una fortaleza para lograrlo. Según «El sacrificio como intercambio central» de *02 — Economía* y «Pérdida de seguidores y colapso de célula» de *03 — Población*, los mismos fieles generan ingresos, sostienen sitios y pueden convertirse en bajas permanentes. El sacrificio básico entrega 25 Dread y deja 10 de Madness por 40 fieles. Reclutar reemplaza su trabajo, aunque jamás devuelve a los muertos.

El riesgo es que la cuarta célula siempre pague las pérdidas del culto por el simple hecho de carecer de altar. *09 — Problemas abiertos*, en «Pruebas pendientes de la rama local 0.11.0», ya pide observar esa conducta. Es una hipótesis pendiente de prueba humana.

## Observar, decidir, ordenar y descubrir

**Observar.** Escenario de prueba con reglas vigentes, en Normal y sin talentos que alteren los costos. Mes 218 de 224. El rito lleva 7 de 12 meses. Hay tres altares listos. Una investigación ocultista de gravedad 2 golpeará Oceanía el próximo mes. Allí hay 115 fieles y el altar exige 75. Quedan 30 Dread y 20 Influence. Sudamérica, con 250 fieles y sin altar, es la única vecina elegible para recibir el desvío.

**Decidir.** Obstruir cuesta 60 Influence y silenciar cuesta 40 Dread. Dispersar Oceanía durante ocho meses agotaría el plazo. Con tres altares activos, considera estas dos opciones.

**Ordenar.**

- **Devorar el recuerdo.** Gastas 15 Dread y sacrificas a 40 fieles de Oceanía. La investigación desaparece junto con la evidencia que todavía se puede borrar. Conservas 15 Dread para otra emergencia y el altar queda justo en 75. Otra baja antes de reclutar interrumpiría el apoyo.
- **Falsa profecía.** Gastas los 30 Dread. Oceanía conserva sus 115 fieles. Sudamérica recibe la investigación con el mismo vencimiento y suma 15 de exposición. Si dejas que golpee sin cambiar la población, pierde el 16 % de 250. Son cuarenta personas distintas. Conservas el margen del altar y entregas a quienes estaban lejos del peligro.

**Descubrir.** El desvío todavía permite rescatar a los señalados. Si está disponible, dispersar Sudamérica evita las bajas a cambio de ocho meses sin ingresos ni reclutamiento allí. Abandonarla es dejar vencer el aviso sabiendo que podías esconderlos. Propongo que, si recibe el golpe, llegue una copia del parte desde Oceanía. «Hemos recibido la lista de los cuarenta. Al pie figura nuestra dirección, tachada».

## Qué aprende el culto

**Al inicio**, el pacto enseña que expandirte puede ganarte enemigos. Por 30 Influence, el vapor funda una célula lejana con 45 fieles y suma 2 de Awareness. El mecenas rechazado se ofrece a declarar y falsificar el censo pasa de 25 a 40 Influence. Esta reacción ya existe en *Experiencia y loops*, «Cambios de alignment-10». Conservaría el nombre del puerto en el expediente de la congregación fundada por el vapor.

**A mitad de partida**, un altar listo permite enviar susurros a distancia. Con tres puedes desviar amenazas. Vale puede seguir tus conexiones y desde el mes 100 aumenta la presión de las investigaciones. Aprendes a distribuir el peligro. Como ampliación, si una célula sufrió bajas por un desvío, sus sobrevivientes pedirían refuerzos al altar que protegieron. En la próxima reunión de Oceanía podrías dividir los reclutas entre ambas regiones o conservarlos en el altar. Pagarías lo mismo. Cada célula reclutaría de su propia reserva y entre las dos respetarían el límite habitual de la reunión.

**Cerca del despertar**, las sociedades ocultistas intensifican la caza de altares. En *The Waking*, consumir una célula entera adelanta hasta dos meses, tres con *Dreams of R’lyeh*, y suma cinco de Awareness. Destruye también su altar. Aun con el canto completo, tres altares deben seguir listos al cierre mensual. Así lo establecen «Cambios de alignment-8» y la sección de resolución de *Base técnica*. Si abandonaste a la célula de Sudamérica y ahora te dispones a consumirla, sus delegados podrían escribir «Esta vez, ¿a qué dirección enviamos la lista?».

## Lo que debe mostrar el archivo

Conservaría los avisos ordenados por vencimiento, la comparación regional con **G** y los plazos separados de Vale y la investigación, descritos en *Interfaz y accesibilidad*, «Revisión de la interfaz local». La profecía ya anuncia destino, plazo y exposición. Añadiría al mismo panel las bajas previstas en destino y si allí se puede dispersar. Al confirmar, el aviso trasladado abriría directamente las respuestas de Sudamérica. El mapa conservaría un solo aviso para esa investigación.

Tras el golpe, la crónica vincularía la orden, el altar protegido y las bajas reales. Si hubo rescate, registraría cuándo vuelve la célula. Evitaría otra pausa obligatoria y cualquier medidor de culpa.

## Prioridades y prueba

| Prioridad y cambio propuesto | Aporte | Esfuerzo individual estimado | Riesgo de diseño |
|---|---|---|---|
| 1. Prever las bajas en destino y enlazar el aviso | Permite decidir si proteger a ambas células | Bajo, 1–2 días | Confundir una proyección con una pérdida inevitable |
| 2. Recuperar el parte en la última ofrenda | Hace reconocible a la congregación | Medio, 3–4 días con guardado y pruebas | Repetir el recurso hasta volverlo previsible |
| 3. Compartir la próxima reunión | La deuda altera el reparto de apoyo | Alto, 5–8 días con validación y balance | Usar los desvíos para transportar reclutas |

Prototiparía el primer cambio. Repetiría la situación con la dispersión disponible y en espera. Observaría si el jugador identifica quién perdería a los cuarenta, busca cómo proteger a Sudamérica y cambia de orden cuando no puede dispersarla. Al terminar preguntaría «¿Quién sostuvo el altar de Oceanía?». Si solo recuerda el costo en Dread, probaría el parte antes de añadir reglas.

**Capítulos del GDD** · [Economía](../../gdd/02-economy.md) · [Población](../../gdd/03-population.md) · [Experiencia](../../gdd/02_Game_Design/Experiencia_y_loops.md) · [Resolución](../../gdd/08_Programacion_y_Technical_Design/Base_tecnica.md) · [Problemas](../../gdd/09-open-problems.md)
