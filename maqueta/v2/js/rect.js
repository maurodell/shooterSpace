// Layout tipo RectTransform de Unity, para que cada caja de la maqueta pase tal cual a uGUI.
//
// Atributo data-rt con claves separadas por espacios (las que faltan toman el valor por defecto):
//   min=x,y   anchorMin            (defecto 0.5,0.5)
//   max=x,y   anchorMax            (defecto 0.5,0.5)
//   a=x,y     anchorMin = anchorMax
//   stretch   anchorMin 0,0 y anchorMax 1,1
//   p=x,y     pivot                (defecto 0.5,0.5)
//   pos=x,y   anchoredPosition     (defecto 0,0)
//   size=w,h  sizeDelta            (defecto 0,0)
//   fit=f     lado = min(size.x, f · alto del padre): AspectRatioFitter cuadrado con tope.
//             Solo con anchors colapsados; el padre tiene que ser un contenedor (.strip).
// Igual que en Unity, la Y crece hacia arriba y las medidas van en unidades del CanvasScaler (1080 de ancho):
// la variable CSS --px vale lo que mide una unidad en pantalla.
(function () {
  'use strict';

  function parse(text) {
    const r = { min: [0.5, 0.5], max: [0.5, 0.5], p: [0.5, 0.5], pos: [0, 0], size: [0, 0], fit: 0 };
    (text || '').trim().split(/\s+/).forEach(function (token) {
      if (!token) return;
      if (token === 'stretch') { r.min = [0, 0]; r.max = [1, 1]; return; }
      const parts = token.split('=');
      const values = (parts[1] || '').split(',').map(Number);
      if (parts[0] === 'a') { r.min = values.slice(); r.max = values.slice(); }
      else if (parts[0] === 'fit') r.fit = values[0];
      else if (r.hasOwnProperty(parts[0])) r[parts[0]] = values;
    });
    return r;
  }

  const n = function (v) { return +v.toFixed(4); };

  function apply(el) {
    const r = parse(el.dataset.rt);
    const s = el.style;
    if (r.fit) {
      const side = 'min(' + r.size[0] + ' * var(--px), ' + n(r.fit * 100) + 'cqh)';
      s.width = s.height = side;
      s.left = 'calc(' + n(r.min[0] * 100) + '% + ' + r.pos[0] + ' * var(--px) - ' + r.p[0] + ' * ' + side + ')';
      s.bottom = 'calc(' + n(r.min[1] * 100) + '% + ' + r.pos[1] + ' * var(--px) - ' + r.p[1] + ' * ' + side + ')';
    } else {
      s.left = 'calc(' + n(r.min[0] * 100) + '% + ' + n(r.pos[0] - r.p[0] * r.size[0]) + ' * var(--px))';
      s.bottom = 'calc(' + n(r.min[1] * 100) + '% + ' + n(r.pos[1] - r.p[1] * r.size[1]) + ' * var(--px))';
      s.width = 'calc(' + n((r.max[0] - r.min[0]) * 100) + '% + ' + r.size[0] + ' * var(--px))';
      s.height = 'calc(' + n((r.max[1] - r.min[1]) * 100) + '% + ' + r.size[1] + ' * var(--px))';
    }
    // El pivot también es el centro de escalas y rotaciones, como en Unity.
    s.transformOrigin = n(r.p[0] * 100) + '% ' + n((1 - r.p[1]) * 100) + '%';
  }

  function applyAll(root) {
    if (root.dataset && root.dataset.rt !== undefined) apply(root);
    root.querySelectorAll('[data-rt]').forEach(apply);
  }

  // Texto para el modo inspección: los valores a cargar en el RectTransform.
  function describe(el, unit) {
    const r = parse(el.dataset.rt);
    const f = function (v) { return '(' + v.join(', ') + ')'; };
    const lines = [
      'anchorMin        ' + f(r.min),
      'anchorMax        ' + f(r.max),
      'pivot            ' + f(r.p),
      'anchoredPosition ' + f(r.pos),
      'sizeDelta        ' + f(r.size),
    ];
    if (r.fit) lines.push('AspectRatioFitter: lado = min(' + r.size[0] + ', ' + r.fit + ' × alto del padre)');
    lines.push('Tamaño actual    ' + Math.round(el.offsetWidth / unit) + ' × ' + Math.round(el.offsetHeight / unit));
    return lines.join('\n');
  }

  window.RT = { parse: parse, apply: apply, applyAll: applyAll, describe: describe };
})();
