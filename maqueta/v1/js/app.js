// Lógica de la maqueta: datos de prueba (MissionCatalog + SaveData), navegación entre pantallas
// (MenuRouter + SceneLoader), mapa, hangar, ajustes y partida simulada.
(function () {
  'use strict';

  const $ = function (s, r) { return (r || document).querySelector(s); };
  const $$ = function (s, r) { return Array.from((r || document).querySelectorAll(s)); };
  const screenEl = $('#screen');
  const params = new URLSearchParams(location.search);

  // ---------------------------------------------------------------------------------------------
  // Dispositivos simulados. safe = [arriba, abajo] en unidades de 1080 de ancho.
  // ---------------------------------------------------------------------------------------------
  const DEVICES = {
    'iphone':  { label: 'iPhone 19.5:9 (1170×2532)', w: 1170, h: 2532, safe: [130, 94], decor: 'island' },
    'android': { label: 'Android 20:9 (1080×2400)', w: 1080, h: 2400, safe: [63, 40], decor: 'hole' },
    '16x9':    { label: 'Referencia 9:16 (1080×1920)', w: 1080, h: 1920, safe: [0, 0], decor: '' },
    'ipad':    { label: 'iPad 3:4 (1536×2048)', w: 1536, h: 2048, safe: [34, 28], decor: '' },
  };

  const isPhone = params.get('modo') === 'telefono' ||
    (params.get('modo') !== 'escritorio' && matchMedia('(pointer: coarse)').matches && Math.min(innerWidth, innerHeight) < 700);
  document.body.classList.toggle('phone', isPhone);

  // ---------------------------------------------------------------------------------------------
  // Opciones de la maqueta (no son del juego).
  // ---------------------------------------------------------------------------------------------
  const OPT_KEY = 'navesshooter.maqueta.opciones';
  const opts = Object.assign({ device: 'iphone', safe: true, futuro: true, tags: true, guides: false, boceto: false }, readJson(OPT_KEY));
  opts.inspect = false;

  function readJson(key) {
    try { return JSON.parse(localStorage.getItem(key)) || {}; } catch (e) { return {}; }
  }
  function saveOpts() {
    const copy = Object.assign({}, opts);
    delete copy.inspect;
    localStorage.setItem(OPT_KEY, JSON.stringify(copy));
  }

  // ---------------------------------------------------------------------------------------------
  // Datos: MissionCatalog (un planeta = una LevelDefinition) y SaveData.
  // ---------------------------------------------------------------------------------------------
  const PLANETS = [
    { id: 'korva', name: 'KORVA', color: '#FF8A3D', a: [0.25, 0.74], reward: [120, 20] },
    { id: 'talos', name: 'TALOS', color: '#FFD23D', a: [0.75, 0.76], reward: [160, 30] },
    { id: 'veya',  name: 'VEYA',  color: '#5CE68A', a: [0.78, 0.32], reward: [220, 40] },
    // El boceto muestra 4 planetas y hoy hay 3 niveles: el cuarto es "a definir".
    { id: 'neris', name: 'NERIS', color: '#4D8BFF', a: [0.22, 0.36], reward: [300, 50], futuro: true },
  ];

  const AREAS = {
    tecnologias: { title: 'TECNOLOGÍAS', color: 'azul', shape: 'rombo', desc: 'Avanzar tecnologías: árbol con costo y tiempo. Diseño a definir (fase 3).' },
    recursos: { title: 'RECURSOS', color: 'verde', shape: 'cristal', desc: 'Recolectar lo que la base genera mientras no jugás, con un tope (fase 3).' },
    mejorar: { title: 'MEJORAR NAVE', color: 'ambar', shape: 'triangulo', desc: 'Mejoras de la nave seleccionada, pagadas con recursos (fase 3).' },
    cuarta: { title: '4º ÁREA', color: 'gris', shape: 'circulo', desc: 'Cuarto botón de la base en el boceto: sin definir.' },
    temporales: { title: 'MISIÓN TEMPORAL', color: 'magenta', shape: 'rect', desc: 'Recompensa extra si completás el planeta antes de que termine la cuenta, por ejemplo minerales ×2 (fase 4).' },
    ranking: { title: 'RANKING', color: 'cian', shape: 'rect', desc: 'Ícono del podio en el boceto: ranking de Play Games / Game Center (fase 5).' },
    nave: { title: 'NAVE Y ESTRELLA', color: 'cian', shape: 'triangulo', desc: 'Ícono del boceto con nave, estrella y "!": significado a definir (¿selección de nave? ¿logros?).' },
  };

  const SAVE_KEY = 'navesshooter.maqueta.save';
  function defaultSave() {
    return { version: 1, system: 1, selected: null, planets: {}, settings: { vibration: true, joystick: 'flotante' } };
  }
  let save = (function () {
    const s = readJson(SAVE_KEY);
    return s.version === 1 ? Object.assign(defaultSave(), s) : defaultSave();
  })();
  function persist() { localStorage.setItem(SAVE_KEY, JSON.stringify(save)); }
  function rec(id) { return save.planets[id] || (save.planets[id] = { completed: false, bestScore: 0, bestTime: 0 }); }

  function planets() { return PLANETS.filter(function (p) { return opts.futuro || !p.futuro; }); }
  function stateOf(i, list) {
    if (rec(list[i].id).completed) return 'completado';
    if (i === 0 || rec(list[i - 1].id).completed) return 'disponible';
    return 'bloqueado';
  }
  function allCompleted(list) { return list.every(function (p) { return rec(p.id).completed; }); }
  // Por defecto queda elegido el primer planeta sin completar.
  function selectedIndex(list) {
    let i = list.findIndex(function (p) { return p.id === save.selected; });
    if (i < 0 || stateOf(i, list) === 'bloqueado') {
      i = list.findIndex(function (p) { return !rec(p.id).completed; });
      if (i < 0) i = list.length - 1;
      save.selected = list[i].id;
    }
    return i;
  }

  const fmtScore = function (n) { return n.toLocaleString('es-AR'); };
  const fmtTime = function (s) { s = Math.round(s); return Math.floor(s / 60) + ':' + String(s % 60).padStart(2, '0'); };

  // ---------------------------------------------------------------------------------------------
  // Escala: --px = ancho de pantalla / 1080 (CanvasScaler con match 0) y área segura simulada.
  // ---------------------------------------------------------------------------------------------
  function unit() { return screenEl.clientWidth / 1080; }

  function fitDevice() {
    const d = DEVICES[opts.device] || DEVICES.iphone;
    const device = $('#device');
    if (isPhone) {
      device.style.width = device.style.height = '';
    } else {
      const stage = $('#stage');
      const ref = $('#ref');
      const reserved = opts.boceto ? ref.offsetWidth + 24 : 0;
      const availW = stage.clientWidth - 48 - reserved;
      const availH = stage.clientHeight - 48;
      const h = Math.max(200, Math.min(availH, availW * d.h / d.w));
      device.style.width = Math.round(h * d.w / d.h) + 'px';
      device.style.height = Math.round(h) + 'px';
    }
    updateScale();
  }

  function updateScale() {
    const d = DEVICES[opts.device] || DEVICES.iphone;
    const k = unit();
    screenEl.style.setProperty('--px', k + 'px');
    if (isPhone) {
      // En un teléfono real se usa su propia área segura.
      screenEl.style.setProperty('--safe-t', 'env(safe-area-inset-top, 0px)');
      screenEl.style.setProperty('--safe-b', 'env(safe-area-inset-bottom, 0px)');
      screenEl.style.setProperty('--safe-l', 'env(safe-area-inset-left, 0px)');
      screenEl.style.setProperty('--safe-r', 'env(safe-area-inset-right, 0px)');
      screenEl.dataset.decor = '';
    } else {
      const on = opts.safe;
      screenEl.style.setProperty('--safe-t', (on ? d.safe[0] * k : 0) + 'px');
      screenEl.style.setProperty('--safe-b', (on ? d.safe[1] * k : 0) + 'px');
      screenEl.style.setProperty('--safe-l', '0px');
      screenEl.style.setProperty('--safe-r', '0px');
      screenEl.dataset.decor = on ? d.decor : '';
    }
    drawStars();
    requestAnimationFrame(function () { drawRoutes(); Neon.renderAll(); });
  }

  // Fondo: degradé + nebulosas tenues + estrellas cuadradas, como SpaceBackdrop y el starfield.
  function drawStars() {
    const c = $('#stars');
    const w = screenEl.clientWidth, h = screenEl.clientHeight;
    if (!w || !h) return;
    const dpr = Math.min(window.devicePixelRatio || 1, 2);
    c.width = Math.round(w * dpr);
    c.height = Math.round(h * dpr);
    const g = c.getContext('2d');
    g.setTransform(dpr, 0, 0, dpr, 0, 0);
    const grad = g.createLinearGradient(0, 0, 0, h);
    grad.addColorStop(0, '#01050b');
    grad.addColorStop(1, '#05040d');
    g.fillStyle = grad;
    g.fillRect(0, 0, w, h);
    const nebula = function (x, y, r, color) {
      const rg = g.createRadialGradient(x, y, 0, x, y, r);
      rg.addColorStop(0, color);
      rg.addColorStop(1, 'rgba(0,0,0,0)');
      g.fillStyle = rg;
      g.fillRect(0, 0, w, h);
    };
    nebula(w * 0.15, h * 0.25, w * 0.75, 'rgba(13,46,64,0.45)');
    nebula(w * 0.9, h * 0.62, w * 0.65, 'rgba(56,10,51,0.42)');
    nebula(w * 0.45, h * 0.98, w * 0.55, 'rgba(13,46,64,0.3)');
    const rnd = random(7);
    const k = w / 1080;
    const count = Math.round(240 * (h / w) / (1920 / 1080));
    for (let i = 0; i < count; i++) {
      const s = (2 + rnd() * 5) * k;
      g.fillStyle = 'rgba(153,230,255,' + (0.2 + rnd() * 0.6).toFixed(2) + ')';
      g.fillRect(rnd() * w, rnd() * h, s, s);
    }
  }

  function random(seed) {
    let a = seed >>> 0;
    return function () {
      a = (a + 0x6D2B79F5) >>> 0;
      let t = a;
      t = Math.imul(t ^ (t >>> 15), t | 1);
      t ^= t + Math.imul(t ^ (t >>> 7), t | 61);
      return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
    };
  }

  // ---------------------------------------------------------------------------------------------
  // Franja 1: mapa del sistema solar (SolarSystemMap).
  // ---------------------------------------------------------------------------------------------
  const CRISTAL = '<svg class="cristal-ico" viewBox="0 0 10 16"><path d="M5 .8 9.2 4.6v6.8L5 15.2.8 11.4V4.6Z"/></svg>';
  const LOCK = '<svg class="lock-ico fill-all" viewBox="-12 -12 24 24"><rect x="-5" y="-1" width="10" height="8" rx="1"/><path d="M-3-1v-3a3 3 0 0 1 6 0v3"/></svg>';

  function buildMap() {
    const list = planets();
    const sel = selectedIndex(list);
    const host = $('#planets');
    host.innerHTML = '';
    list.forEach(function (p, i) {
      const st = stateOf(i, list);
      const locked = st === 'bloqueado';
      const color = locked ? 'bloqueado' : p.color;
      const el = document.createElement('div');
      el.className = 'planet btn ' + st + (i === sel ? ' selected' : '') + (p.futuro ? ' futuro' : '');
      el.dataset.action = 'planet';
      el.dataset.index = i;
      el.dataset.name = 'Planet_' + p.name;
      el.dataset.rt = 'a=' + p.a[0] + ',' + p.a[1] + ' size=150,150';
      el.innerHTML =
        '<div class="neon pulse" data-shape="circulo" data-color="cian" data-thickness="4" data-glow="4" data-rt="a=0.5,0.5 size=186,186"></div>' +
        '<div class="neon ring" data-name="SelectedRing" data-shape="circulo" data-color="cian" data-thickness="4" data-glow="6" data-rt="a=0.5,0.5 size=190,190"></div>' +
        '<div class="neon" data-name="Body" data-shape="circulo" data-color="' + color + '" data-fill="' + (locked ? 0.08 : 0.22) + '" data-thickness="6" data-glow="' + (locked ? 0 : 8) + '" data-rt="stretch"></div>' +
        '<div class="neon" data-name="Atmosphere" data-shape="circulo" data-color="' + color + '" data-thickness="3" data-glow="0" data-rt="a=0.5,0.5 size=92,92" style="opacity:.6"></div>' +
        (locked ? '<div data-rt="a=0.5,0.5 size=80,80">' + LOCK + '</div>' : '') +
        (st === 'completado' ? '<div class="t b center badge-ok" data-name="DoneMark" data-rt="a=0.85,0.85 size=50,50" style="--fs:40">✓</div>' : '') +
        '<div class="t b center name" data-name="Name" data-rt="a=0.5,0 p=0.5,1 pos=0,-6 size=240,40" style="--fs:30">' + p.name + '</div>' +
        '<div class="card neon futuro" data-name="RewardCard" data-shape="rect" data-color="gris" data-fill="0.5" data-fillcolor="fondo" data-thickness="3" data-glow="0" data-rt="a=0.5,0 p=0.5,1 pos=0,-50 size=200,54">' +
        '<span class="t b c-ambar" style="--fs:26">' + CRISTAL + p.reward[0] + '</span><span class="t b" style="--fs:26">★' + p.reward[1] + '</span></div>';
      host.appendChild(el);
    });
    RT.applyAll(host);
    Neon.scan(host);

    const total = list.length;
    const done = list.filter(function (p) { return rec(p.id).completed; }).length;
    $('#system-title').innerHTML = 'SISTEMA ' + save.system + ' <span class="c-dim" style="margin-left:.6em">' + done + '/' + total + '</span>';

    const p = list[sel], r = rec(p.id);
    $('#planet-info').textContent = r.completed
      ? p.name + ' · MEJOR ' + fmtScore(r.bestScore) + ' · ' + fmtTime(r.bestTime)
      : p.name + ' · SIN COMPLETAR';
    $('#start-planet').textContent = p.name;

    const jump = $('#jump-btn');
    jump.classList.toggle('hidden', !allCompleted(list));
    $('span', jump).textContent = 'SALTO AL SISTEMA ' + (save.system + 1) + ' ›';

    requestAnimationFrame(drawRoutes);
  }

  // Rutas punteadas desde la nave a cada planeta (en Unity: un Graphic propio con segmentos).
  function drawRoutes() {
    const strip = $('#strip-mission');
    const svg = $('#routes');
    const W = strip.clientWidth, H = strip.clientHeight;
    if (!W || !H) return;
    const k = unit();
    const list = planets();
    const sel = selectedIndex(list);
    svg.setAttribute('viewBox', '0 0 ' + W + ' ' + H);
    const sx = W * 0.5, sy = H * 0.5;
    let html = '';
    list.forEach(function (p, i) {
      const px = p.a[0] * W, py = (1 - p.a[1]) * H;
      const dx = px - sx, dy = py - sy, len = Math.hypot(dx, dy);
      const ux = dx / len, uy = dy / len;
      const a = 60 * k, b = 100 * k;
      const cls = (i === sel ? 'sel ' : '') + stateOf(i, list) + (p.futuro ? ' futuro' : '');
      html += '<line class="' + cls + '" x1="' + (sx + ux * a) + '" y1="' + (sy + uy * a) + '" x2="' + (px - ux * b) + '" y2="' + (py - uy * b) +
        '" stroke-width="' + 4 * k + '" stroke-dasharray="' + 16 * k + ' ' + 10 * k + '"/>';
    });
    svg.innerHTML = html;

    // La nave del mapa apunta al planeta elegido.
    const p = list[sel];
    const angle = Math.atan2((p.a[0] - 0.5) * W, (p.a[1] - 0.5) * H) * 180 / Math.PI;
    $('#map-ship .rot').style.transform = 'rotate(' + angle + 'deg)';
  }

  function selectPlanet(el) {
    const list = planets();
    const i = +el.dataset.index;
    if (stateOf(i, list) === 'bloqueado') {
      el.classList.remove('shake');
      void el.offsetWidth;
      el.classList.add('shake');
      toast('Completá ' + list[i - 1].name + ' para desbloquear ' + list[i].name);
      return;
    }
    save.selected = list[i].id;
    persist();
    buildMap();
  }

  function jumpSystem(then) {
    fade(function () {
      save.system += 1;
      save.planets = {};
      save.selected = null;
      persist();
      buildMap();
      if (then) then(); else toast('SISTEMA ' + save.system + ': misma ruta, más dificultad');
    });
  }

  // ---------------------------------------------------------------------------------------------
  // Franja 2: hangar. La nodriza (trazos de Mothership.BuildStrokes) como plataforma, en perspectiva,
  // con la nave aterrizada encima. Arrastrar en horizontal gira la nave y en vertical inclina la vista.
  // ---------------------------------------------------------------------------------------------
  function buildDeck() {
    // Coordenadas de Mothership.cs (proa en +Y), giradas para que la proa quede a la izquierda.
    const L = 4, HW = 1.8, SH = 2.6, NE = 4.5, IN = 0.55;
    const P = function (x, y) { return (-y).toFixed(3) + ',' + x.toFixed(3); };
    const poly = function (pts, closed) { return 'M' + pts.map(function (p) { return P(p[0], p[1]); }).join('L') + (closed ? 'Z' : ''); };
    const hull = poly([[0, L], [HW, SH], [HW, -SH], [0, -L], [-HW, -SH], [-HW, SH]], true);
    const strokes = [
      hull,
      poly([[0, L * IN], [HW * IN, SH * IN], [HW * IN, -SH * IN], [0, -L * IN], [-HW * IN, -SH * IN], [-HW * IN, SH * IN]], true),
      poly([[0, 3.4], [0.4, 2.8], [-0.4, 2.8]], true),
      poly([[1.4, 1.6], [1.4, -1.6]]),
      poly([[-1.4, 1.6], [-1.4, -1.6]]),
      poly([[0, -L * IN], [0, -L]]),
      poly([[0.45, -3.1], [1.05, -3.1], [1.05, -NE], [0.45, -NE]], true),
      poly([[-0.45, -3.1], [-1.05, -3.1], [-1.05, -NE], [-0.45, -NE]], true),
    ];
    let html = '<path class="hull" d="' + hull + '"/>';
    strokes.forEach(function (d) {
      html += '<path class="halo" d="' + d + '" stroke-width="0.16"/><path d="' + d + '" stroke-width="0.05"/>';
    });
    html += '<circle class="pad" cx="0" cy="0" r="1.15" stroke-width="0.04"/>';
    $('#deck-svg').innerHTML = html;

    // Nave provisoria: el triángulo de ShipController ×3, con capas apiladas para simular volumen.
    const ship = '<path class="body" d="M0,-1.35 0.96,1.05 -0.96,1.05Z" stroke-width="0.06"/>';
    let layers = '';
    for (let i = 0; i < 4; i++) {
      const top = i === 3;
      layers += '<svg class="' + (top ? 'layer-top' : 'layer-low') + '" viewBox="-1.5 -1.5 3 3" style="transform:translateZ(calc(' + i * 7 + ' * var(--px)))">' +
        (top ? '<path class="halo" d="M0,-1.35 0.96,1.05 -0.96,1.05Z" stroke-width="0.2"/>' : '') + ship +
        (top ? '<path class="detail" d="M0,-0.75 0.3,0.05 -0.3,0.05Z" stroke-width="0.04"/><path class="detail" d="M0,0.05 0,0.8" stroke-width="0.03"/>' +
          '<circle class="engine" cx="-0.5" cy="1.12" r="0.11"/><circle class="engine" cx="0.5" cy="1.12" r="0.11"/>' : '') +
        '</svg>';
    }
    $('#deck-ship').innerHTML = layers;
  }

  const view = { yaw: -78, tilt: 58, vel: 0, dragging: false, lastX: 0, lastY: 0, release: 0 };
  const REST_YAW = -78, REST_TILT = 58;

  function setupDrag() {
    const zone = $('#base-stage');
    zone.addEventListener('pointerdown', function (e) {
      if (opts.inspect) return;
      view.dragging = true;
      view.vel = 0;
      view.lastX = e.clientX;
      view.lastY = e.clientY;
      zone.setPointerCapture(e.pointerId);
    });
    zone.addEventListener('pointermove', function (e) {
      if (!view.dragging) return;
      const k = unit();
      const dx = (e.clientX - view.lastX) / k, dy = (e.clientY - view.lastY) / k;
      view.lastX = e.clientX;
      view.lastY = e.clientY;
      view.vel = dx * 0.35;
      view.yaw += view.vel;
      view.tilt = Math.max(30, Math.min(72, view.tilt + dy * 0.12));
    });
    const end = function () { view.dragging = false; view.release = performance.now(); };
    zone.addEventListener('pointerup', end);
    zone.addEventListener('pointercancel', end);
  }

  function animate(now) {
    if (!view.dragging) {
      view.yaw += view.vel;
      view.vel *= 0.92;
      // Sin tocar durante 2 s vuelve a la pose de reposo.
      if (now - view.release > 2000) {
        const d = ((REST_YAW - view.yaw) % 360 + 540) % 360 - 180;
        view.yaw += d * 0.05;
        view.tilt += (REST_TILT - view.tilt) * 0.05;
      }
    }
    $('#deck').style.transform = 'translateY(-50%) rotateX(' + view.tilt.toFixed(2) + 'deg)';
    $('#deck-ship').style.transform = 'translate(-50%, -50%) rotateZ(' + view.yaw.toFixed(2) + 'deg)';
    requestAnimationFrame(animate);
  }

  // ---------------------------------------------------------------------------------------------
  // Franja 3: misión temporal. Ventanas fijas de tiempo UTC: todos ven la misma misión, sin servidor.
  // ---------------------------------------------------------------------------------------------
  const WINDOW_SECONDS = 4 * 3600;
  function tickClock() {
    const now = Date.now() / 1000;
    const left = Math.ceil(WINDOW_SECONDS - (now % WINDOW_SECONDS));
    const hh = String(Math.floor(left / 3600)).padStart(2, '0');
    const mm = String(Math.floor(left % 3600 / 60)).padStart(2, '0');
    const ss = String(left % 60).padStart(2, '0');
    $('#timed-clock').textContent = hh + ':' + mm + ':' + ss;
  }

  // ---------------------------------------------------------------------------------------------
  // Navegación: escenas (menú / partida) con fundido y una pila de paneles (MenuRouter).
  // ---------------------------------------------------------------------------------------------
  let scene = 'menu';
  const stack = [];

  function fade(middle) {
    const f = $('#fade');
    f.classList.add('on');
    setTimeout(function () {
      middle();
      requestAnimationFrame(function () { f.classList.remove('on'); });
    }, 260);
  }

  function goScene(name, then) {
    fade(function () {
      closeAll();
      scene = name;
      $('#menu').classList.toggle('hidden', name !== 'menu');
      $('#game').classList.toggle('hidden', name !== 'game');
      if (name === 'menu') { game.running = false; buildMap(); }
      if (then) then();
    });
  }

  function openPanel(id) {
    const el = $('#' + id);
    el.classList.remove('hidden', 'ready');
    stack.push(id);
    screenEl.classList.add('has-panel');
    el._openedAt = performance.now();
    const delay = +(el.dataset.delay || 0);
    clearTimeout(el._timer);
    el._timer = setTimeout(function () { el.classList.add('ready'); }, delay);
  }
  function closePanel() {
    const id = stack.pop();
    if (id) $('#' + id).classList.add('hidden');
    screenEl.classList.toggle('has-panel', stack.length > 0);
  }
  function closeAll() { while (stack.length) closePanel(); }
  function topPanel() { return stack.length ? $('#' + stack[stack.length - 1]) : null; }
  function isReady(el) { return performance.now() - el._openedAt >= +(el.dataset.delay || 0); }

  // Botón atrás de Android (en Unity llega como Escape al Input System).
  function back() {
    const top = topPanel();
    if (top) { act(top.dataset.back, top); return; }
    if (scene === 'game') { pauseGame(); return; }
    toast('Atrás en el menú principal: sin acción (iOS no permite cerrar la app)');
  }

  let toastTimer = 0;
  function toast(text) {
    const t = $('#toast');
    t.textContent = text;
    t.classList.add('on');
    clearTimeout(toastTimer);
    toastTimer = setTimeout(function () { t.classList.remove('on'); }, 2000);
  }

  function vibrate(ms) {
    if (save.settings.vibration && navigator.vibrate) navigator.vibrate(ms);
  }

  // ---------------------------------------------------------------------------------------------
  // Partida simulada (GameSession lleva el planeta elegido al juego).
  // ---------------------------------------------------------------------------------------------
  const game = { index: 0, running: false, score: 0, enemies: 0, elapsed: 0 };

  function startGame(i) {
    goScene('game', function () {
      game.index = i;
      game.score = 0;
      game.enemies = 0;
      game.elapsed = 0;
      game.running = true;
      $('#sim-planet').textContent = planets()[i].name;
      $('#hud-joy').textContent = save.settings.joystick === 'fijo' ? 'FIJO' : 'FLOTANTE';
      updateHud();
    });
  }

  function updateHud() {
    $('#hud-score').textContent = fmtScore(game.score);
    $('#hud-progress').textContent = Math.min(99, Math.floor(game.elapsed * 2)) + '%';
    $('#ammo-fill').style.width = (20 + 60 * Math.abs(Math.sin(game.elapsed / 3))) + '%';
  }

  setInterval(function () {
    if (!game.running) return;
    game.elapsed += 0.25;
    if (Math.random() < 0.25) game.score += 100;
    if (Math.random() < 0.04) { game.score += 250; game.enemies += 1; }
    updateHud();
  }, 250);

  function pauseGame() {
    if (!game.running) return;
    game.running = false;
    openPanel('p-pause');
  }

  function die() {
    game.running = false;
    vibrate(200);
    openPanel('p-gameover');
  }

  function win() {
    game.running = false;
    const list = planets();
    const p = list[game.index], r = rec(p.id);
    // El tiempo real de la simulación es corto: se escala para que parezca el de un nivel (~2 min).
    const time = 90 + game.elapsed * 4;
    const isRecord = !r.completed || game.score > r.bestScore || time < r.bestTime;
    r.completed = true;
    r.bestScore = Math.max(r.bestScore, game.score);
    r.bestTime = r.bestTime ? Math.min(r.bestTime, time) : time;
    const next = list.findIndex(function (q) { return !rec(q.id).completed; });
    if (next >= 0) save.selected = list[next].id;
    persist();

    $('#sum-title').textContent = 'NIVEL ' + ((save.system - 1) * list.length + game.index + 1) + ' COMPLETADO';
    $('#sum-planet').textContent = p.name + ' · SISTEMA ' + save.system;
    $('#sum-score').textContent = fmtScore(game.score);
    $('#sum-enemies').textContent = game.enemies;
    $('#sum-time').textContent = fmtTime(time);
    $('#sum-minerals').textContent = '+' + (p.reward[0] + Math.floor(game.score / 100));
    $('#sum-record').classList.toggle('hidden', !isRecord);
    $('#sum-next').textContent = game.index + 1 < list.length ? 'SIGUIENTE' : 'SISTEMA ' + (save.system + 1);
    openPanel('p-summary');
  }

  function nextLevel() {
    const list = planets();
    if (game.index + 1 < list.length) {
      save.selected = list[game.index + 1].id;
      persist();
      startGame(game.index + 1);
    } else {
      jumpSystem(function () { startGame(0); });
    }
  }

  // ---------------------------------------------------------------------------------------------
  // Ajustes.
  // ---------------------------------------------------------------------------------------------
  function refreshSettings() {
    const on = save.settings.vibration;
    const toggle = $('#vib-toggle');
    toggle.classList.toggle('off', !on);
    toggle.dataset.color = on ? 'cian' : 'gris';
    $('.knob', toggle).dataset.color = on ? 'cian' : 'gris';
    $$('#p-settings .seg').forEach(function (el) {
      const active = el.dataset.value === save.settings.joystick;
      el.dataset.color = active ? 'cian' : 'gris';
      if (active) el.dataset.fill = '0.2'; else delete el.dataset.fill;
      $('span', el).className = 't b center fill-all ' + (active ? 'c-cian' : 'c-gris');
    });
    $$('#p-settings .neon').forEach(Neon.render);
  }

  function openSoon(key) {
    const a = AREAS[key];
    const box = $('#soon-box');
    box.dataset.color = a.color;
    const icon = $('#soon-icon');
    icon.dataset.shape = a.shape;
    icon.dataset.color = a.color;
    $('#soon-title').textContent = a.title;
    $('#soon-title').style.color = Neon.color(a.color);
    $('#soon-desc').textContent = a.desc;
    openPanel('p-soon');
    Neon.render(box);
    Neon.render(icon);
  }

  // ---------------------------------------------------------------------------------------------
  // Acciones (data-action en los botones, data-tap / data-back en los paneles).
  // ---------------------------------------------------------------------------------------------
  const ACTIONS = {
    planet: selectPlanet,
    start: function () { startGame(selectedIndex(planets())); },
    settings: function () { refreshSettings(); openPanel('p-settings'); },
    area: function (el) { openSoon(el.dataset.area); },
    jump: function () { jumpSystem(); },
    close: closePanel,
    menu: function () { goScene('menu'); },
    base: function (el) { if (isReady($('#p-summary'))) goScene('menu'); },
    resume: function () { closePanel(); game.running = true; },
    retry: function () { if (isReady($('#p-gameover'))) startGame(game.index); },
    next: function () { if (isReady($('#p-summary'))) nextLevel(); },
    vib: function () {
      save.settings.vibration = !save.settings.vibration;
      persist();
      refreshSettings();
      vibrate(40);
    },
    joy: function (el) { save.settings.joystick = el.dataset.value; persist(); refreshSettings(); },
    wipe: function () { openPanel('p-confirm'); },
    'wipe-ok': function () {
      save = Object.assign(defaultSave(), { settings: save.settings });
      persist();
      closeAll();
      buildMap();
      toast('Progreso borrado');
    },
    'sim-pause': pauseGame,
    'sim-die': die,
    'sim-win': win,
  };

  function act(name, el) { if (ACTIONS[name]) ACTIONS[name](el); }

  screenEl.addEventListener('click', function (e) {
    if (opts.inspect) return;
    const button = e.target.closest('[data-action]');
    if (button && screenEl.contains(button)) { act(button.dataset.action, button); return; }
    // El resto del panel: "tocá para continuar" o cerrar tocando afuera de la caja.
    const panel = e.target.closest('.panel');
    if (!panel || !panel.dataset.tap) return;
    if (panel.dataset.tap === 'close' && e.target.closest('.box')) return;
    act(panel.dataset.tap, panel);
  });

  document.addEventListener('keydown', function (e) {
    if (e.key === 'Escape') { e.preventDefault(); back(); }
  });

  // ---------------------------------------------------------------------------------------------
  // Modo inspección: muestra los valores de RectTransform del elemento tocado.
  // ---------------------------------------------------------------------------------------------
  function inspect(el) {
    $$('.inspected').forEach(function (x) { x.classList.remove('inspected'); });
    el.classList.add('inspected');
    const path = [];
    for (let n = el; n && n !== screenEl; n = n.parentElement) {
      if (n.dataset && n.dataset.name) path.unshift(n.dataset.name);
    }
    if (!el.dataset.name) path.push('(' + (el.id || el.className.split(' ')[0] || el.tagName.toLowerCase()) + ')');
    let text = path.join(' / ') + '\n\n' + RT.describe(el, unit());
    if (el.classList.contains('neon')) {
      const d = el.dataset;
      text += '\n\nNeonShapeGraphic\n  shape ' + (d.shape || 'circulo') + ' · color ' + Neon.color(d.color) +
        '\n  thickness ' + (d.thickness || 6) + ' · glow ' + (d.glow === undefined ? 8 : d.glow) +
        (d.fill ? '\n  relleno (Image detrás) alfa ' + d.fill : '');
    }
    const label = el.querySelector('.t') || (el.classList.contains('t') ? el : null);
    if (label) text += '\n\nTMP: "' + label.textContent.trim() + '" · tamaño ' + (label.style.getPropertyValue('--fs') || '40');
    $('#inspect-out').textContent = text;
  }

  ['click', 'pointerdown'].forEach(function (type) {
    screenEl.addEventListener(type, function (e) {
      if (!opts.inspect) return;
      e.preventDefault();
      e.stopPropagation();
      if (type !== 'click') return;
      const el = e.target.closest('[data-rt]');
      if (el) inspect(el);
    }, true);
  });

  // ---------------------------------------------------------------------------------------------
  // Panel de herramientas.
  // ---------------------------------------------------------------------------------------------
  function applyOpts() {
    const b = document.body.classList;
    b.toggle('no-futuro', !opts.futuro);
    b.toggle('tags', opts.tags);
    b.toggle('guides', opts.guides);
    b.toggle('inspect', opts.inspect);
    b.toggle('boceto', opts.boceto && !isPhone);
    if (!opts.inspect) $$('.inspected').forEach(function (x) { x.classList.remove('inspected'); });
    fitDevice();
    buildMap();
  }

  function setupTools() {
    const select = $('#opt-device');
    Object.keys(DEVICES).forEach(function (key) {
      const o = document.createElement('option');
      o.value = key;
      o.textContent = DEVICES[key].label;
      select.appendChild(o);
    });
    select.value = opts.device;
    select.addEventListener('change', function () { opts.device = select.value; saveOpts(); applyOpts(); });
    if (isPhone) select.closest('label').style.display = 'none';

    ['safe', 'futuro', 'tags', 'guides', 'boceto', 'inspect'].forEach(function (key) {
      const input = $('#opt-' + key);
      input.checked = !!opts[key];
      input.addEventListener('change', function () { opts[key] = input.checked; saveOpts(); applyOpts(); });
    });
    if (isPhone) {
      $('#opt-safe').closest('label').style.display = 'none';
      $('#opt-boceto').closest('label').style.display = 'none';
    }

    $$('[data-demo]').forEach(function (button) {
      button.addEventListener('click', function () {
        const kind = button.dataset.demo;
        save.planets = {};
        save.selected = null;
        planets().forEach(function (p, i) {
          if (kind === 'completo' || (kind === 'mitad' && i < 2)) {
            save.planets[p.id] = { completed: true, bestScore: 8000 + i * 3100, bestTime: 118 + i * 17 };
          }
        });
        persist();
        if (scene !== 'menu') goScene('menu'); else { closeAll(); buildMap(); }
      });
    });

    $('#btn-back').addEventListener('click', back);
    $('#tools-toggle').addEventListener('click', function () { document.body.classList.toggle('tools-open'); });
    // En el teléfono, el boceto se ve abriendo la imagen.
    $('#ref img').addEventListener('click', function () { window.open($('#ref img').src, '_blank'); });
  }

  // ---------------------------------------------------------------------------------------------
  // Inicio.
  // ---------------------------------------------------------------------------------------------
  RT.applyAll(document.body);
  setupTools();
  buildDeck();
  setupDrag();
  applyOpts();
  Neon.scan(document.body);
  tickClock();
  setInterval(tickClock, 1000);
  $('#arc-fg').setAttribute('stroke-dasharray', (2 * Math.PI * 48 * 11 / 13).toFixed(2) + ' 1000');
  new ResizeObserver(updateScale).observe(screenEl);
  window.addEventListener('resize', fitDevice);
  // La imagen del boceto cambia el ancho disponible al cargar.
  $('#ref img').addEventListener('load', fitDevice);
  requestAnimationFrame(animate);

  // Enlace directo a una pantalla: ?pantalla=partida|ajustes|proximamente|pausa|gameover|resumen
  // y ?dispositivo=iphone|android|16x9|ipad (para compartir o revisar un caso puntual).
  if (params.get('dispositivo') && DEVICES[params.get('dispositivo')]) {
    opts.device = params.get('dispositivo');
    $('#opt-device').value = opts.device;
    applyOpts();
  }
  const direct = params.get('pantalla');
  const inGame = function (then) { startGame(selectedIndex(planets())); setTimeout(then, 400); };
  const fast = function (id) { const el = $('#' + id); el._openedAt = -1e9; el.classList.add('ready'); };
  if (direct === 'ajustes') { refreshSettings(); openPanel('p-settings'); }
  else if (direct === 'proximamente') openSoon('tecnologias');
  else if (direct === 'partida') inGame(function () {});
  else if (direct === 'pausa') inGame(pauseGame);
  else if (direct === 'gameover') inGame(function () { die(); fast('p-gameover'); });
  else if (direct === 'resumen') inGame(function () { game.score = 12400; game.enemies = 9; win(); fast('p-summary'); });
})();
