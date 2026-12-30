# Plan: menú principal (maqueta v2) en Unity

Fecha: 2026-12-29. Fuente de verdad visual: `maqueta/v2/`. Ante una duda de medidas, colores o tiempos, manda el código de la maqueta.

## 1. Resultado

La app abre en una escena nueva, `MainMenu`. Desde ahí se elige planeta, se ve la nave en 3D, se compran mejoras y START arranca la partida real. Al terminar, morir o pausar se puede volver al menú.

Cada fase termina en algo que se puede jugar y revisar. Las fases 1 a 5 dan el menú completo; la 6 hace que los minerales y las mejoras tengan efecto en la partida.

## 2. Decisiones

El plan usa la columna "Por defecto" salvo que el usuario diga otra cosa. Confirmado el 2026-12-29: la nave holograma queda toda celeste y el fondo es el hangar actual.

**Estado (2026-12-29):** fases 0 y 1 cerradas, probadas en el Editor y en un Android (Galaxy A12). La prueba en iPhone queda para la fase 7. Fase 2 hecha y probada en el Editor. Fase 3 (HUB de misión) hecha y comparada con la maqueta en el Editor. El usuario probó las fases 2 y 3 en el teléfono. Fase 4 (HUB 3: START, salida, íconos con destello, ranking y misión temporal) hecha y probada en el Editor; falta probarla en el teléfono y comparar capturas en 1170×2532 y 1536×2048. El ranking ya guarda las mejores partidas (punto 5 de la fase 6). Fase 5 (HUB 2: nave holograma, carrusel, compra y minerales) hecha y probada en el Editor; falta probarla en el teléfono. Fase 6 (minerales al completar el nivel, ×2 de la misión temporal, efecto de las siete mejoras y fila de vidas variable) hecha y probada en el Editor; falta probarla en el teléfono. Tocar el saldo sigue sumando 500 en el Editor y en builds de desarrollo.

**Fase 7 (en curso):** Profiler hecho en el Editor (2026-12-29): menú quieto y con los pop-ups de ajustes y ranking sin allocations por cuadro (solo `DeformationManager`, que aparece con el Profiler activo); el de misión temporal aloca un string por texto del reloj una vez por segundo, atribuido a que TMP lo arma en el Editor (sin confirmar en el teléfono). `CLAUDE.md` y README actualizados. Falta la prueba en teléfonos reales: Android (60 fps, memoria, notch, botón atrás, segundo plano) e iPhone (requiere una Mac).

| # | Tema | Por defecto | Motivo |
|---|---|---|---|
| 1 | 4º planeta (NERIS) | Se ve bloqueado con "PRÓXIMAMENTE" y no cuenta en el total (`n/3`) | Solo existen `Level_01..03` |
| 2 | Vueltas a los niveles (`Cycle`) | Cada vuelta es un sistema: al completar los 3 planetas se pasa a "SISTEMA 2", con los mismos planetas más difíciles | Conserva lo que ya hace el juego y le da sentido al título del HUB 1 |
| 3 | Naves sin modelo | `Nave1` es la FRAGATA. INTERCEPTOR y ACORAZADO muestran su proyector encendido sin nave, con "EN CONSTRUCCIÓN", y no se pueden elegir | Hay un solo modelo; la Fragata es la equilibrada, igual al balance actual |
| 4 | Minerales | Se ganan al completar un nivel: 60 + 5 por enemigo + 1 por cometa chico. Morir no da nada | Hoy no existen en el juego. Mejorar la Fragata al máximo cuesta 8520 con los precios de la maqueta: a unos 150 por nivel, 57 niveles. Se ajusta jugando |
| 5 | Ranking | Tus 5 mejores partidas, guardadas en el teléfono. Play Games / Game Center queda para después, con el mismo panel | No publicar jugadores inventados |
| 6 | "513 ★" de la misión temporal | No se muestra. Queda el ×2 de minerales | La estrella no tiene uso definido |
| 7 | Joystick inicial | FIJO | Es el modo actual de `Game`; la maqueta arranca en FLOTANTE |
| 8 | Animación de carga | Siempre que se entra al menú, como en la maqueta. Se puede tocar cada HUB apenas se abre | Queda en un solo lugar cambiarla a "solo al abrir la app" |

