# Plan de implementación de D29 · El contrarritual

**1 de enero de 2027 · Demo 0.16.0 · `alignment-14` · `awakening-9`**

Las etapas 1 a 3 están conectadas. De la etapa 4 se implementaron Bell y la memoria de
las decisiones en el desenlace. Siguen pendientes la prueba con personas y la evaluación
separada de la persecución mundial. La demo pública usa estas reglas desde el 1 de enero de 2027.

### Cómo probar la primera decisión

En un ejecutable de desarrollo, usa `--scenario relic` para elegir qué hacer con los
testigos. Compara `trail` con `trail-clear` y observa si pagarías un rastro falso y en qué célula.
En `revelation` y `translation` revisa qué descubrieron las logias y qué puede retrasar
Europa. Compara `seal`, `seal-ahead` y `seal-threat` antes de gastar Dread. El escenario
`contained` muestra la derrota. Los escenarios de prueba no usan la partida guardada.

En una partida nueva de Normal, la semilla `measure-4566` permite reproducir tres rutas
con `dotnet run --project core-tests/Tools -- trace race measure-4566`. Sustituye `race`
por `secrecy` o `sabotage` para comparar. Con `race`, las logias ganan
en el mes 223. El sabotaje del mes 205 permite despertar en el 224, con el sello en 45/48.
La ruta clandestina despierta en el 213 sin círculos.

### Verificación local del 1 de enero

Pasaron 492 pruebas de Core y 20 de EditMode. En Linux se verificó la interacción,
incluidos los precios de 57 órdenes. De los 60 perfiles de pantalla, 40 pasaron en la
primera ejecución y 20 al repetirlos con la pista y el círculo disponibles para probar
las dos órdenes nuevas. En WebGL se verificaron el arranque en Chromium y el guardado
del navegador. Queda probar la secuencia completa en WebGL y observar a jugadores.

Después se agregó la vigilia del altar. Pasaron 494 pruebas de Core, 20 de EditMode, los
controles de interacción, los 60 perfiles de pantalla (con renderizado por software) y el
contrato con playtest-lab. No se volvió a compilar ni a probar WebGL.

Con los ajustes D30 a D34 pasan 513 pruebas de Core, 20 de EditMode, los controles de
interacción, los 60 perfiles de pantalla y el contrato con playtest-lab. gtc-web acepta
`awakening-9` desde el 1 de enero de 2027.

