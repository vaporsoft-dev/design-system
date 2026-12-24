"""Window chrome: writes the previews of components/AppWindow, WindowChrome and
ChromeParts, and the title bars of the page examples. Every bar comes from the
part functions below, one per part, whatever chrome it stands in.
Run: python3 scripts/chrome.py"""
import re, pathlib
ROOT = pathlib.Path(__file__).resolve().parent.parent
C = ROOT / 'components'

G12 = {  # 12 px window glyphs, 1 px stroke, square caps
 'min': 'M2 6.5h8', 'max': 'M2.5 2.5h7v7h-7z', 'restore': 'M4.5 2.5h5v5M2.5 4.5h5v5h-5z', 'close': 'M2.5 2.5l7 7M9.5 2.5l-7 7',
 'pin': 'M4 1.5h4M5 1.5v4L3 7.5h6L7 5.5v-4M6 7.5v3.5', 'full': 'M2 5V2h3M7 2h3v3M10 7v3H7M5 10H2V7', 'unfull': 'M4.5 1.5v3h-3M7.5 1.5v3h3M10.5 7.5h-3v3M1.5 7.5h3v3',
 'fold': 'M3 4.5l3 3 3-3', 'unfold': 'M3 7.5l3-3 3 3', 'snap': 'M1.5 2.5h4v7h-4zM7.5 2.5h3v2.5h-3zM7.5 7h3v2.5h-3z', 'plus': 'M6 2v8M2 6h8'}
# 24 grid icons come from the glyph set: their 16 px master, stroke 2.
def glyph(name):
    file = next((ROOT / 'icons/glyphs/current').glob(f'*/{name}-16.svg'))
    return re.search(r'<svg[^>]*>(.*)</svg>', file.read_text(encoding='utf-8'), re.S)[1]
def g12(n, cls=''): return f'<svg{at("class", cls)} viewBox="0 0 12 12" aria-hidden="true"><path d="{G12[n]}"/></svg>'
def g24(n, cls=''): return f'<svg{at("class", cls)} viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="square" stroke-linejoin="miter" aria-hidden="true">{glyph(n)}</svg>'
def at(name, value): return f' {name}="{value}"' if value else ''
def button(cls, inner, label='', attrs=''): return f'<button class="{cls}" type="button"{at("aria-label", label)}{at("title", label)}{" " + attrs if attrs else ""}>{inner}</button>'

# ================================================================
# The parts. a is the app the bar belongs to.
# ================================================================
APPS = {
 'nfty': dict(k='彩', n='NFTY', s='loom-wallpaper.nfty', id='VS-NF-01', path=['Kitchen', 'Chest demo', 'Lid'], tabs=['Chest', 'Strongbox', 'Lantern'], views=[('grid', 'Library'), ('layers', 'Recipes'), ('package', 'Sets')], find='Find a recipe'),
 'kata': dict(k='仮', n='Kata', s='Sensors · live', id='VS-KT-01', path=['Akira', 'studio-mac', 'Sensors'], tabs=['Sensors', 'Fans', 'Events'], views=[('cpu', 'Sensors'), ('fan', 'Fans'), ('bell', 'Events')], find='Search sensors'),
 'crispr': dict(k='形', n='CRISPR', s='studio · 4 assets', id='VS-CR-01', path=['studio', 'exports', 'December'], tabs=['Assets', 'Presets', 'Log'], views=[('image', 'Assets'), ('sliders', 'Presets'), ('clock', 'History')], find='Search assets'),
 'akira': dict(k='彰', n='Akira', s='cpu.package', id='VS-AK-01', path=['Fabric', 'studio-win', 'CPU'], tabs=['Sensors', 'Fans', 'Events'], views=[('cpu', 'Sensors'), ('fan', 'Fans'), ('terminal', 'Console')], find='Run a command'),
 'tool': dict(k='彩', n='Inspector', s='', id='VS-NF-02', path=['Lid', 'Hinge'], tabs=['Shape', 'Paint'], views=[('sliders', 'Shape'), ('brush', 'Paint')], find='Find'),
}
DRAG = '<span class="vc-drag"></span>'
SEP = '<span class="vc-sep" aria-hidden="true"></span>'
def seal(k): return f'<span class="vc-seal" lang="ja" aria-hidden="true">{k}</span>'
def text(a): return f'<span class="vc-t">{a["n"]}</span>'
def sub(a): return f'<span class="vc-s">{a["s"]}</span>' if a['s'] else ''
def kbd(keys): return ''.join(f'<span class="kbd">{k}</span>' for k in keys)
def menu(label, items, cls=''):
    """A menu box; each item is (text, keys, icon), None is a line between two groups."""
    lines = ''.join('<div class="msep" role="separator"></div>' if i is None else
                    f'<div class="mi" role="menuitem" tabindex="-1">{g24(i[2], "i") if i[2] else ""}{i[0]}{f"""<span class="kc">{kbd(i[1])}</span>""" if i[1] else ""}</div>' for i in items)
    return f'<div class="mnu{" " + cls if cls else ""}" role="menu" aria-label="{label}">{lines}</div>'
def opens(key, box): return f'<div class="vc-mw">{key}{box}</div>'
POPUP = 'aria-haspopup="menu" aria-expanded="false"'

def app(a, open_=False):
    key = button('vc-brand', f'{seal(a["k"])}{text(a)}{g24("chevron-down", "vc-cv")}', f'{a["n"]} menu', POPUP.replace('false', 'true') if open_ else POPUP)
    return opens(key, menu(a['n'], [('New window', ['Ctrl', 'N'], 'window-new'), ('Open…', ['Ctrl', 'O'], 'folder-open'), ('Preferences', ['Ctrl', ','], 'settings'), None, (f'About {a["n"]}', [], 'info')]))
