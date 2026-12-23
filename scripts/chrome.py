"""Window chrome v11: writes components/AppWindow/preview.html and swaps the
old title bars in the template cards for the new chrome.
Also writes components/WindowChrome/preview.html, the chrome kit showcase.
Run: python3 scripts/chrome.py"""
import re, pathlib
ROOT = pathlib.Path(__file__).resolve().parent.parent
C = ROOT / 'components'

G12 = {  # 12 px window glyphs, 1 px stroke, square caps
 'min': 'M2 6.5h8', 'max': 'M2.5 2.5h7v7h-7z', 'close': 'M2.5 2.5l7 7M9.5 2.5l-7 7',
 'pin': 'M4 1.5h4M5 1.5v4L3 7.5h6L7 5.5v-4M6 7.5v3.5', 'fold': 'M3 4.5l3 3 3-3', 'zoom': 'M6 2.5v7M2.5 6h7',
 'restore': 'M4.5 2.5h5v5M2.5 4.5h5v5h-5z', 'full': 'M2 5V2h3M7 2h3v3M10 7v3H7M5 10H2V7', 'unfull': 'M4.5 1.5v3h-3M7.5 1.5v3h3M10.5 7.5h-3v3M1.5 7.5h3v3', 'unfold': 'M3 7.5l3-3 3 3'}
G24 = {
 'back': 'M15 5L8 12L15 19', 'fwd': 'M9 5L16 12L9 19', 'menu': 'M4 7h16M4 12h16M4 17h16', 'reload': 'M19 12a7 7 0 1 1-2.05-4.95M19 4v4h-4',
 'grid': 'M4 4h6v6h-6ZM14 4h6v6h-6ZM4 14h6v6h-6ZM14 14h6v6h-6Z', 'star': 'M12 3l2.6 5.6 6.1.7-4.5 4.2 1.2 6L12 16.6 6.6 19.5l1.2-6L3.3 9.3l6.1-.7Z',
 'clock': 'M3 12a9 9 0 1 0 18 0a9 9 0 1 0 -18 0M12 7v5l3 3', 'folder': 'M3 6h6l2 2h10v11h-18Z', 'chip': 'M7 7h10v10h-10ZM10 3v4M14 3v4M10 17v4M14 17v4M3 10h4M3 14h4M17 10h4M17 14h4',
 'fan': 'M12 12m-2 0a2 2 0 1 0 4 0a2 2 0 1 0-4 0M12 10C12 5 8 4 6 6M14 12c5 0 6 4 4 6M10 13c-3 4-7 3-7 0', 'bell': 'M6 16V11a6 6 0 0 1 12 0v5l2 2H4ZM10 21h4',
 'monitor': 'M3 4h18v12h-18ZM8 20h8M12 16v4', 'lock': 'M5 11h14v10h-14ZM8 11V8a4 4 0 0 1 8 0v3', 'plus': 'M12 5v14M5 12h14', 'search': 'M4 11a7 7 0 1 0 14 0a7 7 0 1 0 -14 0M16 16l4.5 4.5',
 'trash': 'M4 7h16M9 7V4h6v3M6 7l1 13h10l1-13',
 'panel': 'M3 4h18v16h-18ZM15 4v16', 'play': 'M7 5l12 7-12 7Z', 'split': 'M3 4h18v16h-18ZM12 4v16',
}
def g12(n): return f'<svg viewBox="0 0 12 12" aria-hidden="true"><path d="{G12[n]}"/></svg>'
def g24(n, cls='i'): return f'<svg class="{cls}" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="square" stroke-linejoin="miter" aria-hidden="true"><path d="{G24[n]}"/></svg>'
def key(act, label, st=''):
    glyph = {'min': 'min', 'max': 'max', 'close': 'close', 'pin': 'pin', 'fold': 'fold'}[act]
    if act == 'max' and 'mac' in st: glyph = 'zoom'
    s = st.replace('mac', '').strip()
    return f'<button class="vc-b{(" "+s) if s else ""}" data-act="{act}" aria-label="{label}">{g12(glyph)}</button>'
def ctl(acts=('min', 'max', 'close'), states=None, mac=False):
    labels = {'min': 'Minimise', 'max': 'Maximise', 'close': 'Close', 'pin': 'Keep on top', 'fold': 'Collapse'}
    states = states or {}
    return '<div class="vc-ctl">' + ''.join(key(a, labels[a], (states.get(a, '') + (' mac' if mac else ''))) for a in acts) + '</div>'