## 3. Ya verificado (2026-12-29)

- **Nave 3D dentro de la UI:** `Nave1_Menu` renderizada a una `RenderTexture` con el 2D Renderer sale con fondo transparente y MSAA ×4 (con `allowHDR = false` en esa cámara y ARGB32). No hace falta cambiar de renderer.
- **Nave como holograma (hecho, pedido del usuario):** la nave del HUB 2 se ve proyectada en 3D. Blender genera la nave holograma, el proyector y el fondo de hangar (`naves 3d/scripts/holograma.py`, sin tocar `nave1.blend`); en Unity ya están los prefabs `Nave1_Holograma` y `Proyector`, sus shaders y `UIPremultiplicado`. Video: `naves 3d/renders/holograma_unity.mp4`.
- **Encuadre:** sirve la cámara de la maqueta (FOV 24, posición (0, 4.3, -7.2)), mirando un poco más arriba, a (0, 0.72, 0), porque la nave flota. El modelo ya viene con trompa a +Z, arriba +Y y apoyado en y = 0; mide 14.7 de largo, así que va a escala 0.23.
- **iPad 3:4:** la v2 entra sin superposiciones (en v1 no entraba), gracias a los `fit`.
- **Fuente:** al atlas de Chakra Petch le faltan `×` y `›`, que sí están en el TTF. `★` no está en la fuente.
- **Volver a cargar `Game`:** los eventos estáticos se desuscriben al desactivarse y `GameManager` restaura `timeScale` al destruirse. No hay que limpiar nada a mano, pero hoy la escena nunca se recarga: se prueba en la fase 1.

## 4. Arquitectura

### Escenas

- `MainMenu.unity` (índice 0) y `Game.unity` (índice 1). `Game` se sigue pudiendo abrir y jugar sola desde el Editor.
- El menú precarga `Game` con `LoadSceneAsync` y `allowSceneActivation = false` durante la animación de salida (2.2 s); la activa con la pantalla en negro.

### Datos (`Scripts/Core`)

- `PlayerProgress`: progreso guardado como JSON en una clave de PlayerPrefs, con versión. Contiene vuelta, planetas completados en la vuelta, planeta y nave elegidos, minerales, niveles de mejoras por nave, mejores partidas y última ventana de misión temporal cobrada. Migra las claves actuales `NavesShooter.LevelIndex` y `NavesShooter.LevelCycle`.
- `GameSettings`: vibración y modo de joystick, en otra clave: borrar el progreso los conserva.
- `PlanetDefinition` (ScriptableObject): nombre, `LevelDefinition` (vacío = próximamente), órbita, ángulo, tamaño.
- `ShipDefinition`: nombre, rol, prefab de menú (vacío = en construcción), valores base y topes por mejora.
- `UpgradeDefinition`: nombre, ícono, precio, planetas necesarios, texto y efecto por nivel.
- `MenuCatalog`: un solo asset con las tres listas, asignado en las dos escenas.

Los planetas necesarios para una mejora se cuentan en total (`vuelta × 3 + completados`): si se contaran por vuelta, al pasar al SISTEMA 2 se volverían a bloquear.

### Interfaz (`Scripts/UI/Menu`, namespace `NavesShooter.UI.Menu`)

- uGUI, como el resto del juego. Canvas Overlay 1080×1920 con match 0 y `SafeAreaFitter`; las franjas son 40 / 35 / 25% del área segura.
- Un Canvas anidado (con su `GraphicRaycaster`) por HUB, por START, por la vista de nave y por pop-up, para que lo que se anima no reconstruya el resto.
- Animaciones sin librería: cada componente calcula su estado a partir del tiempo sin escalar, igual que los `@keyframes`. Los tiempos se copian de `css/ui.css`, `js/app.js` y `js/launch.js`.

### De la maqueta a Unity

