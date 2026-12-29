# Maqueta del menú principal · v2

Versión en curso. **Ya está construida en Unity** (escena `MainMenu`; ver `PLAN-UNITY.md` y `CLAUDE.md`): la maqueta sigue siendo la fuente de verdad visual y `exportar/exportar.py` genera desde ella íconos, fondos y `layout.json`. Lo marcado como "provisorio" más abajo describe la maqueta; en Unity los valores salen de `Assets/Settings/`. Abrir `index.html` con doble click; en el celular, igual que v1 (ver `../v1/README.md`) pero con `/v2/`.

- **Fondo:** se ve solo durante la carga; cuando terminan de abrirse los 3 HUB se funde con `img/fondo2.jpg`, el mismo paisaje sin planetas ni órbitas (`LOADED` en `js/app.js`). `img/fondo.jpg`, copia JPEG (0,8 MB) de `../referencia/fondo.png` (7 MB) a la misma resolución, 1440×3200. Cubre toda la pantalla centrado, recortando lo que sobra. En Unity: `Image` + `AspectRatioFitter` (Envelope Parent), importando el PNG original.
- **3 HUB encima del fondo**, con el mismo tamaño que las franjas de v1: 40 / 35 / 25% del área segura. El contenido de cada uno va en su `.hub-body`.
- **Animación de carga** (provisoria): el marco se abre desde el centro, pasa una línea de barrido y el contenido se enciende con parpadeo; un HUB cada 0,35 s. Tiempos en `js/app.js` (`START_DELAY`, `STAGGER`) y `css/ui.css` (`.hub.on`).
- **Convenciones:** `data-rt` = RectTransform y `--px` = unidad de 1080, igual que en v1.

## HUB 1 · Misión (`js/hub-mission.js`)

- **Grilla** según `../referencia/hub-1.jpg` (línea fina cada 50 unidades, marcada cada 3, cruces y rombos en los nodos), dibujada por código con la paleta del holograma. En Unity: textura repetible.
- **Órbitas** elípticas alrededor de una estrella, con radios en fracción del HUB. Cada planeta queda sobre su órbita (`orbit`, `angle`).
- **Estados:** completado (contorno verde #39FF88 y tilde), disponible (contorno hielo), bloqueado (apagado, quieto, candado y órbita punteada) y elegido (mira, órbita y nombre en naranja #E0922F).
- Cada planeta se desbloquea al completar el anterior. Tocar uno bloqueado avisa cuál falta.
- **Provisorio:** nombres de planetas (vienen de v1) y el 4º planeta (hoy el juego tiene 3 niveles).

## HUB 2 · Base (`js/hub-base.js`)

- **Arriba, carrusel de tecnologías** (27% del alto del HUB): se mueve solo arrastrando, con inercia, resistencia en los extremos y ajuste a la tarjeta más cercana. En Unity: `ScrollRect` horizontal + snap.
- **Tarjeta:** ícono, nombre, precio y una marca por nivel (verde = comprado). Bloqueada: candado y el planeta que hay que completar. Al máximo: contorno verde.
- **Pop-ups:** todos comparten la animación (`js/popup.js` y `.pop` en `css/ui.css`); cada uno tiene su marco SVG en `index.html`.
- **Compra:** tocar una tarjeta habilitada abre el panel con el efecto y el precio.
- **Abajo, 3 naves en 3D** sobre su plataforma (`js/ship-view.js`, three.js en `js/lib/three.js`): deslizar o tocar un costado cambia de nave; giran solas.
- **Regla:** minerales compartidos; mejoras y topes por nave (`SHIPS` en `js/hub-base.js`). Al cambiar de nave cambian los niveles del carrusel.
- **Barras:** celeste = de fábrica, verde = sumado con mejoras, tenue = hasta dónde puede llegar esa nave.
- **Modelos provisorios** hechos por código (`MODELS`), con los ejes de glTF y Unity (Y arriba, trompa a +Z). Para reemplazarlos por GLB de Blender hay que sumar `GLTFLoader` y servir la carpeta por HTTP, o incluir los GLB en base64.
- **Provisorio:** la lista de componentes (basada en valores de `GameConfig` y `AmmoConfig`), precios, efectos, niveles por nave, desbloqueo por planeta y minerales como moneda.

## HUB 3 · Inicio rápido (`js/hub-start.js`)

- **START:** tres anillos que giran lento en 2D, a distinta velocidad, y núcleo quieto con el texto y la misión elegida en el HUB 1. En Unity: una `Image` por capa, rotando en Z.
- **Ajustes:** engranaje de 8 dientes con halo suave y un destello que recorre el contorno cada 6 s. Abre el panel de ajustes (`js/settings-panel.js`): vibración, joystick y borrar progreso con confirmación, como v1. Se oscurece el fondo, aparece una línea en el centro y se abre hacia arriba y abajo; al cerrar, al revés. En Unity: `RectMask2D` que crece desde el centro + dos líneas.
- **Al tocar START** (`js/launch.js`, 2,2 s): los aros aceleran, los 3 HUB se cierran en cascada (la apertura al revés) y la pantalla pasa a negro. En Unity ahí se carga la escena `Game` con el planeta elegido (KORVA = `Level_01`, TALOS = `Level_02`, VEYA = `Level_03`) y la nave. En la maqueta aparece una pantalla provisoria con el botón para volver.
- **Ranking** (`js/ranking-panel.js`): podio abajo a la derecha, con el mismo tamaño y destello que ajustes. Abre un pop-up con los 5 primeros y la posición del jugador. Datos inventados; los reales salen de Play Games / Game Center.
- **Misión temporal** (`js/timed-panel.js`): cronómetro violeta arriba a la izquierda. El pop-up muestra tiempo restante y transcurrido, un anillo con lo que ya pasó, la ruta al planeta y la recompensa. Ventanas de 4 h en UTC, como v1; el planeta sale de los desbloqueados. El botón lo elige como misión. Bonus ×2 y 513 ★ son datos de prueba.