def nav(a): return f'<div class="vc-g">{button("vc-k", g24("chevron-left"), "Back")}{button("vc-k", g24("chevron-right"), "Forward", "disabled")}</div>'
def path(a):
    steps = [button('vc-step', s, attrs='aria-current="page"' if i == len(a['path']) - 1 else '') for i, s in enumerate(a['path'])]
    return f'<nav class="vc-path" aria-label="Path">{g24("chevron-right").join(steps)}</nav>'
def plate_id(a): return f'<span class="vc-id">{a["id"]}</span>'
def menubar(a, items=('File', 'Edit', 'View', 'Help')):
    box = lambda name: menu(name, [('New window', ['Ctrl', 'N'], ''), ('Open…', ['Ctrl', 'O'], ''), ('Save', ['Ctrl', 'S'], ''), None, ('Close window', ['Alt', 'F4'], '')])
    return ('<nav class="vc-menu" role="menubar" aria-label="Main menu">' +
            ''.join(opens(f'<button class="vc-mi" type="button" role="menuitem" {POPUP}><u>{n[0]}</u>{n[1:]}</button>', box(n)) for n in items) + '</nav>')
def tabs(a, names=None, on=0):
    return ('<nav class="vc-tabs" role="tablist" aria-label="Documents">' + ''.join(f'<button class="vc-tab" type="button" role="tab" aria-selected="{"true" if i == on else "false"}">{n}</button>' for i, n in enumerate(names or a['tabs'])) +
            '</nav>' + button('vc-add', g12('plus'), 'New tab'))
def views(a):
    return ('<div class="vc-views" role="tablist" aria-label="Views">' +
            ''.join(f'<button class="vc-view" type="button" role="tab" aria-selected="{"true" if i == 0 else "false"}" aria-label="{n}" title="{n}">{g24(icon)}<span>{n}</span></button>' for i, (icon, n) in enumerate(a['views'])) + '</div>')
def find(a, field=False):
    if field: return f'<label class="vc-find">{g24("search")}<input type="search" placeholder="{a["find"]}" aria-label="Search"><kbd class="kbd">Ctrl K</kbd></label>'
    return button('vc-find', f'{g24("search")}<span>{a["find"]}</span><kbd class="kbd">Ctrl K</kbd>', 'Open the command palette')
def lock(a, on=False):
    return button('vc-tk', f'{g24("lock", "vc-g-rest")}<span class="vc-g-rest">Read-only</span>{g24("unlock", "vc-g-alt")}<span class="vc-g-alt">Editing</span>', '', f'title="Lock or unlock editing" aria-pressed="{"true" if on else "false"}"')
def wins(a):
    return opens(button('vc-tk', f'{g24("window-stack")}<span class="vc-n">2</span>', '2 other windows', POPUP),
                 menu('Other windows', [(a['tabs'][1], [], 'window'), (a['tabs'][-1], [], 'window'), None, ('Bring all forward', [], 'window-stack')], 'at-end'))
def loom(a, v=.62):
    return (f'<span class="vc-loom" role="progressbar" aria-label="Exporting" aria-valuenow="{round(v * 100)}" aria-valuemin="0" aria-valuemax="100">'
            f'<i style="--v:{v}" aria-hidden="true">{"<b></b>" * 9}</i><span>{round(v * 100)}\u2009%</span></span>')
def alerts(a): return button('vc-k', f'{g24("bell")}<span class="vc-n">3</span>', 'Alerts, 3 new')
def acct(a): return button('vc-k vc-acct', '<i>CA</i>', 'Account')
def panel(a, on=True): return button('vc-k', g24('panel-left'), 'Side panel', f'data-vw-panel aria-pressed="{"true" if on else "false"}"')

LABEL = {'min': 'Minimise', 'max': 'Maximise', 'full': 'Full screen', 'pin': 'Keep on top', 'fold': 'Collapse', 'snap': 'Snap layouts', 'close': 'Close'}
TOGGLED = {'max': 'restore', 'full': 'unfull', 'fold': 'unfold'}
SNAP = [[('Left half', 0, 0, .5, 1), ('Right half', .5, 0, .5, 1)],
        [('Left two thirds', 0, 0, .6667, 1), ('Right third', .6667, 0, .3333, 1)],
        [('Left third', 0, 0, .3333, 1), ('Middle third', .3333, 0, .3334, 1), ('Right third', .6667, 0, .3333, 1)],
        [('Left half', 0, 0, .5, 1), ('Top right', .5, 0, .5, .5), ('Bottom right', .5, .5, .5, .5)]]
def cap(act, cls='', attrs='', on=False, glyph=None):
    """A caption key; one that toggles carries both glyphs."""
    if glyph or act not in TOGGLED: inner = g12(glyph or act)
    else: inner = g12(act, 'vc-g-rest') + g12(TOGGLED[act], 'vc-g-alt')
    if act == 'pin': attrs += f' aria-pressed="{"true" if on else "false"}"'
    if act == 'fold': attrs += ' aria-expanded="true"'
    if act == 'snap': attrs += ' ' + POPUP
    key = button('vc-b' + (f' {cls}' if cls else ''), inner, LABEL[act], f'data-act="{act}" {attrs.strip()}'.strip())
    if act != 'snap': return key
    zones = ''.join('<div>' + ''.join(f'<button type="button" role="menuitem" aria-label="{n}" style="--x:{x};--y:{y};--w:{w};--h:{h}"></button>' for n, x, y, w, h in layout) + '</div>' for layout in SNAP)
    return opens(key, f'<div class="mnu vc-snap at-end" role="menu" aria-label="Snap layouts">{zones}</div>')
