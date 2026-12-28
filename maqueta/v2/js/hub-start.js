// HUB 3 · Inicio rápido: botón START holográfico y botones de ajustes, ranking y misión temporal.
// START son capas planas (una por anillo) que giran en 2D a distinta velocidad. En Unity: una Image por capa,
// rotando en Z.
(function () {
  'use strict';

  const start = document.getElementById('start'), settings = document.getElementById('settings'), ranking = document.getElementById('ranking');
  const point = function (r, deg) {
    const a = deg * Math.PI / 180;
    return (r * Math.cos(a)).toFixed(2) + ',' + (r * Math.sin(a)).toFixed(2);
  };
  // Arcos [desde, hasta] en grados, en un solo path.
  const arcs = function (r, list) {
    return list.map(function (a) { return 'M' + point(r, a[0]) + 'A' + r + ',' + r + ' 0 ' + (a[1] - a[0] > 180 ? 1 : 0) + ' 1 ' + point(r, a[1]); }).join('');
  };
  const ticks = function (r1, r2, count) {
    let d = '';
    for (let i = 0; i < count; i++) d += 'M' + point(i % 6 ? r1 : r1 - 3, i * 360 / count) + 'L' + point(r2, i * 360 / count);
    return d;
  };
  // Trazo con halo hecho de trazos más anchos y transparentes, sin blur (igual que NeonShapeGraphic).
  const glow = function (d, cls, width) {
    return [[4, 0.08], [2.4, 0.16], [1, 1]].map(function (p) {
      return '<path class="' + cls + '" d="' + d + '" stroke-width="' + width * p[0] + '" opacity="' + p[1] + '"/>';
    }).join('');
  };
  const svg = function (content) { return '<svg viewBox="-100 -100 200 200" aria-hidden="true">' + content + '</svg>'; };
  const ring = function (name, content) { return '<span class="spin ' + name + '">' + svg(content) + '</span>'; };

  start.innerHTML =
    ring('ring-a', '<path class="ice" stroke-width="1.3" d="' + arcs(97, [[8, 62], [68, 84], [100, 170], [186, 236], [242, 250], [262, 345]]) + '"/>') +
    ring('ring-b', glow(arcs(87, [[52, 128], [232, 308]]), 'white', 3) + '<path class="steel" stroke-width="1" d="' + arcs(87, [[-44, 44], [136, 224]]) + '"/>') +
    ring('ring-c', '<path class="steel" stroke-width="1.4" d="' + ticks(69, 74, 72) + '"/><path class="orange" stroke-width="2" d="' + arcs(79, [[-12, 12], [168, 192]]) + '"/>') +
    '<span class="core">' + svg(
      '<defs><radialGradient id="core-fill"><stop offset="0" stop-color="#1E242A"/><stop offset=".62" stop-color="#2D353F"/><stop offset=".8" stop-color="#7092B2"/><stop offset="1" stop-color="#111418"/></radialGradient></defs>' +
      '<circle class="core-disc" r="55"/>' + glow(arcs(55, [[0, 179.9], [180, 359.9]]), 'white', 1.6) +
      '<text class="start-label" y="5">START</text><text class="start-mission" y="23"></text>') + '</span>';

  // Engranaje de 8 dientes redondeados: radio = base + onda suavizada.
  let gear = '';
  for (let i = 0; i < 160; i++) {
    gear += (i ? 'L' : 'M') + point(76 + 13 * Math.tanh(2.2 * Math.cos(i * 8 * Math.PI / 80)), i * 360 / 160);
  }
  // Ícono: outline = contorno cerrado que recorre el destello; inner = resto del dibujo.
  // Halo suave con trazos anchos y, encima, un destello corto que recorre el contorno cada tanto.
  gear += 'Z';
  const glint = function (outline, inner) {
    return svg(
      '<g class="glint-halo"><path d="' + outline + '" stroke-width="44" opacity=".1"/><path d="' + outline + '" stroke-width="26" opacity=".18"/></g>' +
      '<path d="' + outline + '"/>' + inner +
      '<g class="glint-spark"><path d="' + outline + '" pathLength="100" stroke-width="30" opacity=".35"/><path d="' + outline + '" pathLength="100" stroke-width="13"/></g>');
  };
  settings.innerHTML = glint(gear, '<circle r="30"/>');
  // Podio: el 1º al centro, el 2º a la derecha y el 3º a la izquierda, como el ícono de v1.
  ranking.innerHTML = glint('M-84,68V10H-29V-62H29V-18H84V68Z', '<path d="M-29,10V68M29,-18V68"/>');

  document.getElementById('timed').innerHTML = glint('M0,-46A62,62 0 1 1 -.01,-46Z', '<path d="M-20,-86H20M0,-86V-46M52,-44L66,-58M0,16V-20"/>');

  const mission = start.querySelector('.start-mission'), label = start.querySelector('.start-label');
  function update() {
    mission.textContent = HubMission.selectedName();
    start.setAttribute('aria-label', 'START, misión ' + HubMission.selectedName());
  }

  settings.addEventListener('click', function () { // un diente por toque
    settings.style.setProperty('--turn', (parseFloat(settings.style.getPropertyValue('--turn')) || 0) + 45 + 'deg');
  });

  window.HubStart = {
    setLaunching: function (on) { // la salida la dirige launch.js
      start.classList.toggle('launching', on);
      label.textContent = on ? 'SALIDA' : 'START';
    },
    init: function () { update(); document.addEventListener('mission-progress', update); },
  };
})();