def seal(k): return f'<span class="vc-seal" lang="ja" aria-hidden="true">{k}</span>'

def bar(kind, k='仮', title='', sub='', extra='', states=None, acts=None):
    if kind == 'win':
        return f'<header class="vc vc--win">{seal(k)}<span class="vc-t">{title}</span><span class="vc-s">{sub}</span>{extra}{ctl(acts or ("min","max","close"), states)}</header>'
    if kind == 'mac':
        return f'<header class="vc vc--mac">{ctl(("close","min","max"), states, mac=True)}<span class="vc-mid">{seal(k)}<span class="vc-t">{title}</span><span class="vc-s">{sub}</span></span>{extra}</header>'
    if kind == 'gnome':
        return (f'<header class="vc vc--gnome"><button class="vc-k" aria-label="Back">{g24("back","")}</button>'
                f'<span class="vc-mid"><span class="vc-t">{title}</span><span class="vc-s">{sub}</span></span>'
                f'<button class="vc-k" aria-label="Main menu">{g24("menu","")}</button>{ctl(acts or ("min","max","close"), states)}</header>')
    if kind == 'studio':
        return f'<header class="vc vc--studio">{seal(k)}<span class="vc-t">{title}</span><span class="vc-id">{sub}</span>{extra}{ctl(acts or ("pin","min","max","close"), states)}</header>'
    if kind == 'tool':
        return f'<header class="vc vc--tool"><span class="vc-grip" aria-hidden="true"></span><span class="vc-t">{title}</span>{ctl(acts or ("fold","close"), states)}</header>'
    raise ValueError(kind)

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

parts = []
# 01 Windows
parts.append(label(1, '窓', 'Windows', 'NFTY · Mica bar, kanji seal, 46 px caption keys, close turns carmine') + w('',
  bar('win', '彩', 'NFTY', 'loom-wallpaper.nfty'),
  '<div class="vw-body">' + SIDE([sitem('grid', 'Library', '128', True), sitem('star', 'Favourites', '12'), sitem('clock', 'Recent'), sitem('folder', 'Exports')]) +
  '<div class="vb-main"><div class="vb-ttl"><b>Library</b><small>128 wallpapers · newest first</small></div><div class="vb-grid">' +
  ''.join(tile(p, i == 1) for i, p in enumerate(PAT)) + '</div></div></div>', foot('Ready', '2.13.0 · Windows 11')))
# 02 macOS
parts.append(label(2, '林', 'macOS', 'Kata · three square keys, close in carmine, glyphs on hover, centred title') + w('',
  bar('mac', '仮', 'Kata', 'Sensors · live'),
  '<div class="vw-body">' + SIDE(['<div class="vb-h">Akira</div>', sitem('chip', 'Sensors', '', True), sitem('fan', 'Fans'), sitem('bell', 'Events', '3'), '<div class="vb-h">Devices</div>', sitem('monitor', 'CORDERRO-PC'), sitem('monitor', 'studio-mac')]) +
  '<div class="vb-main"><div class="vb-stats">' + stat('CPU', '61', '°C', 61) + stat('GPU', '54', '°C', 54) + stat('Fan 2', '1,240', 'rpm', 48) + stat('Load', '82', '%', 82, True) + '</div></div></div>'))
# 03 Linux
rows = [('.PNG', 'wall-01.png', '8.4 MB', 'Today'), ('.SVG', 'loom-mark.svg', '12 KB', 'Yesterday'), ('.JSON', 'preset.json', '2 KB', '18 Dec'), ('.ZIP', 'export-26-12.zip', '212 MB', '18 Dec')]
parts.append(label(3, '鳥', 'Linux · GNOME', 'CRISPR · header bar holds the app buttons, window keys in one square cluster') + w('',
  bar('gnome', '形', 'CRISPR', 'studio · 4 assets'),
  '<div class="vw-body"><div class="vb-main"><div class="vb-list">' + ''.join(f'<a class="{"on" if i==1 else ""}"><code>{a}</code><span>{b}</span><small>{c}</small><small>{d}</small></a>' for i, (a, b, c, d) in enumerate(rows)) + '</div></div></div>',
  foot('Saved', '0.3.0 · GNOME 47')))