def caps(acts=('min', 'max', 'close'), on=()): return '<div class="vc-ctl">' + ''.join(cap(a, on=a in on) for a in acts) + '</div>'
MORE = '<div class="vc-mw vc-more" hidden>' + button('vc-k', g24('more'), 'More', POPUP) + '<div class="mnu at-end" role="menu" aria-label="More"></div></div>'
CROP = '<span class="vw-crop" aria-hidden="true"></span>'

PARTS = {'app': app, 'nav': nav, 'path': path, 'id': plate_id, 'menu': menubar, 'tabs': tabs, 'views': views, 'find': find, 'lock': lock, 'wins': wins, 'loom': loom, 'alerts': alerts, 'acct': acct, 'panel': panel}
KEYS = ('snap', 'pin', 'full', 'fold')

# ================================================================
# The chromes: where each part goes.
# ================================================================
CHROMES = {  # name, for, sample app, kanji
 'plate': ('Plate', 'Windows', 'nfty', '窓'), 'shoji': ('Shoji', 'macOS', 'kata', '林'), 'perch': ('Perch', 'Linux', 'crispr', '鳥'),
 'selvedge': ('Selvedge', 'our own', 'akira', '織'), 'studio': ('Studio', 'our own', 'akira', '仮想'), 'tool': ('Tool', 'palettes', 'tool', '具')}
def bar(chrome, has=(), a=None, on=('pin',), field=False, fit=True):
    a = a or APPS[CHROMES[chrome][2]]
    put = lambda *names: ''.join(PARTS[n](a) for n in names if n in has)
    keys = lambda *own: caps([k for k in KEYS if k in has] + list(own), on)
    middle = lambda: DRAG + (find(a, field) + DRAG if 'find' in has else '')
    more = MORE if fit else ''
    hdr = lambda inner: f'<header class="vc vc--{chrome}">{inner}</header>'
    where = path(a) if 'path' in has else sub(a)
    if chrome == 'plate':
        name = app(a) if 'app' in has else seal(a['k']) + text(a)
        return hdr(name + put('nav') + where + put('id', 'menu', 'tabs') + (DRAG + views(a) if 'views' in has else '') + middle() + put('loom', 'lock', 'wins', 'alerts', 'acct', 'panel') + more + keys('min', 'max', 'close'))
    if chrome == 'shoji':
        title = app(a) + sub(a) if 'app' in has else f'<span class="vc-mid">{text(a)}{sub(a)}</span>'
        end = f'<div class="vc-ctl">{"".join(cap(k, on=k in on) for k in KEYS if k in has)}</div>' if any(k in has for k in KEYS) else ''
        group = put('wins', 'alerts', 'acct')
        return hdr(f'<div class="vc-lead">{caps(("close", "min", "max"))}{DRAG}{put("panel")}</div>' + put('nav') + title + put('path', 'id', 'menu', 'tabs') + DRAG + (views(a) + DRAG if 'views' in has else '') +
                   put('loom', 'lock') + (find(a, field) if 'find' in has else '') + (f'<div class="vc-g">{group}</div>' if group else '') + more + end)
    if chrome == 'perch':
        name = '' if 'app' in has else seal(a['k'])
        return hdr(name + put('nav', 'app', 'path', 'id', 'menu', 'tabs') + DRAG + (views(a) if 'views' in has else f'<span class="vc-mid">{text(a)}{sub(a)}</span>') + DRAG + put('find', 'loom', 'lock', 'wins', 'alerts', 'acct', 'panel') + more + keys('min', 'max', 'close'))
    if chrome == 'selvedge':
        spine = f'<div class="vc vc--spine">{app(a) if "app" in has else seal(a["k"])}<span class="vc-nm" aria-hidden="true"><span>{a["n"]}</span></span>{put("views")}{DRAG}{put("loom", "alerts", "panel", "acct")}</div>'
        doc = path(a) if 'path' in has else f'<span class="vc-s"><small>Doc</small>{a["s"]}</span>'
        return spine + hdr(put('nav') + doc + put('id', 'menu', 'tabs') + middle() + put('lock', 'wins') + more + keys('min', 'max', 'close'))
    if chrome == 'studio':
        name = app(a) if 'app' in has else seal(a['k']) + text(a)
        return hdr(name + put('nav') + (where if 'path' in has or 'id' not in has else '') + put('id', 'menu', 'tabs') + (DRAG + views(a) if 'views' in has else '') + middle() + put('loom', 'lock', 'wins', 'alerts', 'acct', 'panel') + more + keys('min', 'max', 'close'))
    name = app(a) if 'app' in has else text(a)
    return hdr('<span class="vc-grip" aria-hidden="true"></span>' + name + put('nav', 'path', 'id', 'menu', 'tabs') + (DRAG + views(a) if 'views' in has else '') + middle() + put('loom', 'lock', 'wins', 'alerts', 'acct', 'panel') + more + keys('close'))

SIDE = lambda items: '<nav class="vb-side">' + ''.join(items) + '</nav>'
def sitem(icon, label, n='', on=False): return f'<a class="{"on" if on else ""}">{g24(icon,"")}{label}{f"<small>{n}</small>" if n else ""}</a>'
def tile(p, on=False):
    cells = ''.join(f'<b class="{c}"></b>' for c in p)
    return f'<div class="vb-tile{" on" if on else ""}"><i>{cells}</i></div>'
