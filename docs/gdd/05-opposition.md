# 05 — Oposición, amenazas y oportunidades

**27 de diciembre de 2026 · Demo 0.15.0 · `alignment-13`**

El mundo no es una IA rival independiente, sino un sistema de presión determinista
(`Director.Tick`) que reacciona a lo visible y arriesgado que se vuelve tu culto.

**Prototipo local 0.16.0 · D29.** [De las pistas al sello](02_Game_Design/Contrarritual.md#de-las-pistas-al-sello)
explica cómo una prueba verificada permite a las logias descubrir cómo contener
a Cthulhu. El jugador puede impedir el hallazgo o sabotear los círculos en el mapa.

## El censo y la visita de Vale

Al callar, el jugador cita a Vale en la congregación activa más numerosa en 12 meses.
Entregar los nombres en otra región deja allí evidencia que influye en la presión local.
El traslado por sí mismo no ordena una visita. Una visita con fecha y el riesgo de una
investigación futura son señales distintas.

## Cadencias del Director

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

## Presión regional de amenazas (`Director.ThreatPressure`)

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

## Tipos de amenaza y severidad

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

## Las tres respuestas y el respiro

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

## Oportunidades

Desde el mes 60 llega un presagio al año y dura 8 meses (`Director.Omen`). Los tipos se turnan y se
salta el que el culto no puede usar o pagar; el azar elige la región:

| Oportunidad | Acción | Efecto |
| --- | --- | --- |
| `nightmare` (Pesadilla compartida) | `exploit` (10 Inf) | Entrega un bloque inmediato de Dread |
| `eclipse` (Eclipse sin luz) | `exploit` (10 Inf) | Adelanta varios meses la preparación de un sitio incompleto |
| `celebrity` (Artista célebre) | `convert` (45 Inf) → `reveal_figure` | Secreta: `+1,2` Influence/mes. Al revelarse: hasta 60 reclutas y `+8` meses de sitio (+8 awareness, exposición y backlash) |
| `politician` (Ministro estudioso) | `convert` (45 Inf) → `reveal_figure` | Secreto: `+2` meses de aviso ante amenazas. Al revelarse: mismo efecto que artista y termina el bono secreto |

Su nivel real de uso frente a las amenazas queda como observación activa para la beta pública
([09 — Open problems](09-open-problems.md)).

[Volver al índice](README.md)
