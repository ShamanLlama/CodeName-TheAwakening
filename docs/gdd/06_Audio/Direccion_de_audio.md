# Dirección de audio

**Versión:** 0.5 · **Fecha:** 2026-12-30 · **Estado:** SFX y música adaptativa procedurales implementados (0.11.2); banda sonora y diseño sonoro contratados en Camino 2 (D06, D26).

## Base temporal actual

El juego sintetiza efectos de sonido al iniciar en
[Sfx.cs](../../../unity/Assets/Awakening/UI/Audio/Sfx.cs): clic, acción, rechazo, amenaza,
presagio, sitio y final, sobre cuatro reproductores simultáneos. El menú permite silenciar y
ajustar volumen, y controla también la música. No hay voces.

Desde 0.15.1 (local), clic, pestaña, sello y rechazo suman un golpe de papel, madera o latón, y
un toque grave avisa una vez cuando el rito final se detiene. Falta escuchar la mezcla.

Desde 0.11.2, [Music.cs](../../../unity/Assets/Awakening/UI/Audio/Music.cs) sintetiza también
una música adaptativa de nueve capas, sin archivos de audio. Sus entradas son el mes,
Awareness, la Madness regional más alta y la amenaza pendiente más próxima:

| Capa | Responde a |
| --- | --- |
| Mar | Siempre presente; se retira al subir la tensión |
| Bordón | Awareness lo aclara; Madness sobre 50 suma un tritono |
| Armonio (re frigio) | El acorde cambia cada 9 s en el inicio, 7 s en calma, 5 s en tensión y 4 s en la alineación; Madness lo desafina |
| Caja de música | Solo en calma; calla en la alineación |
| Péndulo | Medio mes por golpe mientras corre el reloj; más fuerte al acercarse 1924 |
| Campana | Cada enero; cada seis meses en la alineación y el rito |
| Susurros | Madness desde 35 |
| Ascenso (tono de Shepard) | Alineación y rito |
| Alertas | Latido durante la gracia de una amenaza y golpe si vence sin respuesta |

Amenaza, presagio, sitio listo y final bajan la música unos 10 dB (punto 1 de abajo). Es
la base del Camino 1 y un brief audible para el ingeniero de audio del Camino 2. No
reemplaza la banda sonora contratada.

## Plan de audio final (D06 y D26 — futuro)

- **En Camino 2 (Unity Fellowship de 50.000 USD):** contratar **1 ingeniero de audio**
  (equipo en Ecuador: **$3.000 USD · 2 meses**) para banda sonora y efectos de sonido con
  paquete acotado de entregas:
  - **Banda sonora original (3–4 pistas adaptativas en bucle):** menú/inicio, preparación,
    tensión alta (`Awareness`/`Madness`) y alineación/rito final, acorde al tono lovecraftiano
    de 1908–1926 y pensada para no fatigar en sesiones de 15–30 minutos.
  - **Banco de SFX y capas ambientales (25–35 efectos con feedback progresivo de horror):**
    archivo/papel, sellos del árbol de talentos, amenazas, sacrificios, susurros/ambiente de
    `Madness` y `Awareness` crecientes, eventos escritos y desenlaces de los 3 Old Gods.
- **En Camino 1 (sin grant):** conservar y afinar el sistema ligero actual para no bloquear
  el cierre de la versión base de Cthulhu.

## Función sonora y comprobación

1. **Jerarquía de lectura:** advertencias de plazo o amenaza > hitos de fase (alineación,
   rito detenido/completado, sello de talento) > confirmaciones de acción > ambiente/música.
2. **Sin dependencia exclusiva del audio:** toda señal crítica debe seguir siendo legible en
   texto y gráficos con el juego silenciado.
3. **Pruebas futuras:** verificar varias amenazas simultáneas, repetición de acciones y
   transición al rito para evitar fatiga auditiva o pérdida de alertas.

[Volver al índice](../README.md)