PAT = [['', 'c', 'o', '', 'o', '', '', '', 'o'], ['', 'o', 'c', 'o', '', '', 'o', '', ''], ['', 'o', 'o', 'c', '', 'o', 'o', 'o', ''], ['', '', 'o', '', 'c', '', 'o', 'o', '']]
def stat(lbl, v, u, p, hot=False): return f'<div class="vb-stat{" hot" if hot else ""}"><small>{lbl}</small><b>{v}<em>{u}</em></b><i style="--v:{p}%"></i></div>'

def w(cls, header, body, foot=''):
    return f'<div class="vw {cls}">{header}{body}{foot}</div>'
def foot(l, r): return f'<footer class="vw-foot"><span class="ok">{l}</span><span class="r">{r}</span></footer>'
def label(n, kj, name, note): return f'<div class="vwg-k"><b>{n:02d}</b><span class="vwg-kj" lang="ja">{kj}</span><span class="vwg-nm">{name}</span><span class="vwg-nt">{note}</span></div>'

EDGES = '<div class="vw-edges{}" aria-hidden="true">' + ''.join(f'<i data-edge="{e}"></i>' for e in ('n', 'ne', 'e', 'se', 's', 'sw', 'w', 'nw')) + '</div>'
GRIP = '<span class="vw-grip" data-edge="se" aria-hidden="true"><svg viewBox="0 0 12 12"><path d="M11 4L4 11M11 8L8 11"/></svg></span>'
FRAME = {'studio': 'vw--studio', 'tool': 'vw--tool'}
def win(chrome, has=(), body='', foot_='', cls='', attrs='', edges='', a=None, side='', on=('pin',), field=False, fit=True):
    """A window: its frame, bar and body, with the parts it has. edges is 'on', or 'show' to hatch them."""
    side = side.replace('class="vb-side"', 'class="vb-side" data-vw-side') if side else ''
    rim = EDGES.format(' show' if edges == 'show' else '') if edges else ''
    name = ' '.join(c for c in ('vw', FRAME.get(chrome, ''), cls) if c)
    return f'<div class="{name}"{attrs}>{CROP if "crop" in has else ""}{bar(chrome, has, a, on, field, fit)}<div class="vw-body">{side}{body}</div>{foot_}{GRIP if "grip" in has else ""}{rim}</div>'

# What each sample app shows.
NFTY = '<div class="vb-main"><div class="vb-ttl"><b>Library</b><small>128 wallpapers · newest first</small></div><div class="vb-grid">' + ''.join(tile(p, i == 1) for i, p in enumerate(PAT)) + '</div></div>'
NFTY_SIDE = SIDE([sitem('grid', 'Library', '128', True), sitem('star', 'Favourites', '12'), sitem('clock', 'Recent'), sitem('folder', 'Exports')])
KATA = '<div class="vb-main"><div class="vb-stats">' + stat('CPU', '61', '°C', 61) + stat('GPU', '54', '°C', 54) + stat('Fan 2', '1,240', 'rpm', 48) + stat('Load', '82', '%', 82, True) + '</div></div>'
KATA_SIDE = SIDE(['<div class="vb-h">Akira</div>', sitem('cpu', 'Sensors', '', True), sitem('fan', 'Fans'), sitem('bell', 'Events', '3'), '<div class="vb-h">Devices</div>', sitem('monitor', 'studio-win'), sitem('monitor', 'studio-mac')])
def listing(rows, on=0): return '<div class="vb-list">' + ''.join(f'<a class="{"on" if i == on else ""}"><code>{a}</code><span>{b}</span><small>{c}</small><small>{d}</small></a>' for i, (a, b, c, d) in enumerate(rows)) + '</div>'
CRISPR = '<div class="vb-main">' + listing([('.PNG', 'wall-01.png', '8.4 MB', 'Today'), ('.SVG', 'loom-mark.svg', '12 KB', 'Yesterday'), ('.JSON', 'preset.json', '2 KB', '18 Dec'), ('.ZIP', 'export-26-12.zip', '212 MB', '18 Dec')], 1) + '</div>'
AKIRA = ('<div class="vb-main vb-two">' + listing([('T01', 'CPU package', '61 °C', ''), ('T02', 'GPU core', '54 °C', ''), ('T03', 'VRM', '88 °C', ''), ('T04', 'NVMe 0', '41 °C', '')]) +
         '<dl class="vb-kv"><dt>Thread</dt><dd>cpu.package.temp</dd><dt>Rate</dt><dd>1 Hz</dd><dt>Alert</dt><dd>above 85 °C</dd><dt>Source</dt><dd>ETW · Ryzen SMU</dd><dt>Loom</dt><dd>F-01 fabric</dd></dl></div>')
TOOL = '<div class="vb-tool"><label>Grain<span class="iw sm"><input value="12 %" aria-label="Grain"></span></label><label>Dither<span class="ch"><span class="swi on"></span></span></label></div>'
DEFAULT = {  # the parts each chrome shows in the previews
 'plate': ('nav', 'path', 'lock', 'wins', 'full', 'foot', 'grip'), 'shoji': ('panel', 'nav', 'find', 'alerts'), 'perch': ('nav', 'app', 'views', 'alerts', 'foot'),
 'selvedge': ('app', 'views', 'id', 'loom', 'pin', 'foot'), 'studio': ('id', 'tabs', 'pin', 'crop', 'foot'), 'tool': ('fold',)}
def sample(chrome, has=None, cls='', side=True, **more):
    has = DEFAULT[chrome] if has is None else has
    body, panel_ = {'plate': (NFTY, NFTY_SIDE), 'shoji': (KATA, KATA_SIDE), 'perch': (CRISPR, ''), 'selvedge': (AKIRA, ''), 'studio': (AKIRA, ''), 'tool': (TOOL, '')}[chrome]
    line = {'plate': foot('Ready', '2.13.0 · Windows 11'), 'shoji': foot('Live', '26 sensors · 1 Hz'), 'perch': foot('Saved', '0.3.0 · GNOME 47'), 'selvedge': foot('Loom online', '1.4.1 · fabric'), 'studio': foot('Loom online', '1.4.1 · fabric'), 'tool': foot('Lid', '49 variants')}[chrome]
    return win(chrome, has, body, line if 'foot' in has else '', cls, side=panel_ if side else '', **more)