# 04 Studio
tabs = '<nav class="vc-tabs" role="tablist"><button class="vc-tab" role="tab" aria-selected="true">Sensors<kbd>1</kbd></button><button class="vc-tab" role="tab" aria-selected="false">Fans<kbd>2</kbd></button><button class="vc-tab" role="tab" aria-selected="false">Events<kbd>3</kbd></button></nav>'
parts.append(label(4, '仮想', 'Vaporsoft Studio', 'Akira · the house style: ink bar in both themes, plate id, tabs in the bar, crop marks') + w('vw--studio',
  '<span class="vw-crop" aria-hidden="true"></span>' + bar('studio', '明', 'Akira', 'VS-AK-01', tabs, {'pin': 'on'}),
  '<div class="vw-body"><div class="vb-main" style="grid-template-columns:1fr 1fr;display:grid"><div class="vb-list">' +
  ''.join(f'<a class="{"on" if i==0 else ""}"><code>T{i+1:02d}</code><span>{n}</span><small>{v}</small><small></small></a>' for i, (n, v) in enumerate([('CPU package', '61 °C'), ('GPU core', '54 °C'), ('VRM', '88 °C'), ('NVMe 0', '41 °C')])) +
  '</div><dl class="vb-kv" style="border:1px solid var(--line);margin:0"><dt>Thread</dt><dd>cpu.package.temp</dd><dt>Rate</dt><dd>1 Hz</dd><dt>Alert</dt><dd>above 85 °C</dd><dt>Source</dt><dd>ETW · Ryzen SMU</dd><dt>Loom</dt><dd>F-01 fabric</dd></dl></div></div>',
  foot('Loom online', '1.4.1 · fabric')))
# 05 Tool + 07 Dialog side by side
tool = (label(5, '具', 'Tool palette', 'NFTY inspector · 26 px bar, grip, collapse and close, dashed when floating') + '<div style="display:flex;gap:20px;flex-wrap:wrap;align-items:flex-start">' +
  w('vw--tool', bar('tool', title='Inspector'), '<div class="vw-body"><div class="vb-tool"><label>Grain<span class="iw sm"><input value="12 %" aria-label="Grain"></span></label><label>Dither<span class="ch"><span class="swi on"></span></span></label></div></div>') +
  w('vw--tool float', bar('tool', title='Layers · floating'), '<div class="vw-body"><div class="vb-tool"><label>Opacity<span class="iw sm"><input value="64 %" aria-label="Opacity"></span></label></div></div>') + '</div>')
dlg = (label(7, '問', 'Dialog', 'Close only, kanji mark, carmine rule on the leading edge') +
  w('vw--dlg', '<header class="vc vc--dlg"><span class="vc-kj" lang="ja" aria-hidden="true">消</span><span class="vc-t">Delete 3 exports?</span><div class="vc-ctl"><button class="vc-b" data-act="close" aria-label="Close">' + g12('close') + '</button></div></header>',
  '<div class="vw-body" style="display:block"><p class="vw-dlg-b" style="margin:0">loom-4k.png and 2 more will be removed from this computer. You can\'t undo this.</p><div class="vw-dlg-f"><a class="btn sm">Cancel</a><a class="btn sm d">Delete 3 files</a></div></div>'))
parts.append('<div class="vwg-2"><div>' + tool + '</div><div>' + dlg + '</div></div>')
# 06 Terminal
term_tabs = '<nav class="vc-tabs" role="tablist"><button class="vc-tab" role="tab" aria-selected="true"><span class="p">&gt;_</span>pwsh · kata</button><button class="vc-tab" role="tab" aria-selected="false"><span class="p">$</span>bash · studio-mac</button></nav><button class="vc-add" aria-label="New tab"><svg viewBox="0 0 12 12"><path d="M6 2v8M2 6h8"/></svg></button>'
parts.append(label(6, '端', 'Terminal', 'Kata CLI · the tab strip is the title bar, carmine marks the live shell') + w('vw--term',
  '<header class="vc vc--term">' + term_tabs + ctl() + '</header>',
  '<div class="vw-body" style="display:block"><pre><span class="p">PS&gt;</span> akira sensors --group cpu,gpu\n<span class="m"># 2 groups · 1 Hz · ETW</span>\ncpu.package.temp   61.5 °C\ngpu.core.temp      54.0 °C\n<span class="ok">✓ loom online</span>\n<span class="p">PS&gt;</span> <span class="cur"></span></pre></div>'))
