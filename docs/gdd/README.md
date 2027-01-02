# The Awakening of Cthulhu — GDD

**Versión documental 0.8 · 2027-01-01 · Demo 0.15.1 · Unity 6.3 LTS · `alignment-13`**

Este es el GDD de trabajo del juego de **Lucid Labworks Studio**. Adapta las plantillas de
Game Time Continuum y separa con claridad **lo ya implementado** de **lo planeado para el futuro**.
Los objetivos confirmados son partidas de **15–30 minutos** (incluyendo pausa y planificación),
una mezcla de **estrategia, narrativa y horror** con registro lovecraftiano de 1908–1926, y una
filosofía de diseño centrada en que el jugador tenga opciones reales y se sienta inteligente al
resolver el juego (D25).

La [demo de itch.io](../playtests/itch-page.md) usa **0.15.1** (`alignment-13`) con participación opcional en GTC.
En este índice, «implementado» se refiere a esa versión salvo que se indique otra. Los planes de producción
de D26 se conservan con su contexto.

**[D29 · El contrarritual y la progresión de la humanidad](02_Game_Design/Contrarritual.md)** se puede probar localmente en 0.16.0 (`alignment-14`).
Separa la visibilidad del culto de lo que las logias han demostrado. Describe la reliquia
del primer altar, la carrera por el sello y las decisiones que aún deben probarse.

