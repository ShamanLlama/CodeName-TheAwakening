# The Awakening of Cthulhu · Seis direcciones de diseño

**Recomiendo que el jugador elija en el mapa qué congregación pagará por acercarlo al despertar.** Una orden puede salvar un altar, dejar sin defensas a otra costa y darle una pista a Vale. La partida debería permitir anticipar los dos primeros efectos y temer el tercero.

El mejor lugar para probarlo es el censo. Cuando el funcionario pide cuarenta nombres, ¿entregas a quienes sostienen el altar, falsificas el registro con el dinero de tu próxima defensa o dejas que venga el inspector? Propongo probar una cuarta posibilidad dentro de la misma decisión. **Otra célula podría entregar sus nombres y dejar un rastro en su propia región.**

## Las seis lecturas independientes

Cada agente leyó íntegramente el [GDD consolidado](../../GDD_consolidado.md) y el [GDD modular](../../gdd/README.md). Las seis propuestas interpretan trabajo público documentado en cada informe. Los diseñadores citados no participaron en la revisión. Los enlaces de la primera columna abren los diagnósticos, ejemplos, progresión, pantallas, tres prioridades y prueba de cada agente.

| Informe y referencia | Pregunta que mueve la partida | Qué probaría primero | Cómo se sentiría y qué podría perder |
|---|---|---|---|
| [James Vaughan](01-Vaughan.md) · *Plague Inc.* y *Rebel Inc.* | ¿Desde qué costa salvo Europa sin llevar a Vale a otro altar? | Dibujar el recorrido de *Shared dream* y los cambios de apoyo antes de lanzarlo. | Descubrir una maniobra sobre la carta. Demasiadas rutas taparían los plazos. |
| [Cliff Harris](02-Harris.md) · *Democracy 4* | ¿Dónde puedo sacrificar cuarenta sin detener el rito? | Comparar apoyo e ingreso efectivo tras la orden. | Entender por qué funcionó un plan. Mostrar todas las causas a la vez volvería a saturar la pantalla. |
| [Tim Keenan](03-Keenan.md) · *Duskers* | ¿Qué sabe Vale y qué solo sospecho que hará? | Un sueño insinúa hasta dos destinos posteriores a la visita confirmada. | Sentir que alguien sigue el mismo rastro. Una sospecha que parezca una cuenta regresiva provocaría falsas alarmas. |
| [Jakub «Kuba» Stokalski](04-Stokalski.md) · *Frostpunk* | ¿Quiénes son los cuarenta que salvarán Oceanía? | Ver las bajas que causaría una falsa profecía y la posibilidad de rescatar al señuelo. | Alivio al salvar el altar e incomodidad al reconocer a quién se abandonó. Una reprimenda explícita debilitaría el dilema. |
| [John J. Lumpkin](05-Lumpkin.md) · *Terra Invicta* | ¿Me conviene que la policía descubra al otro culto antes que la logia? | Hacer que la visibilidad determine qué local registra la policía tras la emisión. | Manipular intereses ajenos. Si ocultarse siempre resuelve la disputa, los actores serían predecibles. |
| [Tynan Sylvester](06-Sylvester.md) · *RimWorld* | ¿Quién firmará por Tomás y qué perderá por hacerlo? | Un favor entre dos responsables del culto, condicionado por el censo y un rasgo. | Recordar una deuda cuando llegue la siguiente amenaza. Si prestar contactos siempre conviene, la defensa pierde tensión. |

## Qué ya funciona y qué falta comprobar

Tomo como base la [versión local 0.14.1, con reglas `alignment-12`](../../playtests/versiones.md). La demo pública 0.11.0 y el consolidado conservan etapas anteriores. Cuando difieren, priorizo los capítulos modulares recientes y las [reglas ejecutables](../../../unity/Assets/Awakening/Core/Rules/Balance.cs), según [Control y origen](../../gdd/00_Indice_y_Control/Control_y_origen.md).

