"""Exporta el arte y el layout de la maqueta v2 para Unity.

Uso, desde cualquier carpeta:  python exportar.py
- Sprites (sprites.html) a Assets/Sprites/Menu/Iconos/*.png.
- Fondos originales de maqueta/referencia a Assets/Sprites/Menu/.
- Layout: todos los data-rt de index.html a layout.json (en esta carpeta).
Necesita Edge o Chrome; no usa paquetes de Python. La configuración de importación la pone Unity.
"""
import base64, html, json, pathlib, re, shutil, subprocess, tempfile

HERE = pathlib.Path(__file__).resolve().parent
V2 = HERE.parent
ROOT = V2.parent.parent
OUT = ROOT / 'Assets' / 'Sprites' / 'Menu'

BROWSERS = [r'C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe',
            r'C:\Program Files\Microsoft\Edge\Application\msedge.exe',
            r'C:\Program Files\Google\Chrome\Application\chrome.exe']


def dump(page, profile, query=''):
    browser = next(b for b in BROWSERS if pathlib.Path(b).exists())
    r = subprocess.run([browser, '--headless=new', f'--user-data-dir={profile}', '--allow-file-access-from-files',
                        '--force-prefers-reduced-motion', '--window-size=620,1300', '--virtual-time-budget=9000',
                        '--dump-dom', page.as_uri() + query], capture_output=True, timeout=120)
    found = re.search(r'JSON(.*?)ENDJSON', r.stdout.decode('utf-8', 'replace'), re.S)
    if not found:
        raise SystemExit(f'sin salida de {page.name}')
    return json.loads(html.unescape(found.group(1)))


LAYOUT_JS = '''<pre id="out" hidden></pre><script>
setTimeout(function () {
  const name = function (e) { return e.dataset.name || e.id || e.className || e.tagName.toLowerCase(); };
  const list = Array.from(document.querySelectorAll('#screen [data-rt]')).map(function (e) {
    const path = [];
    for (let n = e; n && n.id !== 'screen'; n = n.parentElement) path.unshift(String(name(n)));
    const leaf = e.children.length === 0 ? e.textContent.trim() : '';
    return { path: path.join('/'), rt: RT.parse(e.dataset.rt), fontSize: +e.style.getPropertyValue('--fs') || 0, text: leaf };
  });
  document.getElementById('out').textContent = 'JSON' + JSON.stringify(list) + 'ENDJSON';
}, 2500);
</script></body>'''


def main():
    with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as tmp:
        tmp = pathlib.Path(tmp)
        sprites = dump(HERE / 'sprites.html', tmp / 'profile')
        (OUT / 'Iconos').mkdir(parents=True, exist_ok=True)
        for name, s in sprites.items():
            (OUT / 'Iconos' / f'{name}.png').write_bytes(base64.b64decode(s['png']))

        shutil.copytree(V2, tmp / 'v2', ignore=shutil.ignore_patterns('exportar'))
        index = tmp / 'v2' / 'index.html'
        index.write_text(index.read_text(encoding='utf-8').replace('</body>', LAYOUT_JS), encoding='utf-8')
        layout = dump(index, tmp / 'profile2', '?modo=telefono')
        (HERE / 'layout.json').write_text(json.dumps(layout, ensure_ascii=False, indent=1), encoding='utf-8')

    shutil.copyfile(V2.parent / 'referencia' / 'fondo.png', OUT / 'Fondo_Carga.png')
    shutil.copyfile(V2.parent / 'referencia' / 'fondo2.png', OUT / 'Fondo_Menu.png')
    print(f'{len(sprites)} sprites, {len(layout)} rects, 2 fondos')


if __name__ == '__main__':
    main()