# 08 Browser
web_tabs = f'<nav class="vc-tabs" role="tablist"><button class="vc-tab" role="tab" aria-selected="true">{seal("仮")}Vaporsoft · Akira</button><button class="vc-tab" role="tab" aria-selected="false">{seal("彩")}NFTY releases</button></nav>'
parts.append(label(8, '網', 'Browser', 'vaporsoft.dev · square tabs over an address bar, the active tab joins the page') + w('',
  '<header class="vc vc--web">' + web_tabs + ctl() + '</header><div class="vw-addr"><button class="vc-k" aria-label="Back">' + g24('back', '') + '</button><button class="vc-k" aria-label="Forward">' + g24('fwd', '') + '</button><button class="vc-k" aria-label="Reload">' + g24('reload', '') + '</button><span class="vw-url"><svg viewBox="0 0 24 24"><path d="M5 11h14v10h-14ZM8 11V8a4 4 0 0 1 8 0v3"/></svg><b>vaporsoft.dev</b>/akira<span class="vw-url-k" lang="ja">明</span></span></div>',
  '<div class="vw-body"><div class="vb-main"><div class="vb-ttl"><b>Akira</b><small>Hardware fabric · 1.4.1</small></div><div class="vb-stats">' + stat('Snapshot types', '26', '', 100) + stat('Providers', '1', '', 33) + stat('Surfaces', '2', '', 66) + stat('Licence', 'MIT', '', 100) + '</div></div></div>'))
# 09 Unfocused
parts.append(label(9, '静', 'Unfocused', 'Click a window to bring it forward: the carmine rule moves, the others go quiet') +
  '<div class="vwg" style="gap:12px">' + w('', bar('win', '彩', 'NFTY', 'loom-wallpaper.nfty'), '') + w('un', bar('mac', '仮', 'Kata', 'Sensors'), '') + w('un', bar('gnome', '形', 'CRISPR', 'studio'), '') + w('vw--studio un', bar('studio', '明', 'Akira', 'VS-AK-01'), '') + '</div>')
# 10 Control states
def strow(name, kind):
    def cell(states, un=False):
        if kind == 'mac':
            inner = f'<div class="vc vc--mac{" un" if un else ""}">' + ctl(("close", "min", "max"), states, mac=True) + '</div>'
            if 'hover' in states.get('_g', ''): inner = inner.replace('<div class="vc-ctl">', '<div class="vc-ctl is-hover">')
            return '<div>' + inner + '</div>'
        acts = {'win': ('min', 'max', 'close'), 'gnome': ('min', 'max', 'close'), 'studio': ('pin', 'min', 'max', 'close'), 'tool': ('fold', 'close')}[kind]
        return f'<div><div class="vc vc--{kind}{" un" if un else ""}">' + ctl(acts, states) + '</div></div>'
    hk = 'fold' if kind == 'tool' else 'max'
    return (f'<div class="lbl">{name}</div>' + cell({}) + cell({hk: 'is-hover', '_g': 'hover'}) + cell({hk: 'is-press'}) + cell({'close': 'is-hover', '_g': 'hover'}) + cell({}, True))
parts.append(label(10, '態', 'Control states', 'Every key is a real button: hover, press and close hover work live') +
  '<div class="vst"><div>Chrome</div><div>Rest</div><div>Hover</div><div>Pressed</div><div>Close hover</div><div>Unfocused</div>' +
  strow('Windows', 'win') + strow('macOS', 'mac') + strow('Linux', 'gnome') + strow('Studio', 'studio') + strow('Tool', 'tool') + '</div>')

