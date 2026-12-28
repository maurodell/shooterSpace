// Misión temporal: completar un planeta antes de que termine la cuenta da una recompensa extra.
// Ventanas fijas de 4 h en hora UTC, como en v1: todos ven la misma cuenta sin necesidad de servidor.
(function () {
  'use strict';

  const $ = function (s) { return document.querySelector(s); };
  const WINDOW = 4 * 3600, TICKS = 60;
  const reduced = matchMedia('(prefers-reduced-motion: reduce)').matches;
  const button = $('#timed'), choose = $('#timed-choose'), popup = createPopup($('#p-timed'));
  let target = 0, lit = -1;

  // ---------- Anillo: una marca cada 4 minutos; violeta = tiempo pasado ----------
  let marks = '';
  for (let i = 0; i < TICKS; i++) marks += '<path d="M0,-96V-72" transform="rotate(' + (i + 0.5) * 360 / TICKS + ')"/>';
  $('#timed-ring').innerHTML = marks + '<g class="watch" transform="scale(.36)"><circle cy="10" r="62"/><path d="M-20,-92H20M0,-92V-52M52,-50L66,-64M0,10V-26"/></g>';
  const ring = Array.from(document.querySelectorAll('#timed-ring > path'));

  // ---------- Ruta hasta el planeta, con la nave recorriéndola ----------
  const ROUTE = 'M46,46C200,46 330,96 372,200';
  $('#timed-route').innerHTML =
    '<path class="guide" d="M46,20C220,20 360,76 404,196M46,74C180,74 296,118 336,206"/><path class="way" d="' + ROUTE + '"/>' +
    '<path class="done" pathLength="100" d="' + ROUTE + '">' + (reduced ? '' : '<animate attributeName="stroke-dashoffset" values="100;0;0" keyTimes="0;.85;1" dur="7s" repeatCount="indefinite"/>') + '</path>' +
    '<circle class="stop" cx="46" cy="46" r="13"/><circle class="dot" cx="46" cy="46" r="5"/><circle class="stop" cx="372" cy="200" r="24"/><circle class="dot" cx="372" cy="200" r="11"/>' +
    (reduced ? '' : '<path class="ship" d="M16,0L-11,-10L-5,0L-11,10Z"><animateMotion path="' + ROUTE + '" rotate="auto" keyPoints="0;1;1" keyTimes="0;.85;1" calcMode="linear" dur="7s" repeatCount="indefinite"/></path>');

  const two = function (n) { return String(n).padStart(2, '0'); };
  const clock = function (s) { return two(Math.floor(s / 3600)) + ':' + two(Math.floor(s % 3600 / 60)) + ':' + two(s % 60); };

  function tick() {
    const now = Math.floor(Date.now() / 1000), elapsed = now % WINDOW;
    $('#timed-left').textContent = clock(WINDOW - elapsed);
    $('#timed-elapsed').textContent = clock(elapsed);
    const n = Math.floor(elapsed / WINDOW * TICKS);
    if (n !== lit) {
      lit = n;
      ring.forEach(function (m, i) { m.setAttribute('class', i < n ? 'past' : i === n ? 'past now' : ''); });
    }
    const t = Math.floor(now / WINDOW) % HubMission.unlocked(); // siempre un planeta que se pueda jugar
    if (t !== target) { target = t; update(); }
  }
  function update() {
    target = Math.min(target, HubMission.unlocked() - 1);
    const name = HubMission.nameOf(target), chosen = HubMission.selectedName() === name;
    $('#timed-planet').textContent = name;
    choose.textContent = chosen ? name + ' YA ES TU MISIÓN' : 'ELEGIR ' + name;
    choose.disabled = chosen;
  }

  button.addEventListener('click', function () { popup.open(button, $('#timed-close')); });
  $('#timed-close').addEventListener('click', function () { popup.close(); });
  choose.addEventListener('click', function () {
    if (!popup.isOpen()) return;
    HubMission.choose(target);
    popup.close();
  });

  window.TimedPanel = {
    init: function () {
      update();
      tick();
      setInterval(tick, 1000);
      document.addEventListener('mission-progress', update);
    },
  };
})();