# ================================================================
# AppWindow: eight designs, each shown as a working app.
# ================================================================
parts = []
NOTE = {
 'plate': 'NFTY · cells split by hairlines, the mark in the corner, a carmine line round the window in use',
 'shoji': 'Kata · the side panel runs up through the bar and holds three square lights',
 'perch': 'CRISPR · one tall header, the pages of the app in the middle, Close the one solid plate',
 'selvedge': 'Akira · a dark spine with the carmine bar, the name, the pages and the work under way',
 'studio': 'Akira · the house style: ink bar in both themes, plate id, tabs in the bar, crop marks'}
for i, c in enumerate(('plate', 'shoji', 'perch', 'selvedge', 'studio')):
    name, for_, _, kj = CHROMES[c]
    parts.append(label(i + 1, kj, f'{name} · {for_}' if for_ != 'our own' else f'Vaporsoft {name}', NOTE[c]) + sample(c))
# Tool and dialog side by side
tool = (label(6, '具', 'Tool palette', 'NFTY inspector · 26 px bar, grip, collapse and close, dashed when floating') + '<div style="display:flex;gap:20px;flex-wrap:wrap;align-items:flex-start">' +
  sample('tool') + win('tool', ('fold',), '<div class="vb-tool"><label>Opacity<span class="iw sm"><input value="64 %" aria-label="Opacity"></span></label></div>', cls='float', a=dict(APPS['tool'], n='Layers · floating')) + '</div>')
dlg = (label(7, '問', 'Dialog', 'Close only, kanji mark, carmine rule on the leading edge') +
  w('vw--dlg', '<header class="vc vc--dlg"><span class="vc-kj" lang="ja" aria-hidden="true">消</span><span class="vc-t">Delete 3 exports?</span><div class="vc-ctl">' + cap('close') + '</div></header>',
  '<div class="vw-body" style="display:block"><p class="vw-dlg-b" style="margin:0">loom-4k.png and 2 more will be removed from this computer. You can\'t undo this.</p><div class="vw-dlg-f"><a class="btn sm">Cancel</a><a class="btn sm d">Delete 3 files</a></div></div>'))
parts.append('<div class="vwg-2"><div>' + tool + '</div><div>' + dlg + '</div></div>')
# Terminal
term_tabs = '<nav class="vc-tabs" role="tablist"><button class="vc-tab" role="tab" aria-selected="true"><span class="p">&gt;_</span>pwsh · kata</button><button class="vc-tab" role="tab" aria-selected="false"><span class="p">$</span>bash · studio-mac</button></nav><button class="vc-add" aria-label="New tab">' + g12('plus') + '</button>'
parts.append(label(8, '端', 'Terminal', 'Kata CLI · the tab strip is the title bar, carmine marks the live shell') + w('vw--term',
  '<header class="vc vc--term">' + term_tabs + caps() + '</header>',
  '<div class="vw-body" style="display:block"><pre><span class="p">PS&gt;</span> akira sensors --group cpu,gpu\n<span class="m"># 2 groups · 1 Hz · ETW</span>\ncpu.package.temp   61.5 °C\ngpu.core.temp      54.0 °C\n<span class="ok">✓ loom online</span>\n<span class="p">PS&gt;</span> <span class="cur"></span></pre></div>'))
# Browser
web_tabs = f'<nav class="vc-tabs" role="tablist"><button class="vc-tab" role="tab" aria-selected="true">{seal("仮")}Vaporsoft · Akira</button><button class="vc-tab" role="tab" aria-selected="false">{seal("彩")}NFTY releases</button></nav>'
parts.append(label(9, '網', 'Browser', 'vaporsoft.dev · square tabs over an address bar, the active tab joins the page') + w('',
  '<header class="vc vc--web">' + web_tabs + caps() + '</header><div class="vw-addr"><button class="vc-k" aria-label="Back">' + g24('chevron-left') + '</button><button class="vc-k" aria-label="Forward">' + g24('chevron-right') + '</button><button class="vc-k" aria-label="Reload">' + g24('refresh') + '</button><span class="vw-url">' + g24('lock') + '<b>vaporsoft.dev</b>/akira<span class="vw-url-k" lang="ja">彰</span></span></div>',
  '<div class="vw-body"><div class="vb-main"><div class="vb-ttl"><b>Akira</b><small>Hardware fabric · 1.4.1</small></div><div class="vb-stats">' + stat('Snapshot types', '26', '', 100) + stat('Providers', '1', '', 33) + stat('Surfaces', '2', '', 66) + stat('Licence', 'MIT', '', 100) + '</div></div></div>'))
# Not in use
parts.append(label(10, '静', 'Not in use', 'Click a window to bring it forward: the carmine moves, the others go quiet') +
  '<div class="vwg" style="gap:12px">' + sample('plate', ('nav', 'path'), 'is-min', side=False) + sample('shoji', ('nav',), 'un is-min no-side', side=False) + sample('perch', ('nav',), 'un is-min') + sample('selvedge', ('pin',), 'un is-min') + sample('studio', ('id', 'pin'), 'un is-min') + '</div>')
