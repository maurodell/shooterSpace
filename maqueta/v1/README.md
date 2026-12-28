# Maqueta del menú principal · v1

Primera versión, guardada como referencia. La versión en curso está en `../v2/`.

Prototipo HTML + CSS de las pantallas del menú, para iterar el diseño rápido antes de construirlo en Unity (uGUI).
Está fuera de `Assets/` a propósito: Unity no lo importa.

## Cómo abrirla

- **En la compu:** abrir `index.html` con doble click (no necesita servidor). A la izquierda está el panel de herramientas; el dispositivo se ajusta a la ventana.
- **En el celular:** servir la carpeta en la red local, por ejemplo `python -m http.server 8000 --bind 0.0.0.0` dentro de `maqueta/`, y abrir `http://<IP de la compu>:8000/v1/` desde el teléfono. En pantallas táctiles chicas se abre a pantalla completa con el área segura real del teléfono; las herramientas aparecen con la pestaña ⚙ del borde izquierdo.
- `?modo=telefono` / `?modo=escritorio` fuerzan un modo.
- `?dispositivo=iphone|android|16x9|ipad` elige la pantalla simulada.
- `?pantalla=partida|ajustes|proximamente|pausa|gameover|resumen` abre directo una pantalla (útil para compartir un caso puntual).

## Pantallas y flujo

| Pantalla | En Unity | Cómo se llega |
|---|---|---|
| Menú principal (3 franjas 40/35/25%) | escena `MainMenu`, Canvas `Menu` | inicio |
| Ajustes (vibración, joystick, borrar progreso + confirmación) | panel del `MenuRouter` | botón ≡ |
| Próximamente | panel del `MenuRouter` | botones de la base y elementos a definir |
| Partida simulada | escena `Game` (HUD real) | START |
| Pausa con MENÚ | `PausePanel` + botón nuevo | botón PAUSA de la simulación o atrás |
| Game over con MENÚ | `GameOverPanel` + botón nuevo | MORIR |
| Resumen con BASE y SIGUIENTE | `LevelCompletedPanel` + botones nuevos | ACOPLAR |

Atrás de Android (tecla Esc o el botón del panel): cierra el panel de arriba; en la partida pausa; en pausa reanuda; en game over vuelve al menú; en el resumen va a la base; en el menú principal no hace nada.

El progreso y los ajustes se guardan en `localStorage` (como `SaveData`). "Progreso de prueba" carga estados armados: nuevo, a mitad, todo completo.

## Convenciones para pasarla a Unity

- **Medidas:** unidades de la referencia 1080×1920 escalada por el ancho, igual que el `CanvasScaler` (match 0). En CSS: `calc(N * var(--px))`.
- **`data-rt` = RectTransform.** Cada caja declara `min`/`max` (anchors), `p` (pivot), `pos` (anchoredPosition) y `size` (sizeDelta), con la Y hacia arriba como en Unity. Activando **Modo inspección** y tocando un elemento se ven los valores listos para copiar.
  - `fit=f`: lado = min(size, f × alto del padre). En Unity: `AspectRatioFitter` (o un script chico) para que START entre en pantallas bajas.
- **`.neon` = `NeonShapeGraphic`**, con las mismas formas (`circulo`, `triangulo`, `rombo`, `rect`, `cristal`), `thickness` y `glow`. `data-fill` es un relleno que `NeonShapeGraphic` no tiene: en Unity va una `Image` detrás. `roca` (los cometas decorativos del mapa) no existe en la UI: sería un Graphic nuevo o un sprite.
- **Texto = TMP** con `LiberationSans SDF`; `--fs` es el tamaño de fuente. El brillo del texto (`.glow`) se hace con Glow o Underlay del material de TMP.
- **`.safe` = `SafeAreaFitter`.** Las 3 franjas son hijas del área segura.
- **Cada `.layer` es un Canvas** (menú, HUD, paneles); los paneles van encima en el orden del HTML.
- **Colores:** los del juego (`ShipController`, `AmmoPickup`, `Asteroid`, `Mothership`, `LargeComet`, `EnemyShip`), en `js/neon.js`.

## Qué es provisorio o solo de la maqueta

- **Hangar:** la nodriza se dibuja con los trazos de `Mothership.BuildStrokes` en perspectiva CSS, y la nave es el triángulo de `ShipController` con capas apiladas. En Unity va el modelo 3D real detrás de la UI, y la zona de arrastre es un `RaycastZone` con `IDragHandler` (horizontal gira, vertical inclina con límite, vuelve al reposo a los 2 s).
- **Rutas punteadas del mapa:** en Unity, un Graphic propio con segmentos.
- **Fondo:** canvas 2D que imita `SpaceBackdrop` + estrellas. En el menú real va el fondo 3D del juego.
- **Partida simulada:** el bloque punteado del centro no existe en el juego; solo dispara pausa, muerte y acople.
- **Elementos "A DEFINIR"** (se ocultan con "Mostrar elementos futuros"): misión temporal, 11/13 y su arco, podio, nave con estrella y "!", 4º botón de la base, 4º planeta, recompensas por planeta y minerales del resumen.
- **Supuestos para confirmar:** nombres de planetas (KORVA, TALOS, VEYA, NERIS) y qué área corresponde a cada color de botón del boceto (azul Tecnologías, verde Recursos, ámbar Mejorar nave, gris sin definir).

## Hallazgos

- **iPad 3:4:** con el CanvasScaler por ancho, la pantalla tiene 1440 unidades de alto y el mapa no entra: planetas, nombres y tarjetas se superponen. Hay que decidir si se soporta tablet (match 0.5 o layout propio) antes de pasarlo a Unity.

## Archivos

- `index.html`: todas las pantallas.
- `css/ui.css`: estilos de la UI del juego. `css/maqueta.css`: marco del dispositivo y herramientas.
- `js/rect.js`: layout tipo RectTransform. `js/neon.js`: formas neón. `js/app.js`: datos, navegación y simulación.
- `../referencia/boceto.jpeg`: boceto original, compartido entre versiones.
