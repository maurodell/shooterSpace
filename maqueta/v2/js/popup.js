// Pop-up común a todos los paneles. La apertura (línea en el centro que se abre hacia arriba y abajo) son
// transiciones CSS de .pop / .pop.open; al cerrar se reproduce al revés. Se cierra tocando afuera o con Esc.
// En Unity: RectMask2D cuyo alto crece desde 0 + dos líneas.
(function () {
  'use strict';

  const CLOSE_TIME = 850; // ms: lo mismo que la transición de cierre de .pop
  const menu = document.getElementById('menu');

  // onEscape opcional: devuelve true si ya resolvió la tecla (p. ej. volver a la vista anterior del panel).
  window.createPopup = function (el, onEscape) {
    let opener = null;
    const popup = {
      isOpen: function () { return el.classList.contains('open'); },
      open: function (from, focus) {
        opener = from;
        el.classList.add('open');
        menu.inert = true;
        focus.focus({ preventScroll: true });
      },
      // after: se llama con el panel ya cerrado.
      close: function (after) {
        if (!popup.isOpen()) return;
        el.classList.remove('open');
        menu.inert = false;
        opener.focus({ preventScroll: true });
        if (after) {
          const slow = +getComputedStyle(el).getPropertyValue('--slow') || 1;
          setTimeout(after, matchMedia('(prefers-reduced-motion: reduce)').matches ? 0 : CLOSE_TIME * slow);
        }
      },
    };
    el.addEventListener('click', function (e) { if (!e.target.closest('.pop-box')) popup.close(); });
    document.addEventListener('keydown', function (e) {
      if (e.key === 'Escape' && popup.isOpen() && !(onEscape && onEscape())) popup.close();
    });
    return popup;
  };
})();