# Control states
def strow(chrome):
    acts = {'shoji': ('close', 'min', 'max'), 'studio': ('pin', 'min', 'max', 'close'), 'tool': ('fold', 'close')}.get(chrome, ('min', 'max', 'close'))
    hot = 'fold' if chrome == 'tool' else 'max'
    def cell(states=None, un=False):
        keys = '<div class="vc-ctl">' + ''.join(cap(k, (states or {}).get(k, '')) for k in acts) + '</div>'
        if chrome == 'shoji': keys = f'<div class="vc-lead">{keys}</div>'
        return f'<div class="vw{" un" if un else ""}"><div class="vc vc--{chrome}">{keys}</div></div>'
    return f'<div class="lbl">{CHROMES[chrome][0]}</div>' + cell() + cell({hot: 'is-hover'}) + cell({hot: 'is-press'}) + cell({'close': 'is-hover'}) + cell(un=True)
parts.append(label(11, '態', 'Control states', 'Every key is a real button: hover, press and close hover work live') +
  '<div class="vst"><div>Chrome</div><div>Rest</div><div>Hover</div><div>Pressed</div><div>Close hover</div><div>Not in use</div>' + ''.join(strow(c) for c in CHROMES) + '</div>')

def write(name, subtitle, body, height, kanji='', eyebrow='', pid=''):
    f = C / name / 'preview.html'
    if f.exists():  # keep the chapter head the page has
        old = f.read_text(encoding='utf-8')
        ch9 = re.search(r'<div class="ch9">.*?<!--/ch9-->', old, re.S).group(0)
        ch9 = re.sub(r'<p class="ch9-s">.*?</p>', f'<p class="ch9-s">{subtitle}</p>', ch9)
    else:
        ch9 = f'<div class="ch9"><span class="ch9-k" lang="ja" aria-hidden="true">{kanji}</span><span class="ch9-e">{eyebrow}</span><i class="pid">{pid}</i><p class="ch9-s">{subtitle}</p></div><!--/ch9-->'
    f.parent.mkdir(exist_ok=True)
    html = f'<!-- @dsCard group="Windows and surfaces" height={height} subtitle="{subtitle}" -->\n<div class="dual one st"><div data-theme="">{ch9}{body}</div></div>\n'
    f.write_text(html, encoding='utf-8', newline='\n')
    print(name, 'written', len(html))
write('AppWindow', 'Nine window designs, each shown as a working app: Plate, Shoji, Perch, Selvedge, Studio, Tool, Dialog, Terminal and Browser',
      '<div class="vwg">' + ''.join('<section>' + p + '</section>' for p in parts) + '</div>', 3000)

# The title bars of the page examples.
for name, c, a in (('AppShell', 'plate', dict(APPS['nfty'], s='Library')), ('SettingsScreen', 'plate', dict(APPS['nfty'], n='Settings', s='NFTY')),
                   ('KataConsole', 'studio', dict(APPS['kata'])), ('NftyExport', 'plate', dict(APPS['nfty'], s='Wallpapers'))):
    f = C / name / 'preview.html'
    html, n = re.subn(r'<header class="vc vc--in.*?</header>', lambda _: bar(c, ('id',) if c == 'studio' else (), a, fit=False).replace('<header class="vc', '<header class="vc vc--in'), f.read_text(encoding='utf-8'), count=1, flags=re.S)
    if not n: raise SystemExit(f'{name}: no title bar found')
    f.write_text(html, encoding='utf-8', newline='\n')

# ================================================================
# WindowChrome: the chromes for a window of your own.
# ================================================================
def pane(text_): return f'<p class="wc-p">{text_}</p>'
def sect(n, kj, name, note, body): return '<section>' + label(n, kj, name, note) + body + '</section>'
def cap_(name, note): return f'<p class="wc-cap"><b>{name}</b>{note}</p>'
def themed(kit): return '<div class="wc-themes">' + ''.join(f'<div class="wc-th" data-theme="{t}"><span class="wc-th-l">{t}</span><div class="vwg">{kit}</div></div>' for t in ('light', 'dark')) + '</div>'