**[Seis propuestas de diseño](02_Game_Design/Propuestas_de_diseno.md)** reúne los seis informes
independientes, sus fuentes, las 18 prioridades, la comparación y el ejemplo de apertura.
[Quién paga el costo](02_Game_Design/Experiencia_y_loops.md#quién-paga-el-costo) describe
la decisión D28 y los tres cambios que se llevaron al prototipo.

El documento se trabaja en español. Los términos visibles de la interfaz y los identificadores
del código se conservan en inglés cuando ayudan a localizar una regla. Las reglas ejecutables
viven en `unity/Assets/Awakening/Core/Rules/`. La versión Godot (0.2.0–0.4.0) queda como
referencia en la rama `godot`, y el prototipo React/TypeScript de `src/` es solo antecedente
histórico.

## Por dónde empezar

Si quieres leer todo el GDD de corrido en un solo documento, abre
[docs/GDD_consolidado.md](../GDD_consolidado.md). Para trabajar por área, empieza por
[Resumen y visión](01_Informacion_General/Resumen_y_vision.md),
[Experiencia y loops](02_Game_Design/Experiencia_y_loops.md),
[Old Gods](02_Game_Design/Old_Gods.md) y
[Decisiones pendientes](00_Indice_y_Control/Decisiones_pendientes.md).
Para consultar o modificar una regla vigente, ve a su capítulo técnico (`01`–`07`).

| Área adaptada de GTC | Documento de trabajo | Contenido y estado |
| --- | --- | --- |
| 00 — Índice y control | [Control y origen](00_Indice_y_Control/Control_y_origen.md) · [Decisiones](00_Indice_y_Control/Decisiones_pendientes.md) · [Glosario](00_Indice_y_Control/Glosario.md) | Convenciones, decisiones D01–D29 y términos vigentes |
| 01 — Información general | [Resumen y visión](01_Informacion_General/Resumen_y_vision.md) | Concepto, beta pública, objetivos y caminos de entrega |
| 02 — Prototipo local | [El contrarritual](02_Game_Design/Contrarritual.md) | D29. Conocimiento sobrenatural, sabotaje mutuo y posible victoria de la humanidad |
| 02 — Propuestas | [Seis direcciones de diseño](02_Game_Design/Propuestas_de_diseno.md) | Alternativas, decisiones del prototipo y prueba pendiente |
| 02 — Game Design | [Experiencia y loops](02_Game_Design/Experiencia_y_loops.md) · [Old Gods](02_Game_Design/Old_Gods.md) | Pilares, loops, árbol de talentos, filosofía de balance y visión de los 3 Old Gods (Cthulhu implementado; Nyarlathotep y Shub-Niggurath futuros) |
| 03 — Mapa estratégico y ritmo | [Mapa y ritmo](03_Mapa_Estrategico/Mapa_y_ritmo.md) | Regiones, adyacencias, fases y objetivo de 15–30 min |
| 04 — Narrativa | [Mundo y narrativa sistémica](04_Narrativa/Mundo_y_narrativa.md) | Agenda, censo, crónica y objetivos narrativos (D13, D27 y D28) |
| 05 — Arte | [Dirección visual](05_Arte/Direccion_visual.md) | Prototipo procedural temporal y plan de contratación de artistas (D06) |
| 06 — Audio | [Dirección de audio](06_Audio/Direccion_de_audio.md) | Efectos procedurales, música adaptativa local y plan de audio |
| 07 — UI/UX | [Interfaz y accesibilidad](07_UI_UX/Interfaz_y_accesibilidad.md) | Controles de 0.15.0, comparación territorial, confirmación y soporte táctil |
| 08 — Programación y Technical Design | [Base técnica](08_Programacion_y_Technical_Design/Base_tecnica.md) | Motor Unity 6.3 LTS, arquitectura Core/Platform/UI, guardado y pruebas |
| 09 — Producción | [Alcance y validación](09_Produccion/Alcance_y_validacion.md) | Inventario actual, beta abierta, Camino 1 vs. Camino 2 (Unity Grant) y riesgos |
| 10 — Público y negocio | [Público y distribución](10_Marketing_y_Negocio/Publico_y_distribucion.md) · [Estudio de mercado](../negocio/2026-12-23-estudio-de-mercado.md) | Demo público en itch.io, ruta a Steam, registros, eventos y análisis de competidores |

## Referencia de reglas y cambios

La demo **0.15.0** (`alignment-13`) mantiene el calendario
del [rito](06-ritual-sites.md). Permite [comparar sacrificios y elegir quién paga el censo](02_Game_Design/Experiencia_y_loops.md#quién-paga-el-costo).
El [flujo de confirmación](07_UI_UX/Interfaz_y_accesibilidad.md#comparar-antes-de-confirmar) incluye mapa, teclado y pantalla táctil. Los capítulos de [oposición](05-opposition.md)
y [ritmo de partida](03_Mapa_Estrategico/Mapa_y_ritmo.md) detallan la nueva frecuencia de
amenazas durante la preparación en Normal. El historial detallado de cada iteración de balance y
sus mediciones de bot sigue en [Experiencia y loops](02_Game_Design/Experiencia_y_loops.md),
[08 — Design rationale](08-rationale.md) y [versiones.md](../playtests/versiones.md).

| Documento | Pregunta que resuelve |
| --- | --- |
| [01 — Overview](01-overview.md) | Premisa, fases, ciclo mensual, determinismo y condiciones de victoria/derrota |
| [02 — Economy](02-economy.md) | Influence, Dread, seguidores, costes, mantenimiento y vista previa |
| [03 — Population](03-population.md) | Creencias, reclutamiento, Mysticism, Madness y conservación de población |
| [04 — Visibility and awareness](04-visibility.md) | Exposición regional, awareness mundial, culto público y frenos (`conceal`, `bury`, talentos) |
| [05 — Opposition](05-opposition.md) | Presión de amenazas, respuestas (`counter`, `scatter`, `silence`), respiro y oportunidades |
| [06 — Ritual sites](06-ritual-sites.md) | Apoyo, preparación, restauración, aceleración, remates y previsión del rito final |
| [07 — Balance values](07-balance.md) | Política de fuente única y mediciones hasta `alignment-10` |
| [08 — Design rationale](08-rationale.md) | Motivos históricos de los cambios de reglas y evidencia registrada |
| [09 — Open problems](09-open-problems.md) | Prueba de D28, preguntas abiertas y mejoras diferidas |

Los valores ejecutables viven en `Core/Rules/`. La [base técnica](08_Programacion_y_Technical_Design/Base_tecnica.md) explica qué define cada dios. Las fotografías fechadas del
GDD no los reemplazan.

## Plan de implementación

El [plan de D29 para Unity](../unity/plan-contrarritual.md) empieza por la reliquia y las
pistas de Vale. Luego se prueba la carrera por el sello y se conecta con las investigaciones.

## Historia y evidencia

Los diseños [MVP](../archive/GDD_mvp_proposal.md) y
[legacy](../archive/GDD_legacy_prototype.md) son antecedentes archivados. El
[plan de implementación original](../implementation-plan.md), el
[registro de implementación](../implementation-checklist.md) y los
[playtests](../playtests/) aportan contexto y evidencia fechada. Algunas pruebas anteriores
corresponden a calendarios y economías previas: sus resultados no demuestran el balance de
la versión actual.
