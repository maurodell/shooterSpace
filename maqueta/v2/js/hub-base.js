// HUB 2 · Base. Arriba, carrusel de componentes tecnológicos que se compran para mejorar la nave.
// Abajo, la nave elegida (ship-view.js): los minerales son compartidos y las mejoras son de cada nave. El carrusel se mueve solo arrastrando: en Unity, ScrollRect horizontal
// (Elastic + Inertia) con ajuste a la tarjeta más cercana.
(function () {
  'use strict';

  const ROMAN = ['0', 'I', 'II', 'III', 'IV', 'V'];
  // base = valores de fábrica sobre 10; caps = nivel máximo de cada componente en esa nave. Valores de prueba.
  const SHIPS = [
    { id: 'interceptor', name: 'INTERCEPTOR', role: 'RÁPIDA', base: { speed: 6, armor: 2, attack: 4 },
      caps: { motor: 5, canon: 3, cargador: 3, blindaje: 1, iman: 5, escudo: 2, reciclador: 3 } },
    { id: 'fragata', name: 'FRAGATA', role: 'EQUILIBRADA', base: { speed: 4, armor: 4, attack: 4 },
      caps: { motor: 3, canon: 3, cargador: 3, blindaje: 3, iman: 3, escudo: 3, reciclador: 3 } },
    { id: 'acorazado', name: 'ACORAZADO', role: 'RESISTENTE', base: { speed: 2, armor: 6, attack: 5 },
      caps: { motor: 2, canon: 5, cargador: 4, blindaje: 5, iman: 2, escudo: 5, reciclador: 3 } },
  ];
  // Cuánto suma cada nivel de un componente a las barras de la nave.
  const STATS = [
    { id: 'speed', name: 'VELOCIDAD', from: { motor: 0.8 } },
    { id: 'armor', name: 'RESISTENCIA', from: { blindaje: 0.5, escudo: 0.3 } },
    { id: 'attack', name: 'ATAQUE', from: { canon: 0.5, cargador: 0.3 } },
  ];
  // planets = planetas completados para habilitarlo. Precios y porcentajes de prueba.
  const TECHS = [
    { id: 'motor', name: 'MOTOR', planets: 0, cost: 120, effect: '+10% de velocidad de la nave',
      icon: '<path d="M8 4h8l2 8H6zM9 12l-1 4h8l-1-4M10 19v2M14 19v2M12 18.5v4"/>' },
    { id: 'canon', name: 'CAÑÓN', planets: 0, cost: 150, effect: '+15% de cadencia de disparo',
      icon: '<path d="M10 3h4v9h-4zM7 12h10v5H7zM5 17h14v4H5zM12 5v4"/>' },
    { id: 'cargador', name: 'CARGADOR', planets: 0, cost: 100, effect: '+10 de munición máxima',
      icon: '<path d="M7 3l3 3v10l-3 4-3-4V6zM17 3l3 3v10l-3 4-3-4V6zM4 11h6M14 11h6"/>' },
    { id: 'blindaje', name: 'BLINDAJE', planets: 1, cost: 220, effect: '+1 punto de vida',
      icon: '<path d="M12 2l8 3v7c0 5-4 8-8 10-4-2-8-5-8-10V5zM12 7v9M8 11.5h8"/>' },
    { id: 'iman', name: 'IMÁN', planets: 1, cost: 180, effect: '+25% de alcance para atraer cristales',
      icon: '<path d="M5 4h4v9a3 3 0 0 0 6 0V4h4v9a7 7 0 0 1-14 0zM5 8h4M15 8h4"/>' },
    { id: 'escudo', name: 'ESCUDO', planets: 2, cost: 300, effect: '+0,5 s de protección después de un golpe',
      icon: '<path d="M12 7l4 9-4-2-4 2zM3.5 15A9 9 0 1 1 20.5 15M7 20.5a9 9 0 0 0 10 0"/>' },
    { id: 'reciclador', name: 'RECICLADOR', planets: 3, cost: 350, effect: '+20% de velocidad de recarga pasiva',
      icon: '<path d="M4 10a8 8 0 0 1 14-3l2 2M20 4v5h-5M20 14a8 8 0 0 1-14 3l-2-2M4 20v-5h5M12 8l2 2v4l-2 2-2-2v-4z"/>' },
  ];
  const CRYSTAL = '<svg class="crystal" viewBox="0 0 10 16" aria-hidden="true"><path d="M5 1 9 4.6v6.8L5 15 1 11.4V4.6Z"/></svg>';
  const LOCK = '<svg class="tech-lock" viewBox="-12 -12 24 24" aria-hidden="true"><rect x="-7" y="-1" width="14" height="10" rx="1.5"/><path d="M-4.2-1v-3.6a4.2 4.2 0 0 1 8.4 0v3.6"/></svg>';
  const icon = function (t) { return '<svg class="tech-icon" viewBox="0 0 24 24" aria-hidden="true">' + t.icon + '</svg>'; };

  const $ = function (s) { return document.querySelector(s); };
  const screenEl = $('#screen'), view = $('#tech-carousel'), track = $('#tech-track'), message = $('#tech-message');
  const reduced = matchMedia('(prefers-reduced-motion: reduce)').matches;

  // ---------- Datos de prueba ----------
  const SAVE_KEY = 'navesshooter.maqueta.v2.base';
  const START_MINERALS = 500;
  let save = { minerals: START_MINERALS, ship: 1, fleet: { interceptor: {}, fragata: { motor: 1 }, acorazado: {} } };
  try {
    const s = JSON.parse(localStorage.getItem(SAVE_KEY));
    if (s && s.minerals >= 0 && s.fleet && SHIPS[s.ship]) save = s;
  } catch (e) { /* datos por defecto */ }

  const ship = function () { return SHIPS[save.ship]; };
  const capOf = function (t) { return ship().caps[t.id]; };
  const levelOf = function (t) { return Math.min(capOf(t), save.fleet[ship().id][t.id] || 0); };
  const costOf = function (t) { return t.cost * (levelOf(t) + 1); };
  const locked = function (t) { return HubMission.done() < t.planets; };

  // ---------- Tarjetas ----------
  TECHS.forEach(function (t, i) {
    const el = document.createElement('button');
    el.type = 'button';
    el.style.setProperty('--i', i);
    el.addEventListener('click', function () { choose(t); });
    el.addEventListener('focus', function () { if (el.matches(':focus-visible')) reveal(i); });
    track.appendChild(el);
    t.el = el;
  });

  function update() {
    TECHS.forEach(function (t) {
      const lv = levelOf(t), lock = locked(t), cap = capOf(t), max = lv === cap;
      t.el.className = 'tech' + (lock ? ' locked' : max ? ' max' : save.minerals < costOf(t) ? ' poor' : '');
      let pips = '';
      for (let n = 0; n < cap; n++) pips += '<i' + (n < lv ? ' class="on"' : '') + '></i>';
      t.el.innerHTML = '<span class="tech-pips">' + pips + '</span>' + (lock ? LOCK : icon(t)) +
        '<b>' + t.name + '</b><span class="tech-price">' +
        (lock ? HubMission.nameOf(t.planets - 1) : max ? 'MÁXIMO' : CRYSTAL + costOf(t)) + '</span>';
      t.el.setAttribute('aria-label', t.name + ', nivel ' + lv + ' de ' + cap + ', ' +
        (lock ? 'bloqueado: completá ' + HubMission.nameOf(t.planets - 1) : max ? 'nivel máximo' : 'cuesta ' + costOf(t) + ' minerales'));
    });
    updateShip();
    $('#tech-balance').innerHTML = CRYSTAL + save.minerals;
    localStorage.setItem(SAVE_KEY, JSON.stringify(save));
  }

  function updateShip() {
    const s = ship();
    let owned = 0, total = 0;
    TECHS.forEach(function (t) { owned += levelOf(t); total += capOf(t); });
    $('#ship-name').innerHTML = s.name + ' <small>' + s.role + '</small>';
    $('#ship-upgrades').textContent = 'MEJORAS ' + owned + '/' + total;
    // Barra: valor de fábrica, lo sumado con mejoras (verde) y hasta dónde puede llegar (tenue).
    $('#ship-stats').innerHTML = STATS.map(function (st) {
      let now = s.base[st.id], top = now;
      TECHS.forEach(function (t) {
        const gain = st.from[t.id] || 0;
        now += gain * levelOf(t);
        top += gain * capOf(t);
      });
      const bar = function (name, v) { return '<i class="' + name + '" style="width:' + v * 10 + '%"></i>'; };
      return '<div class="stat"><span>' + st.name + '</span><div class="bar">' + bar('top', top) + bar('now', now) + bar('base', s.base[st.id]) + '</div></div>';
    }).join('');
  }

  function selectShip(i) {
    save.ship = i;
    update();
    track.classList.remove('swap');
    void track.offsetWidth; // reinicia la animación CSS
    track.classList.add('swap');
  }

  let messageTimer = 0;
  function say(text) {
    clearTimeout(messageTimer);
    message.textContent = text;
    message.classList.add('notice');
    messageTimer = setTimeout(function () { message.textContent = 'TECNOLOGÍAS'; message.classList.remove('notice'); }, 2200);
  }

  function choose(t) {
    if (locked(t)) {
      const lock = t.el.querySelector('.tech-lock');
      lock.classList.remove('shake');
      void lock.getBoundingClientRect(); // reinicia la animación CSS
      lock.classList.add('shake');
      say('COMPLETÁ ' + HubMission.nameOf(t.planets - 1) + ' PARA HABILITAR');
    } else if (levelOf(t) === capOf(t)) say(t.name + ' AL MÁXIMO EN ESTA NAVE');
    else openPanel(t);
  }

  // ---------- Panel de compra ----------
  const popup = createPopup($('#p-buy')), buy = $('#buy-ok');
  let current = null;

  function openPanel(t) {
    current = t;
    const lv = levelOf(t), missing = costOf(t) - save.minerals;
    $('#buy-icon').innerHTML = icon(t);
    $('#buy-name').textContent = t.name;
    $('#buy-level').textContent = lv ? 'NIVEL ' + ROMAN[lv] + ' › ' + ROMAN[lv + 1] : 'NIVEL ' + ROMAN[1];
    $('#buy-effect').textContent = t.effect;
    buy.disabled = missing > 0;
    buy.innerHTML = missing > 0 ? 'FALTAN ' + CRYSTAL + missing : 'COMPRAR ' + CRYSTAL + costOf(t);
    popup.open(t.el, missing > 0 ? $('#buy-cancel') : buy);
  }
  buy.addEventListener('click', function () {
    const t = current;
    if (!popup.isOpen() || save.minerals < costOf(t)) return; // un segundo toque mientras se cierra no compra otra vez
    save.minerals -= costOf(t);
    save.fleet[ship().id][t.id] = levelOf(t) + 1;
    update();
    const text = t.name + ' ' + ROMAN[levelOf(t)] + ' INSTALADO';
    popup.close(function () { // con el panel cerrado, para que se vea el destello
      t.el.classList.add('bought');
      ShipView.flash();
      say(text);
    });
  });
  $('#buy-cancel').addEventListener('click', function () { popup.close(); });

  // ---------- Arrastre. Posiciones en unidades de 1080, así no cambian al redimensionar ----------
  const CARD = 272, GAP = 18, PAD = 20, STRIDE = CARD + GAP;
  const DRAG_THRESHOLD = 12; // menos que esto es un toque
  const unit = function () { return screenEl.clientWidth / 1080; };
  const minX = function () { return Math.min(0, view.clientWidth / unit() - (TECHS.length * STRIDE - GAP + 2 * PAD)); };
  let x = 0, target = 0, velocity = 0, drag = null, raf = 0;

  function place() { track.style.transform = 'translateX(calc(' + x.toFixed(2) + ' * var(--px)))'; }
  // Tarjeta más cercana, o el final de la lista si queda más cerca.
  function snap(v) {
    const min = minX();
    v = Math.max(min, Math.min(0, v));
    const s = Math.max(min, Math.round(v / STRIDE) * STRIDE);
    return Math.abs(v - min) < Math.abs(v - s) ? min : s;
  }
  function moveTo(v) {
    target = v;
    cancelAnimationFrame(raf);
    if (reduced) { x = target; place(); return; }
    let last = performance.now();
    raf = requestAnimationFrame(function step(now) {
      const dt = Math.min(0.05, Math.max(0, (now - last) / 1000));
      last = now;
      x += (target - x) * (1 - Math.exp(-9 * dt));
      if (Math.abs(target - x) < 0.5) x = target; else raf = requestAnimationFrame(step);
      place();
    });
  }
  function reveal(i) {
    view.scrollLeft = 0; // el foco puede desplazar el contenedor por su cuenta
    const left = i * STRIDE, width = view.clientWidth / unit();
    if (left + x < 0) moveTo(snap(-left));
    else if (left + CARD + 2 * PAD + x > width) moveTo(Math.max(minX(), width - left - CARD - 2 * PAD));
  }

  view.addEventListener('pointerdown', function (e) {
    if (drag || e.button) return;
    cancelAnimationFrame(raf);
    velocity = 0;
    drag = { id: e.pointerId, startX: e.clientX, from: x, lastX: e.clientX, lastT: e.timeStamp, moved: false };
  });
  window.addEventListener('pointermove', function (e) {
    if (!drag || e.pointerId !== drag.id) return;
    const k = unit(), dx = (e.clientX - drag.startX) / k;
    if (!drag.moved) {
      if (Math.abs(dx) < DRAG_THRESHOLD) return;
      drag.moved = true;
      view.setPointerCapture(drag.id); // desde acá ninguna tarjeta recibe el click
      view.classList.add('dragging');
    }
    const dt = (e.timeStamp - drag.lastT) / 1000;
    if (dt > 0) velocity = velocity * 0.6 + (e.clientX - drag.lastX) / k / dt * 0.4;
    drag.lastX = e.clientX;
    drag.lastT = e.timeStamp;
    const min = minX();
    x = drag.from + dx;
    if (x > 0) x *= 0.35; else if (x < min) x = min + (x - min) * 0.35; // resistencia en los extremos
    place();
  });
  const end = function (e) {
    if (!drag || e.pointerId !== drag.id) return;
    if (e.timeStamp - drag.lastT > 80) velocity = 0; // soltó con el dedo quieto
    drag = null;
    view.classList.remove('dragging');
    moveTo(snap(x + velocity * 0.22));
  };
  window.addEventListener('pointerup', end);
  window.addEventListener('pointercancel', end);

  window.HubBase = {
    init: function () {
      update();
      document.addEventListener('mission-progress', update);
      ShipView.init({ zone: $('#ship-zone'), canvas: $('#ship-zone canvas'), ids: SHIPS.map(function (s) { return s.id; }), index: save.ship, onSelect: selectShip });
      new ResizeObserver(function () { if (!drag) { x = target = snap(target); place(); } }).observe(view);
    },
    shipName: function () { return ship().name; },
    setMinerals: function (n) { save.minerals = n; update(); },
    reset: function () { save = { minerals: START_MINERALS, ship: save.ship, fleet: { interceptor: {}, fragata: {}, acorazado: {} } }; update(); moveTo(0); },
  };
})();
