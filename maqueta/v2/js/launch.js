// Salida a la partida: START acelera los aros, se cierran los 3 HUB en cascada y entra la partida.
// Ahí termina el menú: en Unity se carga la escena Game con el planeta y la nave elegidos (acá, una pantalla provisoria).
(function () {
  'use strict';

  const $ = function (s) { return document.querySelector(s); };
  // Segundos desde el toque.
  const T_CLOSE = 1, STAGGER = 0.14, T_GAME = 2.2;
  const MAX_SPIN = 22; // cuántas veces más rápido llegan a girar los aros
  // Nivel de Unity de cada planeta (el 4º todavía no existe).
  const LEVELS = ['Level_01', 'Level_02', 'Level_03'];

  const screenEl = $('#screen'), menu = $('#menu'), game = $('#p-game'), start = $('#start');
  const hubs = Array.from(document.querySelectorAll('.hub'));
  let running = false;

  function spin(rate) {
    start.querySelectorAll('.spin').forEach(function (el) { el.getAnimations().forEach(function (a) { a.updatePlaybackRate(rate); }); });
  }

  start.addEventListener('click', function () {
    if (running) return;
    running = true;
    menu.inert = true;
    screenEl.classList.add('loaded'); // por si toca START antes de que se vaya la imagen de fondo
    const slow = +getComputedStyle(screenEl).getPropertyValue('--slow') || 1;
    const at = function (seconds, f) { setTimeout(f, seconds * slow * 1000); };

    HubStart.setLaunching(true);
    for (let i = 1; i <= 12; i++) at(i / 12 * T_CLOSE, function () { spin(1 + (MAX_SPIN - 1) * Math.pow(i / 12, 2)); });
    hubs.forEach(function (hub, i) { at(T_CLOSE + i * STAGGER, function () { hub.classList.add('off'); }); });
    at(T_GAME, showGame);
  });

  function showGame() {
    const i = HubMission.selected(), level = LEVELS[i];
    $('#game-planet').textContent = HubMission.selectedName();
    $('#game-ship').textContent = 'NAVE: ' + HubBase.shipName();
    $('#game-note').textContent = level
      ? 'Acá empieza la partida de Unity: escena Game con ' + level + '.'
      : 'Este planeta todavía no tiene nivel en Unity.';
    game.hidden = false;
    $('#game-back').focus({ preventScroll: true });
  }

  $('#game-back').addEventListener('click', function () {
    game.hidden = true;
    HubStart.setLaunching(false);
    spin(1);
    menu.inert = false;
    running = false;
    Menu.play();
  });
})();