- **Ya hay una estrategia geográfica.** El [mapa](../../gdd/03_Mapa_Estrategico/Mapa_y_ritmo.md) tiene ocho regiones. Oceanía necesita 75 fieles para sostener un sitio y África 375. Los [poderes de Cthulhu](../../gdd/02_Game_Design/Experiencia_y_loops.md) cambian el valor de las conexiones. Con un altar listo, los susurros saltan fronteras. Con dos, el sueño enlaza a los vecinos. Con tres, una falsa profecía desvía la persecución.
- **Ya existe memoria.** El [pacto y el censo](../../gdd/04_Narrativa/Mundo_y_narrativa.md) convierten un rechazo en un testimonio. La decisión sobre Inez vuelve con el visitante. El jugador ya puede comparar regiones con **G**, inspeccionar acciones y revisar avisos por vencimiento en la [interfaz actual](../../gdd/07_UI_UX/Interfaz_y_accesibilidad.md). Falta saber si conecta esos datos a tiempo para actuar.
- **El peligro local y la derrota mundial tienen causas distintas.** Una célula deja [evidencia local](../../gdd/04-visibility.md) y el mundo acumula conocimiento del culto. Alcanzar 100 de conocimiento puede terminar la partida. En Normal, la [oposición](../../gdd/05-opposition.md) comprueba amenazas cada siete meses durante la preparación y cada cuatro desde el mes 200. Un altar puede convocar a los ocultistas entre comprobaciones. En septiembre de 1924 se abre una ventana de 24 meses. El [rito](../../gdd/06-ritual-sites.md) exige tres sitios listos y 100 de Dread para comenzar. Requiere 12 meses de avance acumulado, u ocho con la Procesión y cinco regiones públicas al inicio.
- **La evidencia humana es limitada.** El [registro de versiones](../../playtests/versiones.md) recoge una queja por exceso de datos en la etapa 0.9.4 y comentarios sobre clics repetitivos que motivaron la agenda de 0.12.0. Las [simulaciones](../../gdd/07-balance.md) miden desenlaces. No establecen si la agenda actual ya resolvió esas dificultades. La primera prueba debe incluir la interfaz vigente.

## Dónde coinciden y qué elegir

**Las seis lecturas quieren que una orden importe dos veces.** El primer efecto se ve al confirmar. El segundo aparece cuando debes defender la nueva costa, cuando el testigo declara o cuando necesitas los contactos que gastaste. Ese segundo momento justifica conservar un nombre o un rastro.

**Precisión o incertidumbre.** Harris permite calcular el costo y Keenan deja espacio para temer lo que sucederá después. Reservaría «Confirmado» para precios, pérdidas directas, apoyo resultante y visitas ya anunciadas. Un sueño puede insinuar el próximo expediente de Vale. El informe debe decir qué observó la célula y cuándo. Ocultar un vencimiento convertiría una derrota evitable en una sorpresa. Mostrar la ruta futura como segura permitiría resolver la persecución de memoria.

**Control o autonomía.** Vaughan premia encontrar una ruta. Lumpkin y Sylvester permiten que los humanos la compliquen. Mantendría las órdenes de Cthulhu fiables. Si una rivalidad deja una copia en manos de la policía, se sabrá antes de firmar. Una logia puede cambiar de objetivo después, mediante una regla visible. Probaría un solo conflicto por vez. Una campaña diplomática y una plantilla de personajes competirían con el objetivo de [15–30 minutos con pausas y sin automatizar decisiones](../../gdd/00_Indice_y_Control/Decisiones_pendientes.md).

**Pérdida o castigo.** Stokalski y Sylvester aportan el costo humano. Sacrificar ya elimina seguidores, debilita ingresos y puede interrumpir el rito. Añadir una penalización moral general empujaría a evitar una de las acciones centrales. Prefiero que una persona vuelva a firmar un documento cuando la deuda se haga efectiva. La pregunta del cierre sería «¿Qué congregación salvó tu altar?».

## Próximo prototipo, en orden de implementación

Elegiría el mapa de Vaughan como centro y la claridad de Harris como condición para que funcione. El censo pone a prueba la memoria del sacrificio que exploran Stokalski y Sylvester usando una página que ya existe. Dejaría los indicios de Keenan para una prueba posterior de la ruta de Vale. Si antes de actuar el jugador ya confunde probabilidades y plazos, otra fuente de información complicaría el diagnóstico. La red de facciones de Lumpkin sería la expansión más costosa de mantener porque sus efectos atraviesan la radio, los poderes, la IA de Vale y el rito.

### 1. Mostrar cuánto apoyo queda tras el sacrificio