| Maqueta | Unity |
|---|---|
| `data-rt` | RectTransform. Se exporta a JSON y se crea por API del Editor, sin transcribir a mano |
| `fit` | Componente `FitToParent`: lado = min(tamaño, f × alto del padre) |
| Marcos de pop-up, tarjetas, barras y adornos (polígonos rectos) | `HoloPolygonGraphic`: malla por código con relleno en degradé, trazo y halo. Usa los mismos puntos del SVG |
| Íconos, anillos de START, halos y mira de selección (curvas) | PNG exportados de la maqueta, en un Sprite Atlas |
| Grilla del HUB 1 | Shader de UI con la textura de 3×3 celdas repetida y la onda de aparición |
| Órbitas, pulso, ruta y anillo de 60 marcas | Graphics por código |
| Planetas de partículas | Shader de UI: esfera calculada por píxel + textura de puntos que gira. Dibujar los ~2900 puntos en CPU por cuadro sería caro |
| Naves con three.js | Cámara propia, layer nueva `MenuShip` y `RawImage` con alfa premultiplicado (los brillos aditivos no se pierden sobre transparente) |
| Bordes difuminados del carrusel | `RectMask2D` con Softness |
| Pop-up que se abre desde el centro | `RectMask2D` que crece + dos líneas |
| Destello de los tres íconos | Shader de UI con una ventana angular sobre el contorno |
| `letter-spacing: .05em` | `characterSpacing = 5` en TMP |
| `tabular-nums` del reloj | `<mspace>` en TMP |

**Transparencias:** el proyecto mezcla la UI en espacio lineal y el navegador no. Un alfa claro sobre fondo oscuro se convierte con α^2.2; uno oscuro sobre fondo claro (el velo de los pop-ups), con 1 − (1 − α)^2.2. Es la causa más probable de que algo "no se vea igual".

## 5. Fases

### Fase 0 · Preparación

1. Guardar `Game.unity`: el Editor la tiene con cambios sin guardar. Conviene que el usuario commitee antes de empezar.
2. Regenerar el atlas de la fuente sumando `×` y `›`, conservando el asset y su material.
3. Script de exportación en `maqueta/v2/exportar/` (fuera de `Assets`): genera los PNG al doble de su tamaño y el JSON de layout.
4. Importar los PNG en `Assets/Sprites/Menu/` (ASTC 4x4) y los fondos desde los PNG originales de `referencia/` (1440×3200, tamaño máximo 4096, ASTC 6x6: unos 2 MB cada uno en memoria).

**Listo cuando:** los sprites se ven bien en Unity y los textos con `×` y `›` no muestran cuadrados.

### Fase 1 · Datos y ciclo menú ↔ partida

1. `PlayerProgress`, `GameSettings`, los ScriptableObjects y sus assets.
2. `LevelManager`: arranca en el planeta elegido y guarda con `PlayerProgress`. Cambio importante: hoy guarda siempre "el siguiente nivel" (`LevelManager.cs:85`), así que repetir un planeta ya completado haría retroceder el progreso. Pasa a guardar el máximo alcanzado.
3. `MainMenu.unity` con un START provisorio, y Build Settings.
4. Botones en `Game`: MENÚ en pausa y en game over; BASE y SIGUIENTE en el resumen, que hoy avanza tocando en cualquier lado. En pausa y game over, tocar fuera del botón sigue funcionando como ahora.
5. Fundido desde negro al entrar a `Game`.
6. `Haptics` y `FloatingJoystick` leen `GameSettings`.
7. `GameBootstrap` también en el menú, pero dejando que la pantalla se apague sola.

**Listo cuando:** se puede hacer menú → partida → menú varias veces por los tres caminos, sin errores en consola, sin `timeScale` trabado, sin contactos viejos en el radar, y repetir KORVA no borra el progreso.

### Fase 2 · Estructura visual y pop-ups

1. `HoloPolygonGraphic`, `FitToParent`, `HubPanel` (abrir, barrido, parpadeo, cerrar) y `MenuIntro` (cascada y cambio de fondo).
2. Fondos con `AspectRatioFitter` (Envelope Parent).
3. `HoloPopup`: apertura, cierre, tocar afuera y botón atrás de Android (tecla Escape del Input System), uno a la vez.
4. Panel de ajustes completo, con la confirmación de borrar progreso.

**Listo cuando:** los tres HUB vacíos cargan y cierran igual que en la maqueta, y Ajustes funciona y persiste.

### Fase 3 · HUB 1, misión

1. Grilla, estrella, órbitas (llena, punteada o elegida) y pulso.
2. `PlanetButton`: bloqueado, disponible, completado, elegido y próximamente; toque con margen, sacudida y aviso "COMPLETÁ X PRIMERO".
3. Entrada escalonada de grilla, órbitas y planetas.