El [registro de la versión](../playtests/versiones.md#0160--qué-descubrió-vale) resume
las 864 simulaciones. El repositorio tiene el envío de playtest desactivado; solo lo activa la copia exportada a itch.io.

## Plan original y criterios de prueba

Base de juego 0.15.1, `alignment-13`, `awakening-8`, Unity 6000.3.25f1.
La [decisión D29](../gdd/02_Game_Design/Contrarritual.md) define la dirección. Los costos, las duraciones, los nombres técnicos y los criterios de prueba de este plan
son hipótesis de implementación. Cada etapa debe dejar una situación jugable y comprobable.
Las etapas son internas y pueden formar parte de una misma entrega pública.

## Resultado buscado

Que el jugador pueda explicar **qué descubrieron las logias, qué decisión suya dejó la
pista y por qué eligió ocultarla, sabotear un círculo o apurar el despertar**. Deben
existir partidas donde el secreto evite el contrarritual y otras donde el culto gane
a pesar de que las logias reconstruyeron el sello.

**Orden confirmado.** Empezar con la reliquia y las pistas de Vale para observar
cómo cambia el uso de *Secret gathering* al completar el primer altar. Mantener la
derrota al llegar a 100 de Awareness en la primera prueba. Evaluar la persecución
mundial por separado en la etapa 4. Probar la carrera por el sello en la etapa 2
y conectar ambos sistemas en la 3. Conservar los 200 + 24 meses como punto de partida.

## 1. Probar la reliquia y las pistas de Vale

**Primera tarea.** Escribir en `core-tests/Tests` un caso que lleve al primer altar
listo, resuelva la reliquia y compruebe el destino y la fecha de la visita de Vale
antes y después de una reunión. Reproducirlo en `DevelopmentScenarios` sin usar el
guardado real ni enviar datos. Esta prueba solo requiere una pista que Vale pueda
verificar o perder. Los cinco niveles de conocimiento y los círculos llegan después.

**Comparación propuesta.** Desde una misma partida preparada tras la reliquia,
variar solo si Vale conserva la pista. Mantener iguales Awareness, recursos, regiones,
plazos y opciones de reclutamiento. Dejar disponible una célula que necesite fieles,
otra que pueda servir de señuelo y un destino válido para *Abyssal whispers*.

| Caso | Qué observar en la siguiente decisión |
| --- | --- |
| Pista descartada | Dónde recluta el jugador y qué riesgo acepta sin la pista de la reliquia |
| Pista abierta | Si cambia de región, usa un señuelo, envía un susurro, espera o mantiene su elección y por qué |

- Activar *The Relic Beneath the Altar* una sola vez al tener el primer altar listo
  y sostenido. Conservar su región aunque se interrumpa. Resolver empates con el
  orden estable del mapa. Probar que una acción, un cambio de mes, el avance rápido
  y una recarga no omitan ni dupliquen la página.
- En `Stories`, ofrecer silenciar testigos, dejar investigar y despertar la reliquia.
  Mostrar fieles restantes frente al mínimo, Awareness, Dread, Madness, destino de
  Vale y vencimiento. Dejar investigar debe ser posible sin recursos. Si coincide
  con el censo, otra página o la apertura de la alineación, conservar las decisiones
  pendientes y evitar que el reloj siga mientras una requiera respuesta.
- Registrar la pista con su causa, región y plazo. Separar la evidencia pendiente
  del descubrimiento confirmado. Conservar una visita ya comprometida de Vale.
  Probar que una reunión señuelo pueda desviar una investigación abierta una vez
  sin renovar su plazo. Evitar que encadenar reuniones lo paralice para siempre.
- En `CommonActions`, `Inspector` y `Deep`, anticipar las consecuencias de reunir,
  atraer a Vale o enviar un susurro. Usar primero el reclutamiento actual de
  *Abyssal whispers*. Probar convertir creyentes en dos pasos solo si aporta una
  decisión distinta. Presentar la pista en el expediente, la agenda y la crónica.

**Criterio de salida.** Antes de confirmar, el jugador puede anticipar dónde y cuándo
investigará Vale. Después puede explicar por qué cambió o mantuvo su elección y qué
ocurrió con la pista. Verificar que la previsión coincida con la visita, que una recarga
conserve el plazo y que recuperar apoyo no repita la reliquia. Probar una partida sin
sacrificios ni culto público y otra en la que Awareness llegue a 100 antes del despertar.
Esta última debe terminar por `world_awareness`.

## 2. Probar la carrera por el sello

Con dos círculos activos desde el mes 200, el sello llega a 48 justo al vencer el
calendario. Solo la contribución de un tercer círculo puede adelantar la derrota.
Un rito ordinario sin retrasos dura 12 meses frente a los 16 del rival más rápido.
Si los jugadores siempre pueden ignorar a las logias, revisar los plazos antes de
escribir más eventos.

**Prueba del final.** Escribir en `core-tests/Tests` dos casos desde el mes 210. El primero
debe cambiar de desenlace al desactivar un círculo. En el segundo, despertar a tiempo
ya es posible. Implementar el cálculo en Core y reproducir ambos con
`DevelopmentScenarios`, sin tocar el guardado real ni enviar datos. Fijar las demás
interrupciones en estas pruebas para aislar el efecto del sabotaje.

| Situación | Si el jugador conserva los recursos | Si interrumpe un círculo ocho meses |
| --- | --- | --- |
| Tres círculos, 30/48, rito 4/12 | La humanidad vence en el mes 216 | El culto despierta en el 218 con el sello en 46/48 |
| Tres círculos, 30/48, rito 7/12 | El culto despierta en el 215 | Despierta en el mismo mes, pero pierde la reserva para defender el altar |

En el segundo caso, añadir después una amenaza al altar que pueda silenciarse con
el Dread disponible. Probar si el jugador reconoce el costo de gastarlo en sabotaje.
Como primer valor, ensayar 30 Dread por ocho aportes suspendidos en un círculo activo.
Usar un comando con costo, objetivo y plazo visibles. Evitar encadenarlo gratis o
acumular suspensiones sobre un objetivo ya inactivo.

- Guardar círculos, preparación, suspensión y puntos en `CthulhuProgress`. Separar
  contención de `Ward`, que sigue protegiendo al culto en la Brecha. Mantener el
  estado fuera del catálogo compartido de dioses.
- En `CthulhuRite.AdvanceMonth`, computar ambos avances al cierre de cada mes del
  201 al 224 inclusive, incluso si el culto no empezó o quedó interrumpido. El mes
  200 abre la ventana en pausa. Limitar la contención a 48. Un círculo suspendido
  en el 210 durante ocho meses vuelve a aportar en el 219.
- Integrar la derrota del dios en la resolución mensual de `GameEngine` y
  `VictoryCondition`. Si coinciden los finales, dar prioridad al despertar, luego
  a la contención (`contained`), a Awareness y por último al calendario. Preservar la rendición
  voluntaria y el comportamiento de otros dioses. Una predicción desfavorable del
  sello no implica derrota segura si todavía cabe sabotearlo.
- Compartir el cálculo de plazos entre `Forecast`, la vista previa y el resultado.
  Considerar reactivaciones conocidas. Mostrar qué suposición sostiene el pronóstico,
  incluido cuándo faltan altares. En la alineación, enseñar los dos plazos y el cambio
  antes de confirmar. Al perder, identificar la causa y la región decisiva.

**Criterio de salida.** Comprobar 0, 1, 2 y 3 círculos, 47 + 3 puntos, empate,
último mes, pausa, recarga, Procesión, sacrificios de *Dreams of R'lyeh* y Brecha.
Alternar las dos escenas sin explicar la solución. Si se elige automáticamente la
misma acción, distinguir entre un pronóstico confuso y una opción siempre ventajosa.

## 3. Conectar las pistas con los círculos

**Recorrido completo.** Desde la primera célula hasta el desenlace, obtener tanto una
ruta clandestina sin círculos como una ruta donde las logias completen el sello,
sin forzar estados de desarrollo.

1. Incorporar al progreso de Cthulhu el expediente de cinco niveles de D29. Como
   prueba inicial, cada pista distinta verificada a tiempo por la oposición puede
   subir un nivel. Una pista interceptada no suma. Evitar que una sola amenaza
   puntúe dos veces. Bajar Awareness no borra una prueba ya compartida.
2. Elegir rastros por acciones reales. Usar `ActionCounts` para sacrificios y
   reuniones, `Revealed` para culto público previo y un registro regional específico
   si hace falta distinguir reuniones públicas. Añadir sueños, correspondencia y
   reliquia. Nunca depender del consentimiento para telemetría.
3. Aplicar una consecuencia en cada nivel. Seguir anomalías, confiscar pruebas,
   localizar y atacar altares, y finalmente reconstruir el sello. Anunciar
   *They Know His Name* al llegar a Revelación. Coordinar `Director`, `Threats`
   y Vale para que un golpe no se cobre dos veces ni sustituya una amenaza activa.
4. En Comprensión, probar hasta tres círculos en regiones distintas. Priorizar
   regiones con pruebas verificadas y después la resistencia institucional.
   Desempatar de forma determinista. Ensayar preparación en paralelo de 24 meses
   por círculo en Normal. Mostrar en la carta qué se descubrió y cómo intervenir,
   también en regiones sin célula. Suspender aportes sin borrar puntos acumulados.
5. Probar una intervención por nivel de altares. Con cero, infiltrar o interceptar
   con Influence. Con uno, retrasar una pesquisa mediante sueños. Con dos, desviar
   una investigación o corromper a un ocultista. Con tres, interrumpir un círculo
   dejando evidencia. Comparar primero extensiones de Deep con las órdenes actuales.
   Evaluar robo, soborno y asesinato según el costo que aporten frente a esas opciones.

**Criterio de salida.** El jugador puede trazar la secuencia desde la pista hasta el
círculo. Con las mismas órdenes y semilla, guardar y recargar conserva cada decisión
y plazo. Probar descubrimiento temprano y tardío. Con 24 meses de preparación, empezar
en el 176 permite llegar al 200. Si las logias nunca llegan a tiempo o aparecen siempre,
ajustar el ritmo de investigación y preparación antes de subir la presión general.

## 4. Hacer que el final recuerde la partida

- Preparar *The Last Translation* como escenario de prueba del mes 170. El vapor tarda
  seis meses y el tercer círculo depende del manuscrito. En partida normal, ofrecer
  la escena solo si su historia es posible. Conservar en la crónica la conexión entre
  el destino de Bell, el manuscrito y la región afectada.
- Probar las cuatro salidas de D29. Interceptar, provocar la tormenta, corromper a
  Bell o reservar recursos para el altar. Explicar cuándo se pierde tiempo, dónde
  queda la prueba y qué consecuencias llegan al despertar.
- Recuperar elecciones iniciales en el final. Por ejemplo, los testigos del culto
  público pueden proteger una congregación y también revelar su ubicación. Evaluar
  aparte la variante de sacrificios humanos de las logias y la opción de denunciarlas.
- Comparar las cuatro combinaciones de visibilidad y conocimiento. Solo entonces
  contrastar la derrota a 100 con persecución, confiscaciones y presión económica
  en una variante separada. Revisar *Open worship*, *The world forgets* y la
  posibilidad de recuperarse. Conservar la regla vigente si la alternativa solo
  prolonga una derrota inevitable.

**Criterio de salida.** Al terminar, el jugador identifica una decisión previa que
cambió el final y qué alternativa tenía. Comprobar que controlar el secreto siga
siendo viable sin renunciar a usar los poderes sobrenaturales.

## 5. Validar partidas completas y preparar la entrega

### En cada etapa desde el primer cambio de reglas

- Añadir pruebas de reglas, validación, sesión e interfaz junto con cada mecánica.
  Usar `PreviewAction` y `PerformAction` para compartir legalidad y costos. La
  previsión debe dejar estado y semilla intactos. Revisar las diferencias de las
  diez trazas de referencia antes de actualizarlas.
- Extender clonación, lectura y escritura en `CthulhuProgress`, `GameStateJson`,
  `GameStateValidation` y `SaveData`. Rechazar regiones duplicadas, fechas imposibles,
  puntos fuera de rango y finales incompatibles. Probar también el segundo dios de
  pruebas, las partidas finales y el historial de resultados.
- **Guardados anteriores.** Proponer una migración explícita para `alignment-10` a
  `alignment-13`. No deducir pruebas pasadas de la telemetría. Para partidas en curso,
  conservar el desenlace anterior hasta que terminen y activar D29 en partidas nuevas.
  Validar que una recarga no convierta una partida anterior en una nueva. Conservar
  ajustes, resultados y lotes pendientes. Ensayar con copias locales en Linux e
  IndexedDB y verificar recuperación ante errores antes de distribuir.
- Seguir el [registro de versiones](../playtests/versiones.md). Cada cambio jugable
  incluye su versión, reglas, registro y GDD. Si siguen libres, proponer
  0.16.0, `alignment-14` y `awakening-9` para el primer cambio. Incrementar de nuevo según
  cambien reglas, acciones o contratos. Mantener separados los registros de partidas
  heredadas. Verificar que las colas de la versión anterior sigan enviándose con su
  contrato original y que declinar la captura deje el juego intacto.
- En la etapa 1, registrar la elección ante la reliquia, el estado de la pista,
  la siguiente decisión de reclutamiento y el destino y plazo de Vale. En la etapa 2,
  incorporar la contención como causa de derrota en sesión, validadores, resultados,
  textos, bots y reportes. Medir círculos y suspensiones desde la etapa 2 y niveles
  de conocimiento desde la 3. Actualizar en el mismo cambio los contratos, adaptadores, ejemplos y
  pruebas del juego, GTC web y Playtest Lab. Confirmar la rama receptora vigente.
  En la revisión local, el contrato 8 está en el checkout `gtc-web-awakening-7`
  de `main` y en `playtest-lab`. El directorio `gtc-web` apunta a otra rama.

### Antes de distribuir

1. Ampliar `Playthrough` y `Measure` para separar derrotas por contención, Awareness
   máxima, plazo o abandono. Repetir 48 semillas por estrategia en Normal. Conservar
   las políticas previas de referencia y ensayar también secreto, sabotaje y carrera
   directa, variando regiones. Revisar Easy y Hard por separado. Registrar el mes
   de cada descubrimiento, el primer círculo activo, cuánto adelanta el sello la
   derrota y cuándo gastar en sabotaje cambia el desenlace.
2. Verificar UI Toolkit con ratón, teclado, toque y escalas de 100 a 200 %. Incluir
   Vale, amenaza y círculo en una misma región, el mapa saturado, el rito detenido,
   el título al continuar y ambos finales. Repetir las 60 combinaciones existentes
   y probar los casos nuevos en Linux y WebGL.
3. Probar con personas sin indicar la solución. Observar cambios de región tras la
   reliquia, identificación de las dos fechas y comprensión del desenlace. Registrar
   duración con pausas frente al objetivo de 15–30 minutos. Si siempre se sabotea o
   nunca se hace, revisar la oportunidad y el costo antes de añadir más acciones.
4. Preparar primero el receptor compatible con contratos anteriores y nuevos. Validar
   lotes sintéticos y una partida completa por desenlace. Antes de una publicación
   autorizada, preparar una ronda GTC independiente y comprobar que se puede volver a
   la versión anterior sin sobrescribir los guardados nuevos ni perder lotes.

### Comandos de verificación desde la raíz del juego

Ejecutarlos durante la implementación. Confirmar las rutas de ambos receptores antes
de validar los contratos. La [guía de Unity](../../unity/README.md) cubre compilación
y pruebas del navegador.

```bash
dotnet test core-tests/Tests
dotnet run --project core-tests/Tools -- measure --seeds=48 --d29
bash core-tests/check-playtest-contract.sh ../../GTC-page/playtest-lab
bash core-tests/check-playtest-contract.sh ../../GTC-page/gtc-web-awakening-7
DISPLAY=:0 unity/shots.sh /tmp/awakening-d29-ui "start --check-ui 1"
grep -F UI_CHECKS_PASSED /tmp/awakening-d29-ui/start*.log
DISPLAY=:0 unity/layout-check.sh /tmp/awakening-d29-layout
```