def chrome_kit():
    out = []
    ABOUT = {
     'plate': 'Cells split by hairlines, like a spec chip. The mark sits flush in the corner, and one carmine line closes the frame of the window in use.',
     'shoji': 'Two screens side by side: the side panel runs up through the bar. Its three lights differ by shape as well as colour.',
     'perch': 'One tall header with no line under it. The pages of the app stand in the middle with the carmine line under the one you are on.',
     'selvedge': 'The window is the logo: a dark spine with the carmine bar, and a small carmine square at the top right.',
     'studio': 'Ink in both themes, display type and a carmine hairline. The signature of the Vaporsoft apps.',
     'tool': 'A small palette with a grip. It folds to its bar.'}
    # 01 The six chromes, in use and not
    rows = ''
    for c, (name, for_, _, _) in CHROMES.items():
        quiet = [p for p in DEFAULT[c] if p != 'panel']
        rows += ('<div>' + cap_(f'{name} · {for_}', ABOUT[c]) + f'<div class="wc-pair{" wc-pair--even" if c == "tool" else ""}">' + sample(c) + sample(c, quiet, 'un no-side', side=False) + '</div></div>')
    out.append(sect(1, '型', 'The chromes', 'Six title bars and frames. Pick one for the whole app; the second window shows it not in use', '<div class="wc-stack">' + rows + '</div>'))
    # 02 Anatomy
    parts_dl = [('vw', 'Frame, closed on all sides'), ('vc vc--plate', 'Title bar, with the class of its chrome; .vc-drag fills the free space you grab'),
                ('vc-brand', 'App mark and name as one button: the app menu, or home'), ('vc-menu · vc-mi', 'Menu bar in the title bar, role=menubar'),
                ('vc-find', 'Search or command field'), ('vc-k', 'Square keys before the captions'), ('vc-more', 'Takes what doesn\'t fit, by the width of the window'),
                ('vc-ctl · vc-b', 'Caption keys: snap, pin, full screen, collapse, minimise, maximise, close'), ('vw-foot', 'Status line'), ('vw-edges · vw-grip', 'Resize edges (shown hatched here) and corner grip')]
    anat = '<dl class="wc-parts">' + ''.join(f'<dt><b>{i + 1:02d}</b><code>.{c}</code></dt><dd>{d}</dd>' for i, (c, d) in enumerate(parts_dl)) + '</dl>'
    out.append(sect(2, '体', 'Anatomy', 'Built left to right, with the caption keys last. What you can add is in Chrome Parts',
        win('plate', ('app', 'menu', 'find', 'alerts', 'panel', 'snap', 'pin', 'full', 'grip'), anat, foot('Ready', '2.13.0'), edges='show', field=True)))
    # 03 Caption keys
    rows = [('Minimise', 'min', 'min'), ('Maximise', 'max', 'max'), ('Restore', 'max', 'restore'), ('Full screen', 'full', 'full'), ('Exit full screen', 'full', 'unfull'),
            ('Keep on top', 'pin', 'pin'), ('Collapse', 'fold', 'fold'), ('Expand', 'fold', 'unfold'), ('Snap layouts', 'snap', 'snap'), ('Close', 'close', 'close')]
    def ck(name, act, glyph, cls='', attrs=''):
        key = button('vc-b' + (f' {cls}' if cls else ''), g12(glyph), name, f'data-act="{act}"' + (f' {attrs}' if attrs else ''))
        return f'<div><div class="vc vc--plate"><div class="vc-ctl">{key}</div></div></div>'
    grid = '<div class="vst wc-keys"><div>Key</div><div>Rest</div><div>Hover</div><div>Pressed</div><div>Focus</div><div>Disabled</div>'
    for name, act, glyph in rows:
        grid += f'<div class="lbl">{name}<code>{act}</code></div>' + ck(name, act, glyph, attrs='aria-pressed="true"' if act == 'pin' else '') + ck(name, act, glyph, 'is-hover') + ck(name, act, glyph, 'is-press') + ck(name, act, glyph, 'is-focus') + ck(name, act, glyph, attrs='disabled')
    out.append(sect(3, '鍵', 'Caption keys', 'Square cells, bare 12 px glyphs. Close turns carmine; a pinned key shows carmine at rest', '<div class="wc-scroll">' + grid + '</div></div>'))
    # 04 Frame states
    st = [('In use', '', 'Carmine and full ink mark the window in use'), ('Not in use', 'un', 'Bar drops to the page ground, glyphs to mute'), ('Maximised', 'is-max', 'Restore glyph; edges and grip switch off'),
          ('Full screen', 'is-full', 'No border; maximise hides; exit glyph'), ('Rolled up', 'is-min', 'Only the bar stays'), ('Moving', 'is-dragging', 'Lifted while the bar is dragged')]
    note = dict(APPS['kata'], s='sensors')
    out.append(sect(4, '態', 'Frame states', 'Classes on .vw. A host reports its real state with a vs:window-state event, which sets them',
        '<div class="wc-tiles">' + ''.join('<div>' + cap_(n, d) + win('plate', ('full', 'grip'), pane('Window body'), cls=cls, edges='on', a=note) + '</div>' for n, cls, d in st) + '</div>'))
    # 05 Narrow windows
    many = ('app', 'nav', 'path', 'views', 'find', 'loom', 'lock', 'wins', 'alerts', 'acct', 'pin', 'full')
    out.append(sect(5, '幅', 'Narrow windows', 'The same bar at three widths. What doesn\'t fit moves into the More key, by the width of the window',
        '<div class="wc-stack">' + ''.join(f'<div class="wc-w wc-w--{s}">{win("plate", many, a=APPS["nfty"], cls="is-min")}</div>' for s in 'lms') + '</div>'))
    # 06 Resize and move, live
    desk = ('<div class="wc-desk">' +
            win('plate', ('snap', 'pin', 'grip'), pane('Drag this bar. Double-click it to maximise. Pull any edge or the grip. Snap it to a side. Tab to a key and press it.'), cls='wc-w1', attrs=' data-vw-drag data-vw-resize', edges='on', a=dict(APPS['kata'], s='sensors · live'), on=()) +
            win('tool', ('fold',), pane('A tool palette: collapse folds it to its bar.'), cls='un wc-w2', attrs=' data-vw-drag data-vw-resize', edges='on') + '</div>')
    out.append(sect(6, '動', 'Move and resize, live', 'data-vw-drag moves a window by its bar, data-vw-resize lets its edges and grip resize it. Click a window to bring it forward', desk))
    # 07 Shell
    shell = ('<div class="wc-host"><span class="wc-host-l">Host window · 100% of the viewport</span>' +
             win('selvedge', ('app', 'views', 'menu', 'alerts'), pane('The bar and the spine are the OS drag region (app-region: drag); their keys, menus and fields are not. Edges sit just inside the window.'), foot('Ready', 'Electron · Tauri · WebView2'), cls='vw--shell', edges='show') + '</div>')
    out.append(sect(7, '殻', 'Shell window', '.vw--shell: the frame is the whole window of an Electron, Tauri or WebView2 app', shell))
    return ''.join(out)
write('WindowChrome', 'Six title bars and frames for a window of your own: Plate, Shoji, Perch, Selvedge, Studio and Tool, with every window state', themed(chrome_kit()), 7600)