**Listo cuando:** los cuatro estados de prueba de la maqueta se ven igual en Unity y la elección llega a la partida.

### Fase 4 · HUB 3, inicio rápido

1. START: tres anillos y núcleo, con la misión elegida.
2. Secuencia de salida: aceleran los aros, cierran los HUB, negro, carga de `Game`.
3. Ajustes, ranking y misión temporal, con sus destellos.
4. Pop-up de misión temporal (ventanas de 4 h en UTC) y de ranking con las mejores partidas.

**Listo cuando:** START → partida se ve sin saltos ni congelamiento visible, y el reloj no hace bailar los números.

### Fase 5 · HUB 2, base

1. `ShipStage`: instancia los prefabs `Proyector` y `Nave1_Holograma` (ya hechos), con cámara y `RenderTexture` ajustada al tamaño real en píxeles, sobre `Base_Fondo`. La cámara se apaga con un pop-up abierto.
2. Deslizar o tocar un costado para cambiar de nave, giro solo, materialización (`_Reveal`, en lugar del aterrizaje de la maqueta), atenuación de las de los costados (`_Dim`) y destello al comprar (`_Flash`).
3. Carrusel: `ScrollRect` + ajuste a la tarjeta más cercana, y tarjetas en sus cinco estados.
4. Pop-up de compra, saldo, barras y contador de mejoras.

**Listo cuando:** comprar descuenta, persiste, actualiza tarjeta, barras y saldo, y un doble toque no compra dos veces.

### Fase 6 · Economía dentro de la partida

1. Ganancia de minerales al completar el nivel (sección nueva en `GameConfig`), con el ×2 de la misión temporal una sola vez por ventana. Se muestra en el resumen.
2. `ShipStats`: valores finales = `GameConfig` / `AmmoConfig` × nave y mejoras, calculados al leer. Nunca se escribe en esos assets.
3. Conectar los siete efectos: velocidad (`ShipController`), cadencia (`ShipWeapon`), munición máxima y recarga (`Ammo`), vida y protección tras golpe (`ShipLife`), alcance del imán (`AmmoPickup`).
4. HUD: hoy tiene 3 corazones fijos y BLINDAJE llega a 6 en la Fragata (8 en el Acorazado). Hay que rehacer esa fila.
5. Guardar las mejores partidas. (Hecho en la fase 4: `PlayerProgress.RecordRun`, desde `ScoreCounter` al morir o al acoplarse.)

**Listo cuando:** cada mejora se nota y se puede medir en partida, y con todo en nivel 0 la Fragata juega exactamente como hoy.

### Fase 7 · Cierre

1. Prueba en un Android y un iPhone reales: 60 fps en el menú, memoria, notch, botón atrás, pasar a segundo plano.
2. Profiler: sin allocations por cuadro en el menú quieto.
3. Actualizar `CLAUDE.md` (escenas, scripts, layers, datos) y el README de la maqueta.

## 6. Cómo se compara con la maqueta

Al final de cada fase visual, captura de Unity junto a la de la maqueta en 1080×1920, 1170×2532 y 1536×2048, con el mismo estado de datos. La maqueta se captura con Edge sin ventana y `--force-prefers-reduced-motion`, que la deja en su estado final.

## 7. Riesgos

| Riesgo | Qué se hace |
|---|---|
| Colores y halos distintos por la mezcla lineal | Convertir alfas (sección 4) y comparar capturas desde la fase 2 |
| Tirón al activar `Game` (pools, campo de cometas) | Queda tapado por el negro y el fundido; si dura demasiado, repartir la creación de los pools |
| Cambiar `LevelManager` rompe la partida | La fase 1 va primero y sola, y se prueba antes de sumar nada visual |
| La vista 3D cuesta en celulares lentos (76 mil triángulos) | Si no llega a 60 fps, exportar una versión liviana del holograma o bajar la resolución de la textura |
| Cambiar la hora del teléfono engaña a la misión temporal | Se acepta: sin servidor no hay forma confiable de evitarlo |

## 8. Fuera de este plan

Modelos de Interceptor y Acorazado, nivel de NERIS, Play Games / Game Center, sonido del menú, uso de la ★ y el resto de la base (recursos generados y 4º botón del boceto).
