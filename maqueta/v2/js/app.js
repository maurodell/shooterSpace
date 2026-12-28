// Maqueta v2: fondo + carga animada de los 3 HUB. Dispositivos y escala iguales a v1.
(function () {
  'use strict';

  const $ = function (s) { return document.querySelector(s); };
  const $$ = function (s) { return Array.from(document.querySelectorAll(s)); };
  const screenEl = $('#screen');
  const params = new URLSearchParams(location.search);

  // safe = [arriba, abajo] en unidades de 1080 de ancho.
  const DEVICES = {
    'iphone':  { label: 'iPhone 19.5:9 (1170×2532)', w: 1170, h: 2532, safe: [130, 94], decor: 'island' },
    'android': { label: 'Android 20:9 (1080×2400)', w: 1080, h: 2400, safe: [63, 40], decor: 'hole' },
    '16x9':    { label: 'Referencia 9:16 (1080×1920)', w: 1080, h: 1920, safe: [0, 0], decor: '' },
    'ipad':    { label: 'iPad 3:4 (1536×2048)', w: 1536, h: 2048, safe: [34, 28], decor: '' },
  };
  const START_DELAY = 0.4; // s con el fondo solo antes del primer HUB
  const STAGGER = 0.35;    // s entre un HUB y el siguiente
  const LOADED = 3.2;      // s hasta que terminan de cargar los 3: ahí la imagen de carga se funde con la del menú

  const isPhone = params.get('modo') === 'telefono' ||
    (params.get('modo') !== 'escritorio' && matchMedia('(pointer: coarse)').matches && Math.min(innerWidth, innerHeight) < 700);
  document.body.classList.toggle('phone', isPhone);

  const OPT_KEY = 'navesshooter.maqueta.v2.opciones';
  const opts = { device: 'iphone', safe: true, hubs: true, guides: false, slow: false };
  try { Object.assign(opts, JSON.parse(localStorage.getItem(OPT_KEY))); } catch (e) { /* opciones por defecto */ }
  if (DEVICES[params.get('dispositivo')]) opts.device = params.get('dispositivo');
  if (!DEVICES[opts.device]) opts.device = 'iphone';

  function fitDevice() {
    const d = DEVICES[opts.device];
    if (!isPhone) {
      const stage = $('#stage'), device = $('#device');
      const h = Math.max(200, Math.min(stage.clientHeight - 48, (stage.clientWidth - 48) * d.h / d.w));
      device.style.width = Math.round(h * d.w / d.h) + 'px';
      device.style.height = Math.round(h) + 'px';
    }
    const k = screenEl.clientWidth / 1080;
    const on = opts.safe && !isPhone;
    screenEl.style.setProperty('--px', k + 'px');
    // En un teléfono real se usa su propia área segura.
    screenEl.style.setProperty('--safe-t', isPhone ? 'env(safe-area-inset-top, 0px)' : (on ? d.safe[0] * k : 0) + 'px');
    screenEl.style.setProperty('--safe-b', isPhone ? 'env(safe-area-inset-bottom, 0px)' : (on ? d.safe[1] * k : 0) + 'px');
    screenEl.dataset.decor = on ? d.decor : '';
  }

  // Reproduce la carga de los HUB indicados, en cascada.
  function play(hubs, startDelay) {
    hubs.forEach(function (hub, i) {
      hub.classList.remove('on', 'off');
      hub.style.setProperty('--d', (startDelay + i * STAGGER) + 's');
    });
    void screenEl.offsetWidth; // fuerza el reinicio de las animaciones CSS
    hubs.forEach(function (hub, i) {
      hub.classList.add('on');
      if (hub.id === 'hub-mission') HubMission.play(startDelay + i * STAGGER, opts.slow ? 4 : 1);
      if (hub.id === 'hub-base') ShipView.play(startDelay + i * STAGGER, opts.slow ? 4 : 1);
    });
  }

  // Carga completa: aparece la imagen de fondo, cargan los 3 HUB y la imagen se funde con la del menú.
  let loadedTimer = 0;
  function playAll() {
    clearTimeout(loadedTimer);
    screenEl.classList.remove('loaded');
    play(hubs, START_DELAY);
    loadedTimer = setTimeout(function () { screenEl.classList.add('loaded'); }, LOADED * (opts.slow ? 4 : 1) * 1000);
  }

  function applyOpts() {
    document.body.classList.toggle('no-hubs', !opts.hubs);
    document.body.classList.toggle('guides', opts.guides);
    screenEl.style.setProperty('--slow', opts.slow ? 4 : 1);
    fitDevice();
  }
  function setOpt(key, value) {
    opts[key] = value;
    localStorage.setItem(OPT_KEY, JSON.stringify(opts));
    applyOpts();
  }

  const select = $('#opt-device');
  Object.keys(DEVICES).forEach(function (key) { select.add(new Option(DEVICES[key].label, key)); });
  select.value = opts.device;
  select.addEventListener('change', function () { setOpt('device', select.value); });
  ['safe', 'hubs', 'guides', 'slow'].forEach(function (key) {
    const input = $('#opt-' + key);
    input.checked = opts[key];
    input.addEventListener('change', function () { setOpt(key, input.checked); });
  });
  if (isPhone) { $('#row-device').style.display = 'none'; $('#row-safe').style.display = 'none'; }
  $('#tools-toggle').addEventListener('click', function () { document.body.classList.toggle('tools-open'); });

  const hubs = $$('.hub');
  $$('[data-play]').forEach(function (button) {
    button.addEventListener('click', function () {
      if (button.dataset.play === 'all') playAll();
      else play([hubs[+button.dataset.play]], 0);
    });
  });

  $$('[data-done]').forEach(function (button) {
    button.addEventListener('click', function () { HubMission.setProgress(+button.dataset.done); });
  });

  $$('[data-minerals]').forEach(function (button) {
    button.addEventListener('click', function () { HubBase.setMinerals(+button.dataset.minerals); });
  });
  $('#btn-reset-tech').addEventListener('click', HubBase.reset);

  RT.applyAll(document.body);
  applyOpts();
  HubMission.init();
  HubBase.init();
  HubStart.init();
  TimedPanel.init();
  window.addEventListener('resize', fitDevice);

  window.Menu = { play: playAll };

  // La carga empieza recién con el fondo decodificado, para que no aparezcan los HUB sobre negro.
  Promise.all([$('#background').decode(), $('#background-menu').decode()]).then(playAll, playAll);
})();
