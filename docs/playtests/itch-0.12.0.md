# The Awakening 0.12.0 · Preparación para itch.io

**Archivo del 24 de diciembre de 2026 · Sin publicar.** La [0.15.0](itch-page.md) sustituyó directamente a la 0.11.0. Los pasos y textos siguientes se conservan como referencia histórica. La [ronda de 0.12.0](https://www.gametimecontinuum.gg/playtests/review/projects/6480c996-eeae-4c0f-be57-a7fecf5734fe/rounds/8ad54a8b-d6b1-403c-843c-815480edbd35/) está en borrador y en pausa, sin fecha de cierre. Usa el receptor de GTC en producción. No requiere Playtest Lab Cloud.

## El día de publicación

1. Confirmar que se distribuye la versión de [La agenda del Dios](versiones.md#0120--la-agenda-del-dios). El ZIP se compiló sobre `b82aeba` con cambios locales. Registrar el commit del juego. Si se modifica el juego después de esta exportación, volver a compilar y comprobar el paquete antes de distribuirlo.
2. Desde `unity/Build/`, ejecutar `sha256sum -c the-awakening-0.12.0-pilot.zip.sha256`. Subir a itch.io **solo** `the-awakening-0.12.0-pilot.zip` como HTML jugable en el navegador. Mantenerlo oculto hasta abrir la ronda. Conservar la 0.11.0 como respaldo.
3. En [la administración de la ronda](https://www.gametimecontinuum.gg/admin/playtests/playtestround/8ad54a8b-d6b1-403c-843c-815480edbd35/change/), fijar el cierre dentro de los 30 días posteriores a la apertura, desmarcar **recepción pausada** y guardar. En [la lista de rondas](https://www.gametimecontinuum.gg/admin/playtests/playtestround/?q=0.12.0), seleccionar solo **0.12.0 demo público · La agenda del Dios** y ejecutar **Abrir rondas seleccionadas**. Comprobar que acepta envíos. La apertura fija el cierre y la pregunta. Dejar intactas la ronda de 0.11.0 y la de QA.
4. Actualizar la [descripción de itch.io](itch-page.md) con los bloques de abajo, activar el ZIP nuevo y ocultar el anterior. Desde **Run game**, confirmar la versión y el origen del iframe. Probar sin compartir en un perfil limpio. Verificar el recibo de la primera partida con consentimiento en la [ronda de GTC](https://www.gametimecontinuum.gg/playtests/review/projects/6480c996-eeae-4c0f-be57-a7fecf5734fe/rounds/8ad54a8b-d6b1-403c-843c-815480edbd35/). Si falla la recepción, pausar la ronda y revisar el origen antes de invitar a más personas.
5. Registrar fecha, upload y cierre en [el registro de versiones](versiones.md) y en la página de itch.io. Para la primera revisión, comparar las opciones ofrecidas, las pagables y la elección de 6 a 8 personas, por dificultad. Excluir la ronda técnica.

## Texto en inglés para la página

Sustituir el encabezado, la novedad de 0.11.0 y el párrafo sobre amenazas. Mantener las instrucciones de juego y reemplazar los apartados de compatibilidad, participación y comentarios por estos textos.

### Free browser demo · v0.12.0 · 15–30 minutes

**New in 0.12.0** · A patron offers a steady income. A captain offers passage to another continent. You can take one offer or walk away from both. Watch the dispatches for a warning before each story event and check what each choice will cost. On Easy and Normal, you now have more time to respond to threats.

**Save compatibility** · Start a new run for this update. You keep your settings, but unfinished runs from older versions cannot continue.

**Optional playtest participation** · When you first press **Begin**, you can join the playtest or choose **Play without sharing**. Both options start the game. If you join, GTC Playtest Lab receives your difficulty, world seed, choices, resource use, threats, talents, progress and session times. For each story event, it also records the region, your Influence, the options shown and which ones you could afford. GTC uses a random ID for this round and collects no name or email. Detailed records are kept for six months. Keep personal details out of your seed and comments. You can change your choice on this device under **Menu → GTC Playtest Lab**. If you play without sharing, the game sends no playtest data.

**Feedback** · What did you decide when the patron and the captain made their offers? What mattered most in that decision? You can leave a comment below or, if you joined the playtest, at the end of your run.

## Verificación de la exportación

- Unity 6000.3.25f1, WebGL con gzip, seis archivos. SHA-256 del ZIP `8becb76201bcc3fc95f5732d7b380c99bcfb0674df705ddd2b81f8ef583734d6`.
- La carpeta local `unity/Build/0.12.0-local/` conserva el proyecto fuente y la configuración de exportación por separado. El SHA-256 del TAR sin comprimir es `cd0c3fffc7200802ac699c64123017b45717f11fb91c891e83ab76f26d878e9f`. La configuración del proyecto de desarrollo sigue desactivada.
- Build GTC `dd3c0da3-84b8-4bd4-9b07-b52efe378d29`, `awakening-8`, `alignment-10`. El lote real del ZIP pasó ambos validadores. Con esos mismos identificadores en una base temporal, GTC devolvió 503 en pausa, 201 al abrir y 200 al reintentar, con un único recibo.
- En Chromium local con origen simulado `https://html-classic.itch.zone`, el juego inició sin envíos al rechazar y generó tres eventos iniciales al aceptar. Se comprobó el diálogo a 1100×680 y 844×390. En producción la ronda pública respondió 503 en pausa y quedó sin partidas. La prueba de aceptación en producción usó exclusivamente una ronda técnica separada.
- La prueba dentro del iframe publicado de la 0.12.0 queda pendiente hasta subir el ZIP.
