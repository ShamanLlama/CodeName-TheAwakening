# Los tres Old Gods (Dioses Antiguos)

**27 de diciembre de 2026 · Prototipo local 0.15.0 · `alignment-13`**

Cthulhu es el único dios jugable. La [base técnica](../08_Programacion_y_Technical_Design/Base_tecnica.md)
describe cómo registrar otro dios y qué sistemas comparten. Nyarlathotep y Shub-Niggurath
siguen en diseño de alto nivel.

## Premisa compartida (D04)

Juegas como el Old God: decides qué hacer con tus cultistas, cuándo manifestarte ante los
mortales y a quién controlar entre 1908 y 1926. Los tres dioses comparten el mismo motor
determinista en Unity (`Core/Rules`), el mapa mundial de 8 regiones, el marco de archivo
nocturno y la duración objetivo de 15 a 30 minutos, pero cambian cómo expandes la red, qué
tensiones manejas y cómo alcanzas el despertar.

Cada dios define su condición de victoria. Solo Cthulhu exige tres sitios, la alineación
y el rito final. Las condiciones concretas de los otros dos dioses siguen abiertas.

## Comparativa de alto nivel

| # | Old God | Estado | Fantasía y estilo de juego (alto nivel) | Qué aporta a la rejugabilidad |
| --- | --- | --- | --- | --- |
| 1 | **Cthulhu** (*The Dreamer Beneath R'lyeh*) | Implementado | Culto mundial clandestino o público que gestiona `Influence`, `Dread`, `Madness` regional y 3 sitios rituales hasta la alineación de 1924–1926. | Experiencia completa con 3 ramas de talentos (*Congregation*, *Hidden hand*, *Harbinger*) y 3 remates distintos (*The Great Procession*, *The world forgets*, *Dreams of R'lyeh*). |
| 2 | **Nyarlathotep** (*The Crawling Chaos*) | Futura feature (alto nivel) | Infiltración, engaño y control institucional: corrompe figuras públicas, prensa y gobiernos, y aprovecha la resistencia institucional a su favor para convertir la atención en caos controlado. | Cambia la lectura del mapa: las regiones escépticas e institucionales (como Europa o Norteamérica), hoy hostiles para Cthulhu, pasan a ser su terreno fuerte. |
| 3 | **Shub-Niggurath** (*The Black Goat of the Woods*) | Futura feature (alto nivel) | Crecimiento orgánico y fertilidad oscura: expansión acelerada hacia regiones vecinas, oleadas de seguidores y sacrificios masivos frente a una contención física constante. | Invierte la tensión del juego: prioriza volumen territorial y empuje orgánico sobre el sigilo tradicional. |

## Alcance y principio de producción

- **Hoy** · Cthulhu es el juego completo que valida el loop, el árbol
  de talentos, la economía y el ritmo con jugadores reales.
- **Con financiamiento (Unity Fellowship, 12 meses desde marzo 2027):** Nyarlathotep y
  Shub-Niggurath se construyen sobre la misma arquitectura `Core/Rules` (cada uno con su
  propia identidad, árbol de talentos, giro mecánico y eventos/epílogos), manteniendo acotado
  el costo técnico y artístico.

[Volver al índice](../README.md)
