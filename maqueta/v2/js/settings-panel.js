// Panel de ajustes: vibración, joystick y borrar progreso (con confirmación en el mismo panel).
(function () {
  'use strict';

  const $ = function (s) { return document.querySelector(s); };
  const gear = $('#settings');
  const main = $('#set-main'), confirm = $('#set-confirm'), vibration = $('#set-vibration');
  const joystick = Array.from(document.querySelectorAll('[data-joystick]'));

  const KEY = 'navesshooter.maqueta.v2.ajustes';
  const settings = { vibration: true, joystick: 'flotante' };
  try { Object.assign(settings, JSON.parse(localStorage.getItem(KEY))); } catch (e) { /* ajustes por defecto */ }

  function update() {
    vibration.setAttribute('aria-checked', settings.vibration);
    joystick.forEach(function (b) { b.setAttribute('aria-pressed', b.dataset.joystick === settings.joystick); });
    localStorage.setItem(KEY, JSON.stringify(settings));
  }
  function showConfirm(on) {
    main.hidden = on;
    confirm.hidden = !on;
    $(on ? '#wipe-cancel' : '#btn-wipe').focus({ preventScroll: true });
  }
  const popup = createPopup($('#p-settings'), function () {
    if (confirm.hidden) return false;
    showConfirm(false);
    return true;
  });
  gear.addEventListener('click', function () {
    main.hidden = false;
    confirm.hidden = true;
    popup.open(gear, $('#set-close'));
  });
  $('#set-close').addEventListener('click', function () { popup.close(); });

  vibration.addEventListener('click', function () {
    settings.vibration = !settings.vibration;
    update();
    if (settings.vibration && navigator.vibrate) navigator.vibrate(40);
  });
  joystick.forEach(function (b) {
    b.addEventListener('click', function () { settings.joystick = b.dataset.joystick; update(); });
  });
  $('#btn-wipe').addEventListener('click', function () { showConfirm(true); });
  $('#wipe-cancel').addEventListener('click', function () { showConfirm(false); });
  $('#wipe-ok').addEventListener('click', function () { // los ajustes se conservan
    HubMission.setProgress(0);
    HubBase.reset();
    popup.close();
  });

  update();
})();