old = (C / 'AppWindow/preview.html').read_text()
head = re.match(r'(<!--.*?-->\s*)', old, re.S).group(1)
head = re.sub(r'subtitle="[^"]*"', 'subtitle="Eight window designs, each shown as a working app: Windows, macOS, Linux, Studio, Tool, Terminal, Dialog and Browser"', head)
head = re.sub(r'height=\d+', 'height=2600', head)
ch9 = re.search(r'<div class="ch9">.*?<!--/ch9-->', old, re.S).group(0)
ch9 = re.sub(r'<p class="ch9-s">.*?</p>', '<p class="ch9-s">Eight window designs, each shown as a working app: Windows, macOS, Linux, Studio, Tool, Terminal, Dialog and Browser</p>', ch9)
html = head + '<div class="dual one st"><div data-theme="">' + ch9 + '<div class="vwg">' + ''.join('<section>' + p + '</section>' for p in parts) + '</div></div></div>\n'
(C / 'AppWindow/preview.html').write_text(html)

# Swap the old title bars in the template cards.
swaps = {'AppShell': ('win', '彩', 'NFTY', 'Library'), 'SettingsScreen': ('win', '彩', 'Settings', 'NFTY'),
         'KataConsole': ('studio', '仮', 'Kata', 'VS-KT-01'), 'NftyExport': ('win', '彩', 'NFTY', 'Wallpapers')}
for name, (kind, k, t, s) in swaps.items():
    p = C / name / 'preview.html'; h = p.read_text()
    new, n = re.subn(r'<div class="win-b">.*?</span></span></div>', bar(kind, k, t, s).replace('<header class="vc', '<header class="vc vc--in'), h, count=1, flags=re.S)
    if n: p.write_text(new)
    print(name, 'swapped' if n else 'NOT FOUND')
print('AppWindow written', len(html))

# ================================================================
# WindowChrome: the kit for building a custom title bar and frame.
# ================================================================
LABEL = {'min': 'Minimise', 'max': 'Maximise', 'full': 'Full screen', 'pin': 'Keep on top', 'fold': 'Collapse', 'close': 'Close'}
TOGGLED = {'max': 'restore', 'full': 'unfull', 'fold': 'unfold'}
def g12c(n, cls): return f'<svg class="{cls}" viewBox="0 0 12 12" aria-hidden="true"><path d="{G12[n]}"/></svg>'
def cap(act, extra='', mac=False):
    """A caption key; keys that toggle carry both glyphs (.g1 rest, .g2 toggled)."""
    glyph = 'zoom' if (mac and act == 'max') else act
    inner = g12c(glyph, 'vc-g-rest') + g12c(TOGGLED[act], 'vc-g-alt') if act in TOGGLED and not mac else g12(glyph)
    aria = ' aria-pressed="false"' if act == 'pin' else ' aria-expanded="true"' if act == 'fold' else ''
    return f'<button class="vc-b" type="button" data-act="{act}" aria-label="{LABEL[act]}"{aria}{extra}>{inner}</button>'
def caps(acts=('min', 'max', 'close'), mac=False): return '<div class="vc-ctl">' + ''.join(cap(a, mac=mac) for a in acts) + '</div>'
def brand(k, name): return f'<button class="vc-brand" type="button" aria-label="{name} menu">{seal(k)}<span class="vc-t">{name}</span></button>'
SEP = '<span class="vc-sep" aria-hidden="true"></span>'
DRAG = '<span class="vc-drag"></span>'
def menu(items=('File', 'Edit', 'View', 'Window', 'Help'), open_=None):
    out = '<nav class="vc-menu" role="menubar" aria-label="Main menu">'
    for it in items:
        b = f'<button class="vc-mi" type="button" role="menuitem" aria-haspopup="menu" aria-expanded="{"true" if it == open_ else "false"}"><u>{it[0]}</u>{it[1:]}</button>'
        if it == open_:
            b = ('<div class="vc-mw">' + b + '<div class="mnu" role="menu" aria-label="' + it + '">' +
                 ''.join(f'<div class="mi" role="menuitem" tabindex="-1">{n}<span class="kc">{"".join('<span class="kbd">' + k + '</span>' for k in ks)}</span></div>' for n, ks in [('New window', ['Ctrl', 'N']), ('Open…', ['Ctrl', 'O']), ('Save', ['Ctrl', 'S'])]) +
                 '<div class="msep" role="separator"></div><div class="mi" role="menuitem" tabindex="-1">Close window<span class="kc"><span class="kbd">Alt</span><span class="kbd">F4</span></span></div></div></div>')
        out += b
    return out + '</nav>'