# ================================================================
# ChromeParts: each part in every chrome.
# ================================================================
GROUPS = [
 ('名', 'Name and place', [('app', 'App menu', 'The mark and name of the app, with an arrow because it opens a menu.'), ('nav', 'Back and forward', 'Steps through where you have been.'),
                          ('path', 'Path', 'Where you are. Each step is a button.'), ('id', 'Plate id', 'A document number between corner marks.')]),
 ('巡', 'Getting around', [('menu', 'Menu bar', 'File, Edit and the rest, inside the bar.'), ('tabs', 'Tabs', 'Open documents, with a key for a new one.'),
                          ('views', 'View switcher', 'Two to five main pages of an app.'), ('find', 'Command field', 'Opens the command palette, or searches.')]),
 ('況', 'State and people', [('lock', 'Read-only switch', 'Shows whether the document can be edited, and is the switch.'), ('wins', 'Other windows', 'Counts the other windows of the app and brings one forward.'),
                            ('loom', 'Loom progress', 'Work in the background as nine squares that fill one after the other.'), ('alerts', 'Alerts', 'A bell with a count.'),
                            ('acct', 'Account', 'Who is signed in, as a square tile.'), ('panel', 'Side panel', 'Shows and hides the side panel.')]),
 ('鍵', 'Window keys', [('pin', 'Pin to top', 'Keeps the window above the others.'), ('full', 'Full screen', 'Fills the display, and shows the way back.'),
                       ('fold', 'Roll up', 'Folds the window to its bar.'), ('snap', 'Snap layouts', 'Places on the screen for this window.')]),
 ('枠', 'Frame', [('foot', 'Status line', 'State on the left, facts on the right.'), ('grip', 'Resize grip', 'A corner to pull, over the status line.'), ('crop', 'Crop marks', 'Two carmine corners outside the frame.')])]
SPINE = {'app', 'views', 'loom', 'alerts', 'acct', 'panel'}
def cell(part_, c):
    """One part alone in a bar of the chrome."""
    a = APPS[CHROMES[c][2]]
    if part_ in ('foot', 'grip', 'crop'):
        inner = f'<div class="vw{" " + FRAME[c] if c in FRAME else ""}">{CROP if part_ == "crop" else ""}<div class="wc-blank"></div>{"" if part_ == "crop" else foot("Ready", "1.4")}{GRIP if part_ == "grip" else ""}</div>'
    else:
        kind = 'spine' if c == 'selvedge' and part_ in SPINE else c
        if part_ in KEYS: inner = f'<div class="vc-ctl">{cap(part_, on=False)}{cap(part_, on=True) if part_ == "pin" else ""}</div>'
        else: inner = PARTS[part_](a) + (lock(a, True) if part_ == 'lock' else '')
        inner = f'<div class="vc vc--{kind}">{inner}</div>'
    return f'<div class="wc-cell">{inner}<small>{CHROMES[c][0]}</small></div>'
def state_rows():
    states = [('Rest', '', ''), ('Hover', 'is-hover', ''), ('Pressed', 'is-press', ''), ('Focus', 'is-focus', ''), ('On', '', 'on'), ('Not in use', '', 'un'), ('Off', '', 'off')]
    out = '<div class="wc-states"><div>Chrome</div>' + ''.join(f'<div>{n}</div>' for n, _, _ in states)
    for c, (name, *_) in CHROMES.items():
        out += f'<div class="lbl">{name}</div>'
        for n, cls, k in states:
            on = 'true' if k in ('on', 'un') else 'false'
            key = button('vc-k' + (f' {cls}' if cls else ''), g24('panel-left'), f'Side panel, {n.lower()}', f'aria-pressed="{on}"' + (' disabled' if k == 'off' else ''))
            pin = cap('pin', cls, 'disabled' if k == 'off' else '', on == 'true')
            out += f'<div><div class="vw{" un" if k == "un" else ""}{" " + FRAME[c] if c in FRAME else ""}"><div class="vc vc--{c}">{key}<div class="vc-ctl">{pin}</div></div></div></div>'
    return out + '</div>'
def parts_kit():
    out = [sect(1, '合', 'Mix them', 'Any part goes in any chrome. Here Shoji takes the crop marks of Studio, and Studio the path of Plate',
                '<div class="wc-stack"><div>' + win('shoji', ('panel', 'nav', 'path', 'lock', 'alerts', 'pin', 'crop'), KATA, side=KATA_SIDE) + '</div><div>' + win('studio', ('app', 'nav', 'path', 'loom', 'wins', 'snap', 'pin', 'full'), AKIRA) + '</div></div>')]
    for i, (kj, name, items) in enumerate(GROUPS):
        body = ''.join(f'<div class="wc-part{" wc-part--wide" if p in ("path", "menu", "tabs", "views", "find", "lock") else ""}">' + cap_(n, d) + '<div class="wc-cells">' + ''.join(cell(p, c) for c in CHROMES) + '</div></div>' for p, n, d in items)
        out.append(sect(i + 2, kj, name, {'Name and place': 'Which app, which document, and the way back', 'Getting around': 'Menus, documents, pages and search', 'State and people': 'What is going on, and who is here',
                                         'Window keys': 'Added before minimise, maximise and close', 'Frame': 'What stands round and below the page'}[name], f'<div class="wc-stack">{body}</div>'))
    out.append(sect(7, '態', 'States', 'A key of the bar and a key of the window, in every chrome', '<div class="wc-scroll">' + state_rows() + '</div>'))
    return ''.join(out)
write('ChromeParts', '21 parts to add to a title bar: app menu, path, tabs, views, read-only switch, pin and more, each in every chrome', themed(parts_kit()), 8200,
      '部', '<b>10</b>Windows and surfaces<em>/</em>Windows and panes', 'VS-WS-21')