**Primero, una previsión correcta.** En **Rites**, sustituir parte del texto actual por el apoyo resultante y el cambio inmediato del ingreso neto. Por ejemplo, «Oceanía · 110 → 70 de 75 · Se detiene el altar». Al desplegar, separar los 25 de Dread y los 10 de locura que da un sacrificio básico de los 12 de exposición local y el posible aumento de presión. Sacrificar reduce el crecimiento futuro del conocimiento por tamaño del culto. El conocimiento acumulado permanece.

Usaría la misma vista previa para la orden y su confirmación. La caída bruta de 0,56 de influencia al mes se convierte en 0,448 con 30 de conocimiento global, si las demás condiciones se mantienen. Calcular la diferencia entre ambos estados evita que la pantalla prometa una cifra incorrecta. **Esfuerzo bajo.** El riesgo es dar por seguro el ingreso futuro. Rotularlo como tasa actual.

### 2. Comparar destinos de la misma orden sobre la carta

**Después, elegir dónde pagar.** Al enfocar el sacrificio, mostrar sobre cada célula elegible los fieles que quedarían y si se interrumpe un altar. **G** ofrece la misma comparación en texto. En este modo, seleccionar una región muestra la previsión. Solo la confirmación ejecuta la orden. Al salir desaparecen las proyecciones. No añadir una capa permanente ni ordenar las regiones de mejor a peor.

Reutilizar la comparación en la hoja del pacto para mostrar qué distancia ahorra el vapor y cuántos fieles faltan al llegar. Si se acepta al mecenas, indicar hasta cuándo se encarece el puerto. **Esfuerzo medio.** Comprobar foco, primer toque y legibilidad con alertas simultáneas. Si el jugador interpreta un resaltado como consejo, quitar la jerarquía visual y conservar las diferencias.

### 3. Permitir que otra célula entregue los cuarenta nombres

**Por último, cambiar una regla.** Es una síntesis nueva de las lecturas sobre territorio, sacrificio y lealtad. Hoy el [censo](../../../unity/Assets/Awakening/Core/Rules/Stories.cs) recae sobre la mayor célula activa. Falsificar, callar y entregar allí los nombres conservan sus efectos. Al elegir entregar nombres se podría señalar otra célula activa con al menos 60 fieles. Se pierden 40 en el destino y deben quedar al menos 20. El traslado deja **8 de exposición en la célula que entrega la lista**, cifra experimental tomada de la falsificación. Nunca genera Dread ni locura. Si ninguna otra célula cumple las condiciones, se mantiene el flujo actual.

La crónica identifica a ambas congregaciones. Al volver a seleccionar la que pagó, su expediente recuerda el favor junto a su estado presente. Si pierde el apoyo por la orden, la alerta enlaza el altar detenido. **Esfuerzo medio.** Hay que validar la población, conservar el destino tras recargar y distinguir esa entrega de un sacrificio ritual. El riesgo es crear una región que siempre pague las pérdidas. Si ocurre, retiraría el traslado y conservaría la comparación.

## Cómo decidir si vale la pena

Probar con seis a ocho personas, como plantea el registro de 0.12.0. Alternar el orden de la versión vigente y la variante en dos situaciones equivalentes. Usar una partida completa por persona para observar el ritmo y un estado breve para comprobar la otra interfaz. Evitar enseñar la combinación óptima.

1. **Antes de dar la orden**, pedir que señalen qué altar seguirá activo, cómo cambiará el ingreso y qué peligro está confirmado. Contar cuántos expedientes abren y si distinguen exposición de conocimiento mundial.
2. **En el censo**, preparar una partida donde África es la congregación mayor y Oceanía ya financió su altar. Con 120 fieles en Oceanía, entregar 40 deja 80 y el altar continúa. Repetir con 110, de modo que queden 70 y se interrumpa. Observar si cambia el destino o si el jugador puede defender por qué acepta la interrupción. Comprobar también que identifique a quién perjudica el silencio.
3. **Después del primer altar**, pedir que cuenten qué hizo el mecenas y qué quieren conseguir con el siguiente sueño. Al cierre, preguntar quién pagó por el altar sin abrir la crónica. Registrar duración y pausas. Si recuerdan la cifra pero confunden las células, revisar el parte antes de sumar personajes.

Conservaría la comparación si al menos tres de cada cuatro participantes anticipan el apoyo sin ayuda y disminuyen los recorridos entre paneles respecto a la interfaz vigente. Mantendría el traslado solo si aparecen al menos dos planes defendibles al variar el apoyo. Son criterios propuestos para una prueba pequeña. No se ha realizado un playtest humano de estas variantes.

