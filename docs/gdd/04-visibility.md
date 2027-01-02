# 04. Visibilidad, exposición y awareness

**27 de diciembre de 2026 · Demo 0.15.0 · `alignment-13`**

**Prototipo local 0.16.0 · D29.** [Lo que sabe el mundo](02_Game_Design/Contrarritual.md#lo-que-sabe-el-mundo)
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

## Exposición regional (`Exposure`)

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

## Awareness mundial (condición de derrota)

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

### Consecuencias

- **Lastre (`Derived.AwarenessDrag`):** `max(0, 1 − awareness / 150)`. Multiplica a la vez los
  ingresos de Influence y el reclutamiento (salvo células públicas con *Open worship*). Crea
  una espiral palpable mucho antes de llegar a 100.
- **Derrota (`world_awareness`):** al alcanzar `100`, la partida termina inmediatamente ese mes.

## Herramientas para gestionar y bajar la awareness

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

## Culto público (`reveal` / `hide`)

Hacerse público duplica el reclutamiento automático (`×2,5` con *Open worship*), pero suma
exposición, impone un piso de evidencia, aplica `backlash` temporal y convierte futuras
amenazas en redadas (`raid`, con más bajas). `hide` termina el culto público pero deja la
exposición ya generada para que decaiga sola. Durante *The Great Procession*, ninguna célula
pública puede volver a la clandestinidad.

[Volver al índice](README.md)
