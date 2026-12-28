// Formas neón equivalentes a NeonShapeGraphic (UI/NeonShapeGraphic.cs): contorno de `thickness` más un halo
// de `glow` a cada lado, con el halo y medio trazo dentro del rect. Sin blur ni sprites, igual que en Unity.
//
// Uso: <div class="neon" data-shape="circulo" data-color="cian" data-thickness="6" data-glow="8"></div>
//   data-shape      circulo | triangulo | rombo | rect | cristal | roca (roca: contorno irregular de cometa, solo maqueta)
//   data-color      nombre de la paleta o color CSS
//   data-thickness  ancho del trazo en unidades de 1080 (defecto 6)
//   data-glow       ancho del halo (defecto 8; 0 = sin halo)
//   data-stretch    círculo, triángulo y rombo ocupan el rect en vez de inscribirse en su círculo
//   data-shoulder   cristal: altura de los hombros (defecto 0.45)
//   data-fill       opacidad de un relleno (no existe en NeonShapeGraphic: en Unity va una Image detrás)
//   data-fillcolor  color del relleno (defecto: el del contorno)
//   data-seed       roca: semilla de la forma
(function () {
  'use strict';

  // Colores del juego: ShipController, AmmoPickup, Asteroid, Mothership, LargeComet, EnemyShip, Projectile.
  const PALETA = {
    cian: '#33FFFF',
    ambar: '#FFB800',
    magenta: '#FF33D9',
    verde: '#4DFF73',
    violeta: '#8C73FF',
    rojo: '#FF521F',
    amarillo: '#FFE626',
    azul: '#4D8BFF',
    gris: '#8A93A6',
    bloqueado: '#4A5060',
    fondo: '#05050A',
    blanco: '#FFFFFF',
  };
  const NS = 'http://www.w3.org/2000/svg';

  function color(c) { return PALETA[c] || c || PALETA.cian; }
  function num(v, d) { return v === undefined || v === '' ? d : +v; }
  function unit() {
    const s = document.getElementById('screen');
    return s ? s.clientWidth / 1080 : 1;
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

  function points(shape, w, h, inset, stretch, shoulder, seed) {
    let ex = w / 2 - inset, ey = h / 2 - inset;
    if (ex <= 0 || ey <= 0) return null;
    if (!stretch && shape !== 'rect' && shape !== 'cristal') ex = ey = Math.min(ex, ey);
    const cx = w / 2, cy = h / 2;
    const P = function (x, y) { return [cx + x * ex, cy - y * ey]; }; // y hacia arriba, como en Unity
    if (shape === 'rect') return [P(1, 1), P(-1, 1), P(-1, -1), P(1, -1)];
    if (shape === 'cristal') return [P(0, 1), P(-1, shoulder), P(-1, -shoulder), P(0, -1), P(1, -shoulder), P(1, shoulder)];
    if (shape === 'roca') {
      // Como AsteroidShape.Build: 8–12 vértices, ángulo con jitter, radio al azar.
      const rnd = random(seed);
      const count = 8 + Math.floor(rnd() * 5);
      const pts = [];
      for (let i = 0; i < count; i++) {
        const angle = (i + (rnd() - 0.5) * 0.8) * 2 * Math.PI / count;
        const r = 0.6 + rnd() * 0.4;
        pts.push(P(Math.cos(angle) * r, Math.sin(angle) * r));
      }
      return pts;
    }
    const sides = shape === 'rombo' ? 4 : shape === 'triangulo' ? 3 : 64;
    const pts = [];
    for (let i = 0; i < sides; i++) {
      const angle = Math.PI / 2 + i * 2 * Math.PI / sides;
      pts.push(P(Math.cos(angle), Math.sin(angle)));
    }
    return pts;
  }

  function render(el) {
    let svg = el.firstElementChild;
    if (!svg || !svg.classList || !svg.classList.contains('neon-svg')) {
      svg = document.createElementNS(NS, 'svg');
      svg.setAttribute('class', 'neon-svg');
      svg.setAttribute('aria-hidden', 'true');
      el.insertBefore(svg, el.firstChild);
    }
    const w = el.clientWidth, h = el.clientHeight;
    if (!w || !h) return;
    const d = el.dataset, k = unit();
    const t = num(d.thickness, 6) * k, g = num(d.glow, 8) * k;
    const pts = points(d.shape || 'circulo', w, h, t / 2 + g, d.stretch !== undefined, num(d.shoulder, 0.45), num(d.seed, 1));
    svg.setAttribute('viewBox', '0 0 ' + w + ' ' + h);
    if (!pts) { svg.innerHTML = ''; return; }
    const path = 'M' + pts.map(function (p) { return p[0].toFixed(2) + ',' + p[1].toFixed(2); }).join('L') + 'Z';
    const c = color(d.color);
    const stroke = function (width, alpha) {
      return '<path d="' + path + '" fill="none" stroke="' + c + '" stroke-opacity="' + alpha + '" stroke-width="' +
        width.toFixed(2) + '" stroke-linejoin="miter" stroke-miterlimit="10"/>';
    };
    let html = '';
    if (d.fill) html += '<path d="' + path + '" fill="' + color(d.fillcolor || d.color) + '" fill-opacity="' + d.fill + '"/>';
    // El halo de NeonShapeGraphic es un degradé de color sólido a transparente: tres trazos lo aproximan.
    if (g > 0) html += stroke(t + 2 * g, 0.12) + stroke(t + 1.2 * g, 0.22) + stroke(t + 0.5 * g, 0.4);
    html += stroke(t, 1);
    svg.innerHTML = html;
  }

  const observer = new ResizeObserver(function (entries) {
    entries.forEach(function (e) { render(e.target); });
  });

  function scan(root) {
    const list = root.classList && root.classList.contains('neon') ? [root] : [];
    root.querySelectorAll('.neon').forEach(function (el) { list.push(el); });
    list.forEach(function (el) {
      if (!el._neon) { el._neon = true; observer.observe(el); }
      render(el);
    });
  }

  function renderAll() { document.querySelectorAll('.neon').forEach(render); }

  window.Neon = { scan: scan, render: render, renderAll: renderAll, color: color, PALETA: PALETA };
})();