def find(text='Search or run a command', inp=True):
    icon = g24('search', '')
    if inp: return f'<label class="vc-find">{icon}<input type="search" placeholder="{text}" aria-label="Search"><kbd class="kbd">Ctrl K</kbd></label>'
    return f'<button class="vc-find" type="button" aria-label="Open the command palette">{icon}<span>{text}</span><kbd class="kbd">Ctrl K</kbd></button>'
def tool(icon, label, pressed=None):
    pr = f' aria-pressed="{pressed}"' if pressed is not None else ''
    return f'<button class="vc-k" type="button" aria-label="{label}"{pr}>{g24(icon, "")}</button>'
def tabs3(names, sel=0):
    return ('<nav class="vc-tabs" role="tablist" aria-label="Documents">' + ''.join(
        f'<button class="vc-tab" type="button" role="tab" aria-selected="{"true" if i == sel else "false"}">{n}</button>' for i, n in enumerate(names)) +
        '</nav><button class="vc-add" type="button" aria-label="New tab"><svg viewBox="0 0 12 12" aria-hidden="true"><path d="M6 2v8M2 6h8"/></svg></button>')
EDGES = '<div class="vw-edges{}" aria-hidden="true">' + ''.join(f'<i data-edge="{e}"></i>' for e in ('n', 'ne', 'e', 'se', 's', 'sw', 'w', 'nw')) + '</div>'
GRIP = '<span class="vw-grip" data-edge="se" aria-hidden="true"><svg viewBox="0 0 12 12"><path d="M11 4L4 11M11 8L8 11"/></svg></span>'
def frame(header, body='', foot_='', cls='', attrs='', edges=False, show=False, grip=False):
    e = EDGES.format(' show' if show else '') if edges else ''
    return f'<div class="vw{(" " + cls) if cls else ""}"{attrs}>{header}{body}{foot_}{GRIP if grip else ""}{e}</div>'
def hdr(inner, cls=''): return f'<header class="vc{(" " + cls) if cls else ""}">{inner}</header>'
def pane(text): return f'<div class="vw-body"><p class="wc-p">{text}</p></div>'
def sect(n, kj, name, note, body): return '<section>' + label(n, kj, name, note) + body + '</section>'

