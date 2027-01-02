# 09 — Problemas abiertos e ítems diferidos

**27 de diciembre de 2026 · Demo 0.15.0 · `alignment-13`**

## Prueba pendiente de D29

[Pruebas del contrarritual](02_Game_Design/Contrarritual.md#qué-comprobar-en-el-prototipo). Evaluar si el primer
altar cambia dónde se recluta, si se puede evitar el descubrimiento y si se entiende qué
bando terminará primero. Mantener la derrota a 100 de Awareness en esta prueba.

## Prueba pendiente de D28

En Normal, presentar dos situaciones con África como mayor célula y Oceanía con altar financiado.
Alternar 110 y 120 fieles en Oceanía. Antes de confirmar, pedir que el jugador señale qué altar
seguirá activo, dónde quedará la evidencia y qué tasa de ingreso espera tras un sacrificio.
Después, comprobar si recuerda quién presentó la lista sin consultar la crónica.

La [prueba propuesta para seis a ocho personas](02_Game_Design/Propuestas_de_diseno.md#prueba-con-jugadores)
compara 0.14.1 y 0.15.0. Revisar el traslado si una región paga siempre, incluso cuando hacerlo
interrumpe un altar imprescindible. Las propuestas de facciones, rasgos y sueños inciertos
quedan abiertas y se pueden evaluar por separado.

## Ritmo e investigaciones desde 0.11.0

En Normal, observar si el jugador puede completar un plan de expansión entre avisos.
Distinguir las interrupciones por tiradas aleatorias de las que provocan Vale o las acciones
del propio jugador. Revisar si la vuelta a 4 meses desde la alineación se entiende a tiempo.

Comprobar si el jugador entiende a tiempo cómo formar la protección de 48 meses y si puede
anticipar la próxima visita de Vale. Observar si sacrifica una cuarta célula durante el rito,
si detecta cuándo perdería el tercer altar y si cambia su expansión según la región de inicio.
La estrategia de la Mano Oculta sigue ganando con frecuencia en la ruta fija del bot. Falta
medir otras rutas y decisiones humanas.

## 1. Preguntas para las sesiones con jugadores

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

## 2. Futuras features y mejoras (backlog de diseño)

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

## 3. Problemas históricos ya resueltos o superados (referencia)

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

[Volver al índice](README.md)
