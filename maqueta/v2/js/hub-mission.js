// HUB 1 · Misión: grilla holográfica, órbitas y planetas (bloqueado / disponible / completado / elegido).
// El dibujo va en un canvas; los botones, textos e íconos son DOM con data-rt (RectTransform).
(function () {
  'use strict';

  const COLOR = {
    abismo: '8,8,10', bruma: '30,36,42', acero: '62,75,90',
    orbitaLejos: '112,146,178', reticula: '128,164,196', particula: '176,204,226',
    contorno: '178,206,228', orbitaCerca: '196,214,228', malla: '196,216,236', blanco: '232,242,250',
    naranja: '224,146,47', verde: '57,255,136',
  };
  const rgba = function (c, a) { return 'rgba(' + COLOR[c] + ',' + a + ')'; };

  // Centro del sistema y radios de órbita: fracciones del HUB (en Unity, anchors). angle en grados, antihorario.
  const CENTER = [0.5, 0.46];
  const PLANETS = [
    { id: 'korva', name: 'KORVA', orbit: [0.16, 0.14], angle: 215, size: 96,  fit: 0.125, points: 520, tilt: 0.3 },
    { id: 'talos', name: 'TALOS', orbit: [0.27, 0.24], angle: 48,  size: 128, fit: 0.165, points: 800, tilt: -0.4 },
    { id: 'veya',  name: 'VEYA',  orbit: [0.37, 0.33], angle: 150, size: 144, fit: 0.185, points: 900, tilt: 0.5 },
    { id: 'neris', name: 'NERIS', orbit: [0.45, 0.4],  angle: -33, size: 112, fit: 0.145, points: 640, tilt: -0.2 },
  ];
  const STATE_TEXT = { completado: 'COMPLETADO', disponible: 'DISPONIBLE', bloqueado: 'BLOQUEADO' };

  // Grilla de la referencia: línea fina cada CELL y línea marcada cada MAJOR celdas (unidades de 1080).
  const CELL = 50, MAJOR = 3;

  // Tiempos de la carga, en segundos desde que arranca el HUB.
  const T_GRID = 0.4, T_ORBIT = 0.8, T_PLANET = 1.2;

  const body = document.querySelector('#hub-mission .hub-body');
  const canvas = body.querySelector('canvas');
  const ctx = canvas.getContext('2d');
  const info = body.querySelector('#mission-info');
  const reduced = matchMedia('(prefers-reduced-motion: reduce)').matches;

  // ---------- Progreso de prueba: cada planeta se desbloquea al completar el anterior ----------
  const SAVE_KEY = 'navesshooter.maqueta.v2.mision';
  let save = { done: 1, selected: 1 };
  try {
    const s = JSON.parse(localStorage.getItem(SAVE_KEY));
    if (s && s.done >= 0 && s.done <= PLANETS.length && s.selected >= 0 && s.selected < PLANETS.length) save = s;
  } catch (e) { /* progreso por defecto */ }

  function stateOf(i) { return i < save.done ? 'completado' : i === save.done ? 'disponible' : 'bloqueado'; }

  function random(seed) {
    let a = seed >>> 0;
    return function () {
      a = (a * 1664525 + 1013904223) >>> 0;
      return a / 4294967296;
    };
  }

  // ---------- Planetas ----------
  PLANETS.forEach(function (p, i) {
    const a = p.angle * Math.PI / 180;
    p.x = CENTER[0] + p.orbit[0] * Math.cos(a);
    p.y = CENTER[1] + p.orbit[1] * Math.sin(a);

    // Puntos repartidos en la esfera (espiral de Fibonacci) y red de conexiones entre algunos vecinos.
    const rnd = random(i + 11);
    p.dots = [];
    for (let n = 0; n < p.points; n++) {
      const y = 1 - 2 * (n + 0.5) / p.points, r = Math.sqrt(1 - y * y), t = n * 2.39996;
      p.dots.push({ x: r * Math.cos(t), y: y, z: r * Math.sin(t), s: 0.5 + rnd() * rnd() * 1.6 });
    }
    p.links = [];
    for (let n = 0; n < 80; n++) {
      const from = Math.floor(rnd() * p.points);
      const to = from + [21, 34, 55][Math.floor(rnd() * 3)];
      if (to < p.points) p.links.push([from, to]);
    }

    const el = document.createElement('button');
    el.type = 'button';
    el.dataset.rt = 'a=' + p.x.toFixed(4) + ',' + p.y.toFixed(4) + ' size=' + p.size + ',' + p.size + ' fit=' + p.fit;
    el.style.setProperty('--i', i);
    el.innerHTML =
      '<svg class="lock" viewBox="-12 -12 24 24" aria-hidden="true"><rect x="-7" y="-1" width="14" height="10" rx="1.5"/><path d="M-4.2-1v-3.6a4.2 4.2 0 0 1 8.4 0v3.6"/></svg>' +
      '<svg class="check" viewBox="-12 -12 24 24" aria-hidden="true"><circle r="10.5"/><path d="M-5 .4-1.4 4 5.2-3.6"/></svg>' +
      '<span class="label"><b>' + p.name + '</b><span></span></span>';
    el.addEventListener('click', function () { select(i); });
    body.appendChild(el);
    p.el = el;
  });

  function update() {
    PLANETS.forEach(function (p, i) {
      const st = stateOf(i);
      p.el.className = 'planet ' + st + (i === save.selected ? ' selected' : '');
      p.el.querySelector('.label span').textContent = STATE_TEXT[st];
      p.el.setAttribute('aria-pressed', i === save.selected);
    });
    body.querySelector('#mission-count').textContent = save.done + '/' + PLANETS.length;
    showInfo('MISIÓN: ' + PLANETS[save.selected].name, false);
    localStorage.setItem(SAVE_KEY, JSON.stringify(save));
    document.dispatchEvent(new Event('mission-progress'));
    if (reduced) draw(performance.now());
  }

  let infoTimer = 0;
  function showInfo(text, warning) {
    clearTimeout(infoTimer);
    info.textContent = text;
    info.classList.toggle('warning', warning);
  }

  function select(i) {
    if (stateOf(i) === 'bloqueado') {
      const icon = PLANETS[i].el.querySelector('.lock');
      icon.classList.remove('shake');
      void icon.getBoundingClientRect(); // reinicia la animación CSS
      icon.classList.add('shake');
      showInfo('COMPLETÁ ' + PLANETS[i - 1].name + ' PRIMERO', true);
      infoTimer = setTimeout(update, 2200);
      return;
    }
    save.selected = i;
    update();
  }

  // ---------- Grilla: se dibuja una vez por tamaño, en versión normal y encendida ----------
  let W = 0, H = 0, k = 1, dpr = 1, grid = null, gridBright = null, nodes = [];

  function buildGrid(boost) {
    const c = document.createElement('canvas');
    c.width = canvas.width;
    c.height = canvas.height;
    const g = c.getContext('2d');
    g.scale(dpr, dpr);
    const step = CELL * k, nx = Math.ceil(W / 2 / step), ny = Math.ceil(H / 2 / step);
    const line = function (x, y, w, h, a) { g.fillStyle = rgba('reticula', Math.min(1, a * boost)); g.fillRect(x, y, w, h); };

    // Manchas de luz tenues detrás de la trama.
    const rnd = random(5);
    for (let i = 0; i < 9; i++) {
      const x = W / 2 + Math.round((rnd() * 2 - 1) * nx) * step, y = H / 2 + Math.round((rnd() * 2 - 1) * ny) * step;
      const r = (110 + rnd() * 90) * k, rg = g.createRadialGradient(x, y, 0, x, y, r);
      rg.addColorStop(0, rgba('orbitaLejos', 0.13));
      rg.addColorStop(1, rgba('orbitaLejos', 0));
      g.fillStyle = rg;
      g.fillRect(x - r, y - r, 2 * r, 2 * r);
    }
    for (let i = -nx; i <= nx; i++) {
      const major = i % MAJOR === 0, w = (major ? 2 : 1.5) * k;
      line(W / 2 + i * step - w / 2, 0, w, H, major ? 0.36 : 0.11);
    }
    for (let j = -ny; j <= ny; j++) {
      const major = j % MAJOR === 0, w = (major ? 2 : 1.5) * k;
      line(0, H / 2 + j * step - w / 2, W, w, major ? 0.36 : 0.11);
    }
    // Cruces en cada intersección; rombo en las principales.
    nodes = [];
    for (let i = -nx; i <= nx; i++) {
      for (let j = -ny; j <= ny; j++) {
        const x = W / 2 + i * step, y = H / 2 + j * step;
        const mi = i % MAJOR === 0, mj = j % MAJOR === 0, a = mi && mj ? 0.8 : mi || mj ? 0.55 : 0.32;
        const l = (mi && mj ? 9 : 7) * k, w = 2 * k;
        g.fillStyle = rgba('malla', Math.min(1, a * boost));
        g.fillRect(x - l, y - w / 2, 2 * l, w);
        g.fillRect(x - w / 2, y - l, w, 2 * l);
        if (mi && mj) {
          const r = 5 * k;
          g.beginPath();
          g.moveTo(x, y - r); g.lineTo(x + r, y); g.lineTo(x, y + r); g.lineTo(x - r, y);
          g.closePath();
          g.fill();
          nodes.push([x, y]);
        }
      }
    }
    return c;
  }

  function layout() {
    W = body.clientWidth;
    H = body.clientHeight;
    if (!W || !H) return;
    k = document.getElementById('screen').clientWidth / 1080;
    dpr = Math.min(window.devicePixelRatio || 1, 2);
    canvas.width = Math.round(W * dpr);
    canvas.height = Math.round(H * dpr);
    PLANETS.forEach(function (p) { p.r = p.el.offsetWidth / 2; });
    grid = buildGrid(1);
    gridBright = buildGrid(2.4);
    draw(performance.now());
  }

  // ---------- Dibujo por cuadro ----------
  const clamp = function (v) { return Math.max(0, Math.min(1, v)); };
  const ease = function (v) { v = clamp(v); return 1 - Math.pow(1 - v, 3); };
  let startAt = Infinity, slow = 1;

  function drawGrid(t, time) {
    const far = Math.hypot(W, H) / 2, wave = clamp((t - T_GRID) / 0.9) * (far + 160 * k);
    if (wave <= 0) return;
    ctx.save();
    ctx.beginPath();
    ctx.arc(W / 2, H / 2, wave, 0, 7);
    ctx.clip();
    ctx.drawImage(grid, 0, 0, W, H);
    ctx.restore();
    if (wave < far + 160 * k) { // frente encendido que recorre la grilla
      ctx.save();
      ctx.beginPath();
      ctx.arc(W / 2, H / 2, wave, 0, 7);
      ctx.arc(W / 2, H / 2, Math.max(0, wave - 130 * k), 0, 7, true);
      ctx.clip();
      ctx.drawImage(gridBright, 0, 0, W, H);
      ctx.restore();
      return;
    }
    nodes.forEach(function (n, i) { // titileo de algunos nodos
      const a = Math.pow(Math.max(0, Math.sin(time * 0.7 + i * 2.4)), 12);
      if (a < 0.02) return;
      ctx.fillStyle = rgba('blanco', a * 0.25);
      ctx.beginPath(); ctx.arc(n[0], n[1], 11 * k, 0, 7); ctx.fill();
      ctx.fillStyle = rgba('blanco', a);
      ctx.beginPath(); ctx.arc(n[0], n[1], 3.5 * k, 0, 7); ctx.fill();
    });
  }

  function drawOrbit(p, i, t, time) {
    const progress = ease((t - T_ORBIT - i * 0.12) / 0.7);
    if (progress <= 0) return;
    const cx = CENTER[0] * W, cy = (1 - CENTER[1]) * H, rx = p.orbit[0] * W, ry = p.orbit[1] * H;
    const from = -p.angle * Math.PI / 180, locked = stateOf(i) === 'bloqueado', selected = i === save.selected;
    const arc = function (width, style) {
      ctx.beginPath();
      ctx.ellipse(cx, cy, rx, ry, 0, from, from + progress * 2 * Math.PI);
      ctx.lineWidth = width * k;
      ctx.strokeStyle = style;
      ctx.stroke();
    };
    // Lejos (arriba) más apagada que cerca (abajo), como en la imagen de fondo.
    const grad = ctx.createLinearGradient(0, cy - ry, 0, cy + ry);
    if (selected) {
      grad.addColorStop(0, rgba('naranja', 0.55));
      grad.addColorStop(1, rgba('naranja', 1));
      arc(12, rgba('naranja', 0.13));
    } else {
      grad.addColorStop(0, rgba('orbitaLejos', locked ? 0.4 : 0.65));
      grad.addColorStop(1, rgba('orbitaCerca', locked ? 0.45 : 0.95));
    }
    if (locked) ctx.setLineDash([10 * k, 12 * k]);
    arc(selected ? 4 : 3, grad);
    ctx.setLineDash([]);

    if (!locked && progress === 1 && !reduced) { // pulso que recorre las órbitas desbloqueadas
      const a = from + time * (0.5 - i * 0.07);
      for (let n = 0; n < 9; n++) {
        const b = a - n * 0.03;
        ctx.fillStyle = rgba(selected ? 'naranja' : 'blanco', (1 - n / 9) * 0.9);
        ctx.beginPath();
        ctx.arc(cx + rx * Math.cos(b), cy + ry * Math.sin(b), (5 - n * 0.4) * k, 0, 7);
        ctx.fill();
      }
    }
  }

  function drawStar(t, time) {
    const s = ease((t - T_ORBIT + 0.2) / 0.5);
    if (s <= 0) return;
    const x = CENTER[0] * W, y = (1 - CENTER[1]) * H, r = 58 * k * s * (1 + 0.05 * Math.sin(time * 1.7));
    const g = ctx.createRadialGradient(x, y, 0, x, y, r);
    g.addColorStop(0, rgba('blanco', 1));
    g.addColorStop(0.22, rgba('blanco', 0.9));
    g.addColorStop(0.4, rgba('particula', 0.35));
    g.addColorStop(1, rgba('particula', 0));
    ctx.fillStyle = g;
    ctx.beginPath(); ctx.arc(x, y, r, 0, 7); ctx.fill();
  }

  function drawPlanet(p, i, t, time) {
    const s = ease((t - T_PLANET - i * 0.15) / 0.45);
    if (s <= 0) return;
    const st = stateOf(i), locked = st === 'bloqueado', selected = i === save.selected;
    const x = p.x * W, y = (1 - p.y) * H, r = p.r * s;
    ctx.save();
    ctx.translate(x, y);

    if (!locked) { // atmósfera
      const c = selected ? 'naranja' : st === 'completado' ? 'verde' : 'contorno';
      const halo = ctx.createRadialGradient(0, 0, r * 0.9, 0, 0, r * 1.5);
      halo.addColorStop(0, rgba(c, 0.32));
      halo.addColorStop(1, rgba(c, 0));
      ctx.fillStyle = halo;
      ctx.beginPath(); ctx.arc(0, 0, r * 1.5, 0, 7); ctx.fill();
    }
    const base = ctx.createRadialGradient(-r * 0.3, -r * 0.5, 0, 0, 0, r);
    base.addColorStop(0, rgba(locked ? 'bruma' : 'acero', 1));
    base.addColorStop(1, rgba('abismo', 1));
    ctx.fillStyle = base;
    ctx.beginPath(); ctx.arc(0, 0, r, 0, 7); ctx.fill();

    // Esfera de partículas: gira si está desbloqueada; quieta y apagada si no.
    const yaw = locked || reduced ? i : i + time * 0.22, cy = Math.cos(yaw), sy = Math.sin(yaw);
    const ct = Math.cos(p.tilt), st2 = Math.sin(p.tilt);
    const pts = p.dots.map(function (d) {
      const px = d.x * cy + d.z * sy, z = d.z * cy - d.x * sy;
      return [px * ct - d.y * st2, px * st2 + d.y * ct, z];
    });
    const dim = locked ? 0.3 : 1;
    ctx.lineWidth = 1.2 * k;
    p.links.forEach(function (l) {
      const a = pts[l[0]], b = pts[l[1]];
      if (a[2] < 0.1 || b[2] < 0.1) return;
      ctx.strokeStyle = rgba('reticula', 0.5 * dim);
      ctx.beginPath(); ctx.moveTo(a[0] * r, a[1] * r); ctx.lineTo(b[0] * r, b[1] * r); ctx.stroke();
    });
    pts.forEach(function (q, n) {
      if (q[2] < 0) return;
      const light = clamp(0.6 - q[1] * 0.6 - q[0] * 0.2), size = p.dots[n].s * 2 * k;
      ctx.fillStyle = rgba(size > 3 * k ? 'blanco' : 'particula', (0.25 + 0.75 * light) * dim);
      ctx.fillRect(q[0] * r - size / 2, q[1] * r - size / 2, size, size);
    });

    if (selected) { // onda de energía
      ctx.strokeStyle = rgba('blanco', 0.9);
      ctx.lineWidth = 2 * k;
      ctx.beginPath();
      for (let n = 0; n <= 40; n++) {
        const u = n / 20 - 1, amp = (1 - u * u) * r * 0.13;
        ctx.lineTo(u * r, amp * (Math.sin(u * 11 + time * 2.4) + 0.5 * Math.sin(u * 23 - time * 3.1)));
      }
      ctx.stroke();
    }
    ctx.strokeStyle = locked ? rgba('orbitaLejos', 0.5) : rgba(st === 'completado' ? 'verde' : 'contorno', 0.95);
    ctx.lineWidth = (locked ? 2 : 3.5) * k;
    ctx.beginPath(); ctx.arc(0, 0, r, 0, 7); ctx.stroke();

    if (selected) { // mira naranja: cuatro arcos que giran
      ctx.rotate(reduced ? 0.4 : time * 0.35);
      const m = r + (16 + 2.5 * Math.sin(time * 3)) * k;
      [[14, 0.18], [4.5, 1]].forEach(function (pass) {
        ctx.lineWidth = pass[0] * k;
        ctx.strokeStyle = rgba('naranja', pass[1]);
        for (let n = 0; n < 4; n++) {
          ctx.beginPath(); ctx.arc(0, 0, m, n * Math.PI / 2 + 0.25, (n + 1) * Math.PI / 2 - 0.25); ctx.stroke();
        }
      });
    }
    ctx.restore();
  }

  function draw(now) {
    if (!grid) return;
    const t = reduced ? 99 : (now - startAt) / 1000 / slow, time = reduced ? 0 : now / 1000;
    ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
    ctx.clearRect(0, 0, W, H);
    drawGrid(t, time);
    PLANETS.forEach(function (p, i) { if (i !== save.selected) drawOrbit(p, i, t, time); });
    drawOrbit(PLANETS[save.selected], save.selected, t, time);
    drawStar(t, time);
    PLANETS.forEach(function (p, i) { drawPlanet(p, i, t, time); });
  }

  function loop(now) { draw(now); requestAnimationFrame(loop); }

  window.HubMission = {
    // delay en segundos, igual que --d; slowFactor = cámara lenta.
    play: function (delay, slowFactor) {
      slow = slowFactor;
      startAt = performance.now() + delay * slow * 1000;
    },
    selected: function () { return save.selected; },
    selectedName: function () { return PLANETS[save.selected].name; },
    unlocked: function () { return Math.min(save.done + 1, PLANETS.length); },
    choose: select,
    done: function () { return save.done; },
    nameOf: function (i) { return PLANETS[i].name; },
    setProgress: function (done) {
      save = { done: done, selected: Math.min(done, PLANETS.length - 1) };
      update();
    },
    init: function () {
      update();
      new ResizeObserver(layout).observe(body);
      if (!reduced) requestAnimationFrame(loop);
    },
  };
})();