## Los primeros diez minutos

Ejemplo en **Normal**, semilla **`sal`**, inicio en África. Ejecuté ambas ramas del ejemplo con el [motor local](../../../unity/Assets/Awakening/Core/Rules/GameEngine.cs), sin comprar talentos ni usar presagios. También comprobé por separado las reglas de los seis escenarios con estados preparados. Los minutos de lectura y pausa son ilustrativos. Los meses, precios y resultados de esta apertura salen de la simulación. Las nuevas vistas y la opción de trasladar nombres solo pertenecen al prototipo.

**0:00–1:30 · Una voz en el puerto.** Fundas la primera célula en África con 100 fieles, 35 de influencia y 20 de Dread. El actor Corvin Ashgrove ofrece sus salones. Un capitán zarpa hacia Oceanía. Puedes gastar 32 en reunir más fieles, pero decides ahorrar. A los siete meses, con 45,20 de influencia, llega el pacto.

**1:30–3:00 · La primera apuesta.** Corvin pide 45 y aporta 1,2 de influencia bruta al mes mientras permanezca secreto. El vapor pide 30 y deja 45 fieles en una costa que normalmente exigiría pasar por Sudamérica. También puedes rechazar a ambos. En la carta propuesta ves «Oceanía · 45 de 75». Eliges el vapor. Aparece una segunda célula, la exposición de Oceanía sube a 3 y el conocimiento mundial aumenta en 2. Ahora tienes un lugar al que quieres volver.

**3:00–5:00 · Los primeros cuarenta.** En el mes 18 gastas 10 de influencia en cosechar el sueño del pabellón. Obtienes 30 de Dread y sumas 5 de conocimiento mundial. Todavía faltan 10 de Dread para el primer altar. Sacrificar en Oceanía dejaría unos 16 fieles. Lo haces en África. La reserva llega a 75 de Dread, África queda con unos 86 fieles y allí aparecen 10 de locura y 12 de exposición. En el mes 23 reúnes 60 más en Oceanía por 32 de influencia. Ya puedes sostener el altar, pero te quedan apenas 8,15 de influencia para financiarlo.

**5:00–6:30 · La firma.** En el mes 28 inspiras a Inez en Oceanía. Sus cuadros atraen a 80 personas y suman 20 de locura. En el mes 38 llega el censo. Al pie está la firma de Corvin. Su testimonio encarece la falsificación de 25 a 40. Podrías entregar cuarenta nombres o callar y atraer a Vale. En el prototipo también podrías pedir la lista a África, que ya pagó el primer sacrificio. Decides falsificar. De los 65,18 de influencia quedan 25,18. El altar tendrá que esperar.

**6:30–8:30 · La logia encuentra la costa.** En el mes 42 pagas 40 de influencia y 60 de Dread. El altar queda financiado, suma 8 de conocimiento mundial y provoca una investigación ocultista que vence en el mes 52. Te quedan 3,08 de influencia. Puedes silenciar a los testigos ahora por 20 de Dread, 3 de conocimiento mundial y 6 de exposición. Prefieres reservar el Dread para el primer susurro. En el mes 50 aún tienes 29,51 de influencia. Dejas correr un mes más y pausas.

**8:30–10:00 · La puerta bajo el agua.** En el mes 51 ya puedes pagar 30 para obstruir. La investigación desaparece un mes antes del golpe. En el 52 sellas la puerta que pintó Inez. La tregua de doce meses impide que se abran nuevas investigaciones aleatorias en Oceanía durante ese plazo. Para el mes 66 el altar está listo y acumulas el primer mes de protección contra el ataque coordinado del rito.

| Si solo cambias la orden del mes 51 | Fieles en Oceanía al mes 66 | Influencia disponible | Primer altar | ¿Puedes enviar un susurro? |
|---|---:|---:|---|---|
| Obstruir | 225 | 56,79 | 24 de 24 meses | Sí |
| Aceptar el golpe | 207 | 83,39 | 18 de 24 meses | Todavía no |

Ahora puedes gastar 20 de tus 28,25 de Dread para que hasta 80 personas en Sudamérica sueñen con la misma ciudad. Las dos costas ganarían 15 de locura cada una. También puedes abrir allí una célula corriente por 30 de influencia y empezar con 35 fieles. Faltan dos altares. **¿Haces que el sueño cruce el océano esta noche o guardas el poder para el segundo altar?**
