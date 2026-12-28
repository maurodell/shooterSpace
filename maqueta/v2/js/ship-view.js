// Vista 3D de las naves sobre su plataforma (three.js). Modelos PROVISORIOS hechos por código: se reemplazan
// por los de Blender. Ejes como en glTF y Unity: Y arriba, trompa hacia +Z.
(function () {
  'use strict';

  const reduced = matchMedia('(prefers-reduced-motion: reduce)').matches;
  const ICE = 0xB2CEE4, STEEL = 0x7092B2, ORANGE = 0xE0922F, GREEN = 0x39FF88;
  const PAD_TOP = 0.12;

  // ---------- Piezas ----------
  // Casco facetado: secciones [z, medio ancho, alto, bajo] unidas por anillos de 6 puntos.
  function loft(sections) {
    const rings = sections.map(function (s) {
      const z = s[0], w = s[1], t = s[2], b = s[3], m = (t + b) / 2;
      return [[w * 0.5, t, z], [w, m, z], [w * 0.5, b, z], [-w * 0.5, b, z], [-w, m, z], [-w * 0.5, t, z]];
    });
    const v = [], tri = function (a, b, c) { v.push.apply(v, a.concat(b, c)); };
    for (let i = 0; i + 1 < rings.length; i++) {
      for (let k = 0; k < 6; k++) {
        const a = rings[i][k], b = rings[i][(k + 1) % 6], c = rings[i + 1][(k + 1) % 6], d = rings[i + 1][k];
        tri(a, b, c); tri(a, c, d);
      }
    }
    [rings[0], rings[rings.length - 1]].forEach(function (r) {
      for (let k = 1; k < 5; k++) tri(r[0], r[k], r[k + 1]);
    });
    const g = new THREE.BufferGeometry();
    g.setAttribute('position', new THREE.Float32BufferAttribute(v, 3));
    g.computeVertexNormals();
    return g;
  }
  // Placa plana: contorno en (x, z), a la altura y con grosor h.
  function plate(points, y, h) {
    const g = new THREE.ExtrudeGeometry(new THREE.Shape(points.map(function (p) { return new THREE.Vector2(p[0], p[1]); })), { depth: h, bevelEnabled: false });
    g.rotateX(Math.PI / 2);
    g.translate(0, y + h / 2, 0);
    return g;
  }
  const mirror = function (points) { return points.map(function (p) { return [-p[0], p[1]]; }); };
  const box = function (w, h, d, x, y, z) { return new THREE.BoxGeometry(w, h, d).translate(x, y, z); };
  const tube = function (r1, r2, len, x, y, z, sides) { return new THREE.CylinderGeometry(r1, r2, len, sides || 8).rotateX(Math.PI / 2).translate(x, y, z); };
  const leg = function (x, y, z) { return new THREE.CylinderGeometry(0.03, 0.05, y, 5).translate(x, y / 2, z); };

  // Cada nave: hull = casco, trim = piezas claras, glass = cabina, engines = [x, y, z, radio], mirando hacia -Z.
  const both = function (f) { return [f(1), f(-1)]; };
  const MODELS = {
    interceptor: function () {
      const wing = [[0.2, 0.5], [1.35, -0.85], [1.35, -1.15], [0.2, -0.95]];
      const canard = [[0.12, 1.05], [0.55, 0.7], [0.55, 0.58], [0.16, 0.62]];
      return {
        hull: [loft([[1.85, 0.03, 0.5, 0.46], [0.9, 0.2, 0.62, 0.38], [-0.3, 0.33, 0.72, 0.34], [-1.15, 0.26, 0.66, 0.4]]),
          plate(wing, 0.48, 0.07), plate(mirror(wing), 0.48, 0.07)],
        trim: [plate(canard, 0.5, 0.04), plate(mirror(canard), 0.5, 0.04)]
          .concat(both(function (s) { return box(0.05, 0.42, 0.45, s * 0.34, 0.8, -0.95); }),
            both(function (s) { return tube(0.03, 0.03, 0.8, s * 1.35, 0.48, -0.65); })),
        glass: [loft([[0.85, 0.05, 0.64, 0.6], [0.4, 0.13, 0.8, 0.6], [-0.15, 0.1, 0.76, 0.66]])],
        engines: [[0.2, 0.52, -1.2, 0.14], [-0.2, 0.52, -1.2, 0.14]],
        legs: [leg(0, 0.4, 0.8), leg(0.5, 0.45, -0.6), leg(-0.5, 0.45, -0.6)],
      };
    },
    fragata: function () {
      const wing = [[0.35, 0.35], [0.95, 0.05], [0.95, -0.65], [0.35, -0.8]];
      return {
        hull: [loft([[1.6, 0.14, 0.62, 0.42], [1.05, 0.34, 0.74, 0.34], [-0.5, 0.46, 0.84, 0.3], [-1.3, 0.34, 0.76, 0.38]]),
          plate(wing, 0.52, 0.1), plate(mirror(wing), 0.52, 0.1)],
        trim: both(function (s) { return loft([[0.55, 0.09, 0.6, 0.46], [0.2, 0.18, 0.7, 0.36], [-1.0, 0.18, 0.7, 0.36], [-1.25, 0.13, 0.64, 0.42]]).translate(s * 1.02, 0, 0); })
          .concat([box(0.3, 0.14, 0.5, 0, 0.92, -0.65), box(0.04, 0.3, 0.2, 0, 1.12, -0.75)],
            both(function (s) { return tube(0.035, 0.035, 0.7, s * 0.3, 0.5, 1.2); })),
        glass: [loft([[0.8, 0.12, 0.78, 0.72], [0.4, 0.2, 0.94, 0.74], [-0.15, 0.16, 0.9, 0.78]])],
        engines: [[0, 0.57, -1.35, 0.2], [1.02, 0.53, -1.3, 0.12], [-1.02, 0.53, -1.3, 0.12]],
        legs: [leg(0, 0.36, 0.95), leg(0.6, 0.48, -0.5), leg(-0.6, 0.48, -0.5)],
      };
    },
    acorazado: function () {
      const armor = [[0.5, 0.95], [1.15, 0.45], [1.25, -0.9], [0.95, -1.25], [0.5, -1.25]];
      const turret = function (x, z) {
        return [new THREE.CylinderGeometry(0.17, 0.21, 0.14, 8).translate(x, 1.03, z),
          tube(0.03, 0.03, 0.5, x + 0.06, 1.06, z + 0.32, 6), tube(0.03, 0.03, 0.5, x - 0.06, 1.06, z + 0.32, 6)];
      };
      return {
        hull: [loft([[1.5, 0.42, 0.66, 0.4], [1.0, 0.66, 0.84, 0.28], [-0.9, 0.78, 0.96, 0.26], [-1.4, 0.62, 0.86, 0.34]]),
          plate(armor, 0.6, 0.3), plate(mirror(armor), 0.6, 0.3)],
        trim: turret(0, 0.62).concat(turret(0.4, -0.15), turret(-0.4, -0.15),
          both(function (s) { return box(0.12, 0.18, 1.1, s * 1.27, 0.6, -0.35); }),
          both(function (s) { return tube(0.06, 0.06, 0.5, s * 0.28, 0.54, 1.6); })),
        glass: [loft([[-0.45, 0.16, 1.1, 0.95], [-0.65, 0.24, 1.3, 0.95], [-1.05, 0.2, 1.24, 0.92]])],
        engines: [[0.25, 0.6, -1.45, 0.19], [-0.25, 0.6, -1.45, 0.19], [0.75, 0.58, -1.3, 0.14], [-0.75, 0.58, -1.3, 0.14]],
        legs: [leg(0.45, 0.4, 0.85), leg(-0.45, 0.4, 0.85), leg(0.75, 0.46, -0.8), leg(-0.75, 0.46, -0.8)],
      };
    },
  };

  // ---------- Escena ----------
  function glowTexture() {
    const c = document.createElement('canvas');
    c.width = c.height = 64;
    const g = c.getContext('2d'), r = g.createRadialGradient(32, 32, 0, 32, 32, 32);
    r.addColorStop(0, 'rgba(255,255,255,1)');
    r.addColorStop(0.3, 'rgba(255,255,255,.45)');
    r.addColorStop(1, 'rgba(255,255,255,0)');
    g.fillStyle = r;
    g.fillRect(0, 0, 64, 64);
    return new THREE.CanvasTexture(c);
  }

  function buildShip(id, glow) {
    const parts = MODELS[id]();
    const mats = []; // [material, color original]: las naves de los costados se atenúan
    const keep = function (m) { mats.push([m, m.color.clone()]); return m; };
    const solid = function (color, emissive) {
      return keep(new THREE.MeshStandardMaterial({ color: color, emissive: emissive || 0, metalness: 0.35, roughness: 0.5,
        flatShading: true, side: THREE.DoubleSide, polygonOffset: true, polygonOffsetFactor: 1, polygonOffsetUnits: 1 }));
    };
    const line = function (color, opacity) { return keep(new THREE.LineBasicMaterial({ color: color, transparent: true, opacity: opacity })); };
    const lines = line(ICE, 0.6), hullMat = solid(0x4A5C70), trimMat = solid(0x8FAAC4), glassMat = solid(0x14344A, 0x1A5C80), legMat = solid(0x3E4B5A);

    const ship = new THREE.Group();
    const add = function (list, mat, edges) {
      list.forEach(function (g) {
        ship.add(new THREE.Mesh(g, mat));
        if (edges) ship.add(new THREE.LineSegments(new THREE.EdgesGeometry(g, 22), lines));
      });
    };
    add(parts.hull, hullMat, true);
    add(parts.trim, trimMat, false);
    add(parts.glass, glassMat, true);
    add(parts.legs, legMat, false);
    const flameMat = keep(new THREE.MeshBasicMaterial({ color: 0xFFC27A }));
    const glowMat = keep(new THREE.SpriteMaterial({ map: glow, color: ORANGE, blending: THREE.AdditiveBlending, depthWrite: false, transparent: true }));
    parts.engines.forEach(function (e) {
      ship.add(new THREE.Mesh(tube(e[3] * 1.2, e[3], 0.2, e[0], e[1], e[2] + 0.06), legMat));
      ship.add(new THREE.Mesh(tube(e[3] * 0.8, e[3] * 0.8, 0.02, e[0], e[1], e[2] - 0.05), flameMat));
      const s = new THREE.Sprite(glowMat);
      s.position.set(e[0], e[1], e[2] - 0.1);
      s.scale.setScalar(e[3] * 5);
      ship.add(s);
    });
    ship.position.y = PAD_TOP;

    // Plataforma hexagonal con anillo de estado y haz holográfico.
    const pad = new THREE.Group();
    const base = new THREE.CylinderGeometry(1.85, 2.05, PAD_TOP, 6);
    base.translate(0, PAD_TOP / 2, 0);
    pad.add(new THREE.Mesh(base, solid(0x1E242A)), new THREE.LineSegments(new THREE.EdgesGeometry(base, 10), line(STEEL, 0.9)));
    const ringMat = keep(new THREE.MeshBasicMaterial({ color: ORANGE, side: THREE.DoubleSide }));
    for (let i = 0; i < 6; i++) {
      pad.add(new THREE.Mesh(new THREE.RingGeometry(1.42, 1.47, 10, 1, i * Math.PI / 3 + 0.1, Math.PI / 3 - 0.2).rotateX(-Math.PI / 2).translate(0, PAD_TOP + 0.01, 0), ringMat));
    }
    const beamGeo = new THREE.CylinderGeometry(1.75, 1.45, 1.1, 48, 1, true).translate(0, PAD_TOP + 0.55, 0);
    const colors = [], pos = beamGeo.attributes.position;
    for (let i = 0; i < pos.count; i++) { colors.push(1, 1, 1, pos.getY(i) > 0.6 ? 0 : 0.3); }
    beamGeo.setAttribute('color', new THREE.Float32BufferAttribute(colors, 4));
    pad.add(new THREE.Mesh(beamGeo, keep(new THREE.MeshBasicMaterial({ color: STEEL, vertexColors: true,
      side: THREE.DoubleSide, depthWrite: false, transparent: true }))));

    const root = new THREE.Group(), turn = new THREE.Group();
    turn.add(ship, pad);
    root.add(turn);
    return { root: root, turn: turn, ship: ship, pad: pad, mats: mats, ringMat: ringMat, lines: lines, flash: 0 };
  }

  const SPACING = 4.3, STEP = 420; // separación en la escena / unidades de 1080 que hay que arrastrar para pasar de nave
  let renderer, scene, camera, ships = [], onSelect, el;
  let index = 0, pos = 0, drag = null, last = 0, spin = 0, startAt = -1e9, slow = 1;
  const unit = function () { return document.getElementById('screen').clientWidth / 1080; };
  const clamp = function (v, a, b) { return Math.max(a, Math.min(b, v)); };

  function resize() {
    const w = el.clientWidth, h = el.clientHeight;
    if (!w || !h) return;
    renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 2));
    renderer.setSize(w, h, false);
    camera.aspect = w / h;
    camera.updateProjectionMatrix();
    if (reduced) frame(performance.now());
  }

  const tint = new THREE.Color();
  function frame(now) {
    const dt = clamp((now - last) / 1000, 0, 0.05);
    last = now;
    if (!drag) pos = reduced ? index : pos + (index - pos) * (1 - Math.exp(-9 * dt));
    if (!reduced) spin += dt * 0.45;
    const t = reduced ? 99 : (now - startAt) / 1000 / slow;
    ships.forEach(function (s, i) {
      const d = i - pos, far = Math.min(1, Math.abs(d));
      s.root.position.set(d * SPACING, 0, -far * 1.6);
      s.turn.rotation.y = 0.65 + spin;
      // Entrada: aparece la plataforma y la nave baja hasta apoyarse.
      const p = clamp((t - 0.9 - Math.abs(i - index) * 0.15) / 0.4, 0, 1), land = 1 - Math.pow(1 - clamp((t - 1.2 - Math.abs(i - index) * 0.15) / 0.9, 0, 1), 3);
      s.pad.visible = p > 0;
      s.pad.scale.setScalar(Math.max(0.001, p));
      s.ship.visible = land > 0;
      s.ship.position.y = PAD_TOP + (1 - land) * 1.8;
      const light = 1 - 0.68 * far;
      s.mats.forEach(function (m) { m[0].color.copy(m[1]).multiplyScalar(light); });
      if (far > 0.5) s.ringMat.color.setHex(STEEL).multiplyScalar(light);
      s.flash = Math.max(0, s.flash - dt * 1.2); // destello verde al comprar
      if (s.flash) { tint.setHex(GREEN); s.lines.color.lerp(tint, s.flash); s.ringMat.color.lerp(tint, s.flash); }
    });
    renderer.render(scene, camera);
  }
  function loop(now) { frame(now); requestAnimationFrame(loop); }

  function go(i) {
    i = clamp(i, 0, ships.length - 1);
    if (i !== index) { index = i; onSelect(i); }
    if (reduced) frame(performance.now());
  }

  function setupInput(zone) {
    zone.addEventListener('pointerdown', function (e) {
      if (drag || e.button) return;
      zone.setPointerCapture(e.pointerId);
      drag = { id: e.pointerId, x: e.clientX, from: pos, lastX: e.clientX, lastT: e.timeStamp, v: 0 };
    });
    zone.addEventListener('pointermove', function (e) {
      if (!drag || e.pointerId !== drag.id) return;
      const k = unit(), dt = (e.timeStamp - drag.lastT) / 1000;
      if (dt > 0) drag.v = drag.v * 0.6 + (e.clientX - drag.lastX) / k / dt * 0.4;
      drag.lastX = e.clientX;
      drag.lastT = e.timeStamp;
      const p = drag.from - (e.clientX - drag.x) / k / STEP, max = ships.length - 1;
      pos = p < 0 ? p * 0.3 : p > max ? max + (p - max) * 0.3 : p; // resistencia en los extremos
    });
    const end = function (e) {
      if (!drag || e.pointerId !== drag.id) return;
      const k = unit(), dx = (e.clientX - drag.x) / k, v = e.timeStamp - drag.lastT > 80 ? 0 : drag.v;
      drag = null;
      if (e.type === 'pointercancel') return;
      if (Math.abs(dx) < 12) { // toque: a los costados pasa a la nave vecina
        const r = zone.getBoundingClientRect(), side = (e.clientX - r.left) / r.width;
        if (side < 0.25) go(index - 1); else if (side > 0.75) go(index + 1);
      } else if (Math.abs(dx) > STEP * 0.35 || Math.abs(v) > 500) go(index + (dx < 0 ? 1 : -1));
    };
    zone.addEventListener('pointerup', end);
    zone.addEventListener('pointercancel', end);
    zone.addEventListener('keydown', function (e) {
      if (e.key === 'ArrowLeft') go(index - 1); else if (e.key === 'ArrowRight') go(index + 1); else return;
      e.preventDefault();
    });
  }

  window.ShipView = {
    init: function (options) { // { zone, canvas, ids, index, onSelect }
      el = options.canvas;
      onSelect = options.onSelect;
      index = pos = options.index;
      ships = options.ids.map(function () { return {}; });
      setupInput(options.zone);
      try {
        renderer = new THREE.WebGLRenderer({ canvas: el, antialias: true, alpha: true });
      } catch (e) { // sin WebGL se puede elegir nave igual, por nombre
        console.warn('Sin WebGL: no se muestran las naves 3D');
        return;
      }
      scene = new THREE.Scene();
      camera = new THREE.PerspectiveCamera(24, 1, 0.1, 50);
      camera.position.set(0, 4.3, 7.2);
      camera.lookAt(0, 0.42, 0);
      scene.add(new THREE.HemisphereLight(0xB0CCE2, 0x111418, 1.6));
      const key = new THREE.DirectionalLight(0xE8F2FA, 3.2), rim = new THREE.DirectionalLight(ORANGE, 1.3);
      key.position.set(-3, 5, 4);
      rim.position.set(4, 1.5, -4);
      scene.add(key, rim);
      const glow = glowTexture();
      ships = options.ids.map(function (id) { return buildShip(id, glow); });
      ships.forEach(function (s) { scene.add(s.root); });
      new ResizeObserver(resize).observe(el);
      if (!reduced) requestAnimationFrame(loop);
    },
    play: function (delay, slowFactor) { slow = slowFactor; startAt = performance.now() + delay * slow * 1000; },
    flash: function () { if (ships[index].root) ships[index].flash = 1; },
  };
})();
