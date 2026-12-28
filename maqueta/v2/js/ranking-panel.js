// Panel de ranking. Datos inventados: en el juego vienen de la tabla de Play Games / Game Center.
(function () {
  'use strict';

  const $ = function (s) { return document.querySelector(s); };
  const TOP = [['NOVA-7', 48200], ['KIRA_X', 45950], ['ORBITAL', 41300], ['ZEN-9', 38750], ['VANTA', 36100]];
  const PLAYER = { position: 142, score: 12400 };

  const row = function (position, name, score, cls) {
    return '<li class="' + cls + '"><span class="rank-pos">' + position + '</span><span class="rank-name">' + name +
      '</span><span class="rank-score">' + score.toLocaleString('es-AR') + '</span></li>';
  };
  $('#rank-list').innerHTML = TOP.map(function (r, i) { return row(i + 1, r[0], r[1], i < 3 ? 'podium' : ''); }).join('');
  $('#rank-player').innerHTML = row(PLAYER.position, 'VOS', PLAYER.score, 'player');

  const button = $('#ranking'), popup = createPopup($('#p-ranking'));
  button.addEventListener('click', function () { popup.open(button, $('#rank-close')); });
  $('#rank-close').addEventListener('click', function () { popup.close(); });
})();