def kit():
    out = []
    # 01 Anatomy
    parts_dl = [('vw', 'Frame, closed on all sides; carmine rule on the window in use'), ('vc', 'Title bar; .vc-drag fills the free space you grab'),
                ('vc-brand', 'App mark and name as one button (app menu or home)'), ('vc-menu · vc-mi', 'Menu bar in the title bar, role=menubar'),
                ('vc-find', 'Search or command field'), ('vc-k', 'Tool keys before the captions'), ('vc-ctl · vc-b', 'Square caption keys: pin, full screen, minimise, maximise, close'),
                ('vw-foot', 'Status line'), ('vw-edges · vw-grip', 'Resize edges (shown hatched here) and corner grip')]
    body = ('<div class="vw-body"><div class="wc-anat"><div class="wc-menu-room"></div><dl class="wc-parts">' +
            ''.join(f'<dt><b>{i + 1:02d}</b><code>.{c}</code></dt><dd>{d}</dd>' for i, (c, d) in enumerate(parts_dl)) + '</dl></div></div>')
    out.append(sect(1, '体', 'Anatomy', 'Every part of a custom window. Build the bar left to right; caption keys always come last',
        frame(hdr(brand('彩', 'Loom') + SEP + menu(open_='File') + DRAG + find() + DRAG + tool('bell', 'Notifications') + tool('panel', 'Toggle the side panel', 'true') + SEP +
                  caps(('pin', 'full', 'min', 'max', 'close'))), body, foot('Ready', 'Loom 2.4'), edges=True, show=True, grip=True)))
    # 02 Title bar layouts
    lay = [
        ('Document', 'Mark, title and subtitle; the rest of the bar is the drag region', hdr(seal('仮') + '<span class="vc-t">Notes</span><span class="vc-s">untitled-3.md · edited</span>' + DRAG + caps())),
        ('Menu bar', 'The brand opens the app menu; File to Help sit in the bar like a classic menu', hdr(brand('仮', 'Kata') + menu() + DRAG + caps())),
        ('Tabs', 'Documents as tabs in the bar, new-tab key after them, a drag gap before the keys', hdr(seal('彩') + tabs3(['wall-01.png', 'loom-mark.svg', 'preset.json'], 1) + DRAG + caps())),
        ('Command field', 'A centred command field between two drag gaps, tool keys and full screen', hdr(brand('明', 'Akira') + DRAG + find('Search sensors, devices and commands', False) + DRAG + tool('play', 'Run') + tool('split', 'Split view') + SEP + caps(('full', 'min', 'max', 'close')))),
    ]
    out.append(sect(2, '帯', 'Title bar layouts', 'Four bars built from the same parts. Each frame below is only its bar',
        '<div class="wc-stack">' + ''.join(f'<div><p class="wc-cap"><b>{n}</b>{d}</p>' + frame(h) + '</div>' for n, d, h in lay) + '</div>'))
    # 03 Caption keys
    rows = [('Minimise', 'min', 'min'), ('Maximise', 'max', 'max'), ('Restore', 'max', 'restore'), ('Full screen', 'full', 'full'), ('Exit full screen', 'full', 'unfull'),
            ('Keep on top', 'pin', 'pin'), ('Collapse', 'fold', 'fold'), ('Expand', 'fold', 'unfold'), ('Close', 'close', 'close')]
    def ck(act, glyph, state='', dis=False, label_=''):
        st = f' {state}' if state else ''
        pr = ' aria-pressed="true"' if state == 'on' else ''
        return (f'<div><div class="vc vc--win"><div class="vc-ctl"><button class="vc-b{st}" type="button" data-act="{act}" aria-label="{label_}"{pr}{" disabled" if dis else ""}>'
                + g12(glyph) + '</button></div></div></div>')
    grid = '<div class="vst wc-keys"><div>Key</div><div>Rest</div><div>Hover</div><div>Pressed</div><div>Focus</div><div>Disabled</div>'
    for name, act, glyph in rows:
        grid += f'<div class="lbl">{name}<code>{act}</code></div>' + ck(act, glyph, 'on' if name == 'Keep on top' else '', label_=name) + ck(act, glyph, 'is-hover', label_=name) + ck(act, glyph, 'is-press', label_=name) + ck(act, glyph, 'is-focus', label_=name) + ck(act, glyph, dis=True, label_=name)
    grid += '</div>'
    out.append(sect(3, '鍵', 'Caption keys', 'Square cells, bare 12 px glyphs. Close turns carmine; a pinned key shows carmine at rest',
        '<div class="wc-scroll">' + grid + '</div>'))
    # 04 Frame states
    st = [('Focused', '', 'The carmine rule and full ink mark the window in use'),
          ('Unfocused', 'un', 'Bar drops to the page ground, glyphs to mute, rule to grey'),
          ('Maximised', 'is-max', 'Restore glyph; edges and grip switch off'),
          ('Full screen', 'is-full', 'No border; maximise hides; exit glyph'),
          ('Minimised in page', 'is-min', 'Only the bar stays, in a page'),
          ('Moving', 'is-dragging', 'Lifted while the bar is dragged')]
    tiles = ''
    for name, cls, note in st:
        tiles += (f'<div><p class="wc-cap"><b>{name}</b>{note}</p>' +
                  frame(hdr(seal('仮') + '<span class="vc-t">Kata</span><span class="vc-s">sensors</span>' + DRAG + caps(('full', 'min', 'max', 'close'))), pane('Window body'), cls=cls, edges=True, grip=True) + '</div>')
    out.append(sect(4, '態', 'Frame states', 'Classes on .vw. A host reports its real state with a vs:window-state event, which sets them', '<div class="wc-tiles">' + tiles + '</div>'))
    # 05 Resize and move, live
    live_body = '<div class="vw-body"><p class="wc-p">Drag this bar. Double-click it to maximise. Pull any edge or the grip. Tab to a key and press it.</p></div>'
    desk = ('<div class="wc-desk">' +
            frame(hdr(seal('仮') + '<span class="vc-t">Kata</span><span class="vc-s">sensors · live</span>' + DRAG + caps(('pin', 'min', 'max', 'close'))), live_body, '',
                  cls='wc-w1', attrs=' data-vw-drag data-vw-resize', edges=True, grip=True) +
            frame(hdr('<span class="vc-grip" aria-hidden="true"></span><span class="vc-t">Inspector</span>' + DRAG + caps(('fold', 'close')), 'vc--tool'),
                  '<div class="vw-body"><p class="wc-p">A tool palette: collapse folds it to its bar.</p></div>', '', cls='vw--tool un wc-w2', attrs=' data-vw-drag data-vw-resize', edges=True) +
            '</div>')
    out.append(sect(5, '動', 'Move and resize, live', 'data-vw-drag moves a window by its bar, data-vw-resize lets its edges and grip resize it. Click a window to bring it forward', desk))
    # 06 Platforms
    plats = [
        ('Windows', '', hdr(brand('彩', 'NFTY') + menu(('File', 'Edit', 'View')) + DRAG + find('Search wallpapers') + DRAG + caps(('full', 'min', 'max', 'close')), 'vc--win')),
        ('macOS', '', hdr(caps(('close', 'min', 'max'), mac=True) + '<span class="vc-mid">' + seal('仮') + '<span class="vc-t">Kata</span><span class="vc-s">Sensors · live</span></span>', 'vc--mac')),
        ('Linux · GNOME', '', hdr(f'<button class="vc-k" type="button" aria-label="Back">{g24("back", "")}</button><span class="vc-mid"><span class="vc-t">CRISPR</span><span class="vc-s">studio · 4 assets</span></span>' +
                                  f'<button class="vc-k" type="button" aria-label="Main menu">{g24("menu", "")}</button>' + caps(), 'vc--gnome')),
        ('Vaporsoft Studio', 'vw--studio', '<span class="vw-crop" aria-hidden="true"></span>' + hdr(brand('明', 'Akira') + menu(('File', 'View', 'Run'), open_=None) + DRAG + find('Run a command', False) + caps(('pin', 'full', 'min', 'max', 'close')), 'vc--studio')),
        ('Tool palette', 'vw--tool', hdr('<span class="vc-grip" aria-hidden="true"></span><span class="vc-t">Layers</span>' + DRAG + tool('plus', 'Add a layer') + caps(('fold', 'close')), 'vc--tool')),
    ]
    out.append(sect(6, '型', 'Platform styles', 'The same parts in each platform style: Windows, macOS square lights, GNOME, Studio and Tool',
        '<div class="wc-stack">' + ''.join(f'<div><p class="wc-cap"><b>{n}</b>.vc--{["win", "mac", "gnome", "studio", "tool"][i]}</p>' + frame(h, cls=c) + '</div>' for i, (n, c, h) in enumerate(plats)) + '</div>'))
    # 07 Shell
    shell = ('<div class="wc-host"><span class="wc-host-l">Host window · 100% of the viewport</span>' +
             frame(hdr(brand('仮', 'Kata') + menu(('File', 'Edit', 'View')) + DRAG + find('Search') + DRAG + caps(('min', 'max', 'close'))),
                   '<div class="vw-body"><p class="wc-p">The bar is the OS drag region (app-region: drag); its keys, menus and field are not. Edges sit just inside the window.</p></div>',
                   foot('Ready', 'Electron · Tauri · WebView2'), cls='vw--shell', edges=True, show=True) + '</div>')
    out.append(sect(7, '殻', 'Shell window', '.vw--shell: the frame is the whole window of an Electron, Tauri or WebView2 app', shell))
    return ''.join(out)

def themed():
    k = kit()
    return '<div class="wc-themes">' + ''.join(f'<div class="wc-th" data-theme="{t}"><span class="wc-th-l">{t}</span><div class="vwg">{k}</div></div>' for t in ('light', 'dark')) + '</div>'

wc = C / 'WindowChrome'
wc.mkdir(exist_ok=True)
sub = 'The parts for a custom title bar and frame: drag region, brand, menu bar, tabs, search, square caption keys, resize edges and every window state'
wc_html = (f'<!-- @dsCard group="Windows and surfaces" height=6200 subtitle="{sub}" -->\n'
           '<div class="dual one st"><div data-theme=""><div class="ch9"><span class="ch9-k" lang="ja" aria-hidden="true">枠</span><span class="ch9-e"><b>10</b>Windows and surfaces<em>/</em>Windows and panes</span><i class="pid">VS-WS-02</i>'
           f'<p class="ch9-s">{sub}</p></div><!--/ch9-->' + themed() + '</div></div>\n')
(wc / 'preview.html').write_text(wc_html)
print('WindowChrome written', len(wc_html))
