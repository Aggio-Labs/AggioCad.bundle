# RibbonPanels.py - the pictures of the ribbon tabs of AggioCad for their docs page
# Copyright (C) 2026  Samuel Martineau, GNU General Public License v3
#
r"""Draw the pictures of the ribbon tabs for their docs page.

Run by BuildRibbon.py each time it writes AggioCad.cuix, from the same panels (Ribbon.csv)
and icons (RibbonIcons.py), so the pictures always show the ribbon as it is built:
  - Docs\Plugins\Ribbon\<Panel>.png: each panel, its slide-out open under it, on the
    ribbon of AutoCAD in AggioCad Dark (the default look of DynALisp: its dark theme in
    neutral greys), one picture in light mode as in dark mode
  - Docs\Plugins\Ribbon\Tab.png: every panel side by side
  - the Panels section of Docs\Plugins\Ribbon.htm and of its copy in each language of TEXT
    (Ribbon.fr.htm), between their two BuildRibbon comments: a picture and the tools of each
    panel, linked to their pages in the language of the page
The tab of a module or the AggioDevs tab (BuildRibbon.py, its Target) has its pictures in
Docs\Plugins\Ribbon\<Module> and its section between the comments BuildRibbon: panels <Module>
of the same page.
The drop-downs added at run time by AggioCad.Ribbon.dll are drawn after their button
(PLUGIN below, with sample values): keep it in step with Plugin\PhaseCombos.cs and
Plugin\TransferCombos.cs. A picture is only written when it changed, so git sees no change
when the ribbon is the same. Drawn at twice their size (sharp on a high-DPI screen),
shown at their size by the page.
"""

import csv
import html
import io
import os
import re

import RibbonIcons
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(os.path.dirname(HERE))
DOCS = os.path.join(REPO, 'Contents', 'Resources', 'Docs')
PAGE = os.path.join(DOCS, 'Plugins', 'Ribbon.htm')
OUT = os.path.join(DOCS, 'Plugins', 'Ribbon')
PHASES = os.path.join(REPO, 'Contents', 'Resources', 'Res', 'AEC', 'Standard', 'Phase.csv')
BEGIN, END = '<!-- BuildRibbon: panels -->', '<!-- /BuildRibbon: panels -->'
KEY = ''  # the tab written: '' the host, else its module (write)
TAB = 'AggioCad'
CONTENTS = os.path.join(REPO, 'Contents')

S = 2  # drawn at twice the size
FONT = 'C:/Windows/Fonts/segoeui.ttf'
ROW = 22  # a row of small buttons
PAD = 4  # the margin of the buttons
CONTENT = 3 * ROW + 2 * PAD
TITLE = 20  # the title bar of a panel

# The dark ribbon of AutoCAD, and the same in AggioCad Dark: its greys without hue, the darker
# ones darker still, as Plugin\Skin.cs puts them (Look.Dark: hue 0, saturation 0, Darker 0.62;
# a colour lighter than 60 % only loses its hue).
DARK = dict(
    bg=(59, 68, 83, 255),
    title=(47, 54, 66, 255),
    border=(34, 40, 50, 255),
    text=(238, 240, 243, 255),
    muted=(196, 202, 210, 255),
    combo=(43, 50, 62, 255),
    cborder=(96, 105, 120, 255),
    line=(88, 97, 112, 255),
)


def dynalisp_dark(c):
    """Return the colour c of the dark theme as the neutral grey of AggioCad Dark."""
    light = (max(c[:3]) + min(c[:3])) / 2 / 255
    if light < 0.6:
        light *= 0.62
    v = round(light * 255)
    return (v, v, v, c[3])


THEMES = {'': {k: dynalisp_dark(c) for k, c in DARK.items()}}

# The drop-downs of AggioCad.Ribbon.dll, after the button of their tool: (label, value shown).
# In each language of the plugin (Plugin\Translations.cs); the phases are the descriptions of
# Phase.csv (its Description.fr column in French):
PLUGIN = {
    'AGL-LAYERPHASE': (
        {'en': 'Auto-phase and Phase', 'fr': 'Auto-phase et Phase'},
        {
            'en': [('', 'Auto-phase On'), ('', 'N - New Work')],
            'fr': [('', 'Auto-phase activée'), ('', 'N - Travaux neufs')],
        },
    ),
    'PST-TRANSFERFIELD': (
        {'en': 'Level, From and To', 'fr': 'Niveau, De et À'},
        {
            'en': [
                ('Level:', 'Status'),
                ('From:', 'E - Existing To Remain'),
                ('To:', 'N - New Work'),
            ],
            'fr': [
                ('Niveau :', 'Statut'),
                ('De :', 'E - Existant à conserver'),
                ('À :', 'N - Travaux neufs'),
            ],
        },
    ),
}

# The pages of the core commands (not in StartupSuite.csv), relative to Docs\Plugins:
CORE = {
    'AGL-SETTINGS': '../Core/Agl-Settings.htm',
    'AGL-SUITE': '../Core/Agl-Suite.htm',
    'AGL-USERFILES': '../Core/Agl-Info.htm',
    'AGL-INFO': '../Core/Agl-Info.htm',
    'AGL-DOCS': '../Core/Agl-Info.htm',
    'AGL-RELOAD': '../Core/Agl-Suite.htm',
    'AGL-VSCODE': '../Core/Agl-Suite.htm',
    'AGL-SUITEUPDATE': '../Core/Agl-Suite.htm',
}

_fonts = {}


def font(px):
    """Return the font of the ribbon at px pixels (drawn S times larger), loaded once."""
    if px not in _fonts:
        _fonts[px] = ImageFont.truetype(FONT, px * S)
    return _fonts[px]


def tw(s, px=12):
    """Return the width of the text s at px pixels, in pixels of the size shown."""
    return font(px).getlength(s) / S


def icon(cmd, size):
    """Return the icon of cmd at size pixels (drawn S times larger), a grey tile when none."""
    im = RibbonIcons.render(cmd, size * S)
    if im is None:
        im = Image.new('RGBA', (size * S, size * S), (0, 0, 0, 0))
        ImageDraw.Draw(im).rounded_rectangle(
            (2, 2, size * S - 3, size * S - 3),
            radius=4 * S,
            fill=RibbonIcons.GRAY_L,
            outline=RibbonIcons.INK,
            width=S,
        )
    return im


def combo_width():
    """Return the width of the drop-downs, as Host.FitWidth of Plugin.cs measures it."""
    texts = ['Auto-phase On (reactors off)', 'Auto-phase Off', 'None']
    try:
        with open(PHASES, encoding='utf-8-sig', newline='') as f:
            texts += [
                '{} - {}'.format(r['Abbreviation'], r['Description']) for r in csv.DictReader(f)
            ]
    except (OSError, KeyError):
        pass
    return max([160] + [tw(t) + 44 for t in texts])


class Draw:
    """A canvas in units of the ribbon (drawn S times larger)."""

    def __init__(self, w, h):
        """Start an empty picture of w by h pixels, drawn S times larger."""
        self.im = Image.new('RGBA', (int(round(w * S)), int(round(h * S))), (0, 0, 0, 0))
        self.d = ImageDraw.Draw(self.im)

    def rect(self, x0, y0, x1, y1, fill=None, outline=None, r=0):
        """Draw the box from (x0, y0) to (x1, y1), its corners rounded by r."""
        box = [v * S for v in (x0, y0, x1, y1)]
        if r:
            self.d.rounded_rectangle(
                box, radius=r * S, fill=fill, outline=outline, width=S if outline else 0
            )
        else:
            self.d.rectangle(box, fill=fill, outline=outline, width=S if outline else 0)

    def line(self, x0, y0, x1, y1, color):
        """Draw a line one pixel wide from (x0, y0) to (x1, y1)."""
        self.d.line([x0 * S, y0 * S, x1 * S, y1 * S], fill=color, width=S)

    def text(self, x, y, s, color, px=12, anchor='lm'):
        """Write s at (x, y) in the font of the ribbon at px pixels."""
        self.d.text((x * S, y * S), s, font=font(px), fill=color, anchor=anchor)

    def arrow(self, x, y, color):
        """Draw the small arrow of a split button or a drop-down, its top at y."""
        self.d.polygon(
            [(x * S, y * S), ((x + 6) * S, y * S), ((x + 3) * S, (y + 3.5) * S)], fill=color
        )

    def paste(self, im, x, y):
        """Draw the image im (drawn S times larger) at (x, y)."""
        self.im.alpha_composite(im, (int(round(x * S)), int(round(y * S))))


def two_lines(text):
    """Return the label of a large button on two lines, as two_lines of BuildRibbon.py cuts it."""
    sp = [i for i, ch in enumerate(text) if ch == ' ']
    if not sp:
        return [text]
    i = min(sp, key=lambda i: abs(i - len(text) / 2))
    return [text[:i], text[i + 1 :]]


# ---- the blocks of a panel: (width, draw(canvas, x, y, theme)) ----


def large(it):
    """Return the width of the large button of it and the function that draws it."""
    lines = two_lines(it['name'])
    arrow = bool(it['kids'])
    w = max(32, max(tw(t) for t in lines) + (9 if arrow else 0)) + 10

    def draw(c, x, y, t):
        c.paste(icon(it['cmd'], 32), x + (w - 32) / 2, y + PAD + 2)
        for i, s in enumerate(lines):
            last = i == len(lines) - 1
            lw = tw(s) + (9 if arrow and last else 0)
            c.text(x + (w - lw) / 2, y + PAD + 44 + i * 14, s, t['text'])
            if arrow and last:
                c.arrow(x + (w + lw) / 2 - 6, y + PAD + 43 + i * 14, t['text'])

    return w, draw


def small_width(it):
    """Return the width of the small button of it: icon, label and arrow."""
    return 3 + 16 + 5 + tw(it['name']) + (11 if it['kids'] else 0) + 5


def small(c, it, x, y, t):
    """Draw the small button of it at (x, y) in the theme t."""
    c.paste(icon(it['cmd'], 16), x + 3, y + 3)
    c.text(x + 24, y + ROW / 2, it['name'], t['text'])
    if it['kids']:
        c.arrow(x + 24 + tw(it['name']) + 4, y + ROW / 2 - 1.5, t['text'])


def stack(items):
    """Return the width of a stack of small buttons and the function that draws it."""
    w = max(small_width(it) for it in items)

    def draw(c, x, y, t):
        for i, it in enumerate(items):
            small(c, it, x, y + PAD + i * ROW, t)

    return w, draw


def separator():
    """Return the width of a dividing line between buttons and the function that draws it."""

    def draw(c, x, y, t):
        c.line(x + 4, y + PAD + 2, x + 4, y + CONTENT - PAD - 2, t['line'])

    return 9, draw


def combos(rows, cw):
    """Return the width of a column of drop-downs and the function that draws it.

    rows holds (label, value) of each drop-down; cw is the width of a drop-down (combo_width).
    """
    lw = max([tw(text) for text, _ in rows] + [0])
    lw = lw + 6 if lw else 0

    def draw(c, x, y, t):
        for i, (label, value) in enumerate(rows):
            yy = y + PAD + i * ROW
            if label:
                c.text(x + 2, yy + ROW / 2, label, t['text'])
            x0 = x + lw + 2
            c.rect(x0, yy + 1, x0 + cw, yy + ROW - 2, t['combo'], t['cborder'], r=2)
            c.text(x0 + 6, yy + ROW / 2, value, t['text'])
            c.arrow(x0 + cw - 13, yy + ROW / 2 - 1.5, t['muted'])

    return lw + cw + 4, draw


def blocks(items, lang='en'):
    """Return the blocks of the main row of a panel, laid out as Builder.panel of BuildRibbon.py."""
    out, i, cw = [], 0, combo_width()
    while i < len(items):
        it = items[i]
        if it.get('sep'):
            out.append(separator())
            i += 1
            continue
        if not it['stack']:
            out.append(large(it))
            i += 1
            group = [it]
        else:
            group = [it]
            i += 1
            while (
                i < len(items)
                and items[i]['stack'] == it['stack']
                and len(group) < 3
                and not items[i].get('sep')
            ):
                group.append(items[i])
                i += 1
            out.append(stack(group))
        for g in group:
            if g['cmd'] in PLUGIN:
                out.append(combos(PLUGIN[g['cmd']][1][lang], cw))
    return out


def slide_rows(items):
    """Return the rows of the slide-out of a panel: [(stack, items)], in their order."""
    rows = []
    for it in items:
        if it.get('sep'):
            continue
        if not rows or rows[-1][0] != it['stack']:
            rows.append((it['stack'], []))
        rows[-1][1].append(it)
    return [r for _, r in rows]


def panel_image(name, items, t, slide=True, lang='en'):
    """Draw the panel name in the theme t, its slide-out open under it when slide."""
    main = [it for it in items if not it['stack'].startswith('>')]
    rows = slide_rows([it for it in items if it['stack'].startswith('>')]) if slide else []
    has_slide = any(it['stack'].startswith('>') for it in items)
    bl = blocks(main, lang)
    pw = max(sum(w for w, _ in bl) + 2 * PAD, tw(name, 11) + 36)
    sw = max([sum(small_width(it) + 2 for it in r) + 2 * PAD for r in rows] + [0])
    w = max(pw, sw)
    h = CONTENT + TITLE + ((6 + len(rows) * ROW + 2 * PAD) if rows else 0)
    c = Draw(w, h)
    c.rect(0, 0, pw - 1, CONTENT + TITLE - 1, t['bg'], t['border'])
    c.rect(1, CONTENT, pw - 2, CONTENT + TITLE - 2, t['title'])
    x = PAD + (pw - 2 * PAD - sum(w for w, _ in bl)) / 2
    for bw, draw in bl:
        draw(c, x, 0, t)
        x += bw
    c.text(pw / 2 - (6 if has_slide else 0), CONTENT + TITLE / 2 - 1, name, t['muted'], 11, 'mm')
    if has_slide:
        c.arrow(pw / 2 + tw(name, 11) / 2 - 2, CONTENT + TITLE / 2 - 2.5, t['muted'])
    if rows:
        y0 = CONTENT + TITLE + 6
        c.rect(0, y0, sw - 1, h - 1, t['bg'], t['border'])
        for j, r in enumerate(rows):
            x = PAD
            for it in r:
                small(c, it, x, y0 + PAD + j * ROW, t)
                x += small_width(it) + 2
    return c.im


def tab_image(panels, t, lang='en'):
    """Draw every panel of the tab side by side, without their slide-outs."""
    ims = [panel_image(n, its, t, slide=False, lang=lang) for n, its in panels]
    gap = 3 * S
    out = Image.new(
        'RGBA',
        (sum(i.width for i in ims) + gap * (len(ims) - 1), max(i.height for i in ims)),
        (0, 0, 0, 0),
    )
    x = 0
    for i in ims:
        out.alpha_composite(i, (x, 0))
        x += i.width + gap
    return out


def save(im, path):
    """Write the PNG only when it changed; returns True when written."""
    buf = io.BytesIO()
    im.save(buf, 'PNG', optimize=True)
    data = buf.getvalue()
    if os.path.exists(path):
        with open(path, 'rb') as f:
            if f.read() == data:
                return False
    with open(path, 'wb') as f:
        f.write(data)
    return True


def slug(name):
    """Return name as one word in PascalCase, for a file or an anchor (Drawing Behaviors)."""
    return ''.join(w[:1].upper() + w[1:] for w in re.split(r'[^A-Za-z0-9]+', name))


# ---- the page ----


def doc_link(cmd, cmds):
    r"""Return the page of cmd relative to Docs\Plugins, or None when it has none.

    The page named as the command (a Pst-* child with a page of its own), else the page of its
    file, in the docs of its module (the first folder of its Path: AggioCad, the host, is
    Contents\Resources).
    """
    if cmd in CORE:
        return CORE[cmd]
    r = cmds.get(cmd)
    if not r or not r.get('Path'):
        return None
    mod, _, rest = r['Path'].partition('\\Apps\\')
    root = (
        os.path.join(CONTENTS, 'Resources')
        if mod == 'AggioCad'
        else os.path.join(CONTENTS, 'Modules', mod)
    )
    d = os.path.join(root, 'Docs', os.path.dirname(rest.replace('\\', '/')))
    names = {f.lower(): f for f in os.listdir(d)} if os.path.isdir(d) else {}
    for base in (
        'AGL-' + cmd[4:] if cmd.startswith('PST-') else cmd,
        'DYL-' + cmd[4:],
        os.path.splitext(r.get('File') or '')[0],
    ):
        f = names.get(base.lower() + '.htm')
        if f:
            return os.path.relpath(os.path.join(d, f), os.path.join(DOCS, 'Plugins')).replace(
                os.sep, '/'
            )
    return None


# The words of the Panels section in each language of the docs (the names of the panels and
# the buttons come translated from Ribbon.<lang>.csv, see localized_panels):
TEXT = {
    'en': dict(
        intro='The whole tab, then each panel with its slide-out open under its title. '
        'The drop-downs show sample values.',
        tab='The %s tab of the ribbon',
        panel='The %s panel',
        slide='In the slide-out:',
        drops=' and its %s drop-downs',
    ),
    'fr': dict(
        intro="L'onglet entier, puis chaque groupe de fonctions avec sa partie déroulante ouverte "
        "sous son titre. Les listes déroulantes montrent des valeurs d'exemple.",
        tab="L'onglet %s du ruban",
        panel='Le groupe de fonctions %s',
        slide='Dans la partie déroulante :',
        drops=' et ses listes déroulantes %s',
    ),
}


def localized(link, lang):
    """Return the link to the page in lang when it has a copy in it (Agl-LayerKeys.fr.htm)."""
    if not link or lang == 'en':
        return link
    loc = link[:-4] + '.' + lang + '.htm'
    return loc if os.path.exists(os.path.normpath(os.path.join(DOCS, 'Plugins', loc))) else link


def tool(it, cmds, lang):
    """Return the name of the tool it in lang, as a link to its page when it has one."""
    name = html.escape(it['name'])
    link = localized(doc_link(it['cmd'], cmds), lang)
    s = f'<a href="{link}">{name}</a>' if link else name
    if it['cmd'] in PLUGIN:
        s += TEXT[lang]['drops'] % PLUGIN[it['cmd']][0][lang]
    return s


def picture(base, w, alt):
    """Return a picture at its true size (drawn at twice it), never stretched to the column."""
    folder = KEY + '/' if KEY else ''
    src = f'Ribbon/{folder}{base}.png'
    return f'<p class="shot"><img src="{src}" width="{w}" alt="{html.escape(alt)}"></p>'


def localized_panels(panels, lang, panel_tr):
    """Return [(title, items, base)] of the panels in lang.

    Their titles and the labels of their buttons are translated (BuildRibbon.py,
    Ribbon.<lang>.csv); base is the name of their pictures (Draw, Draw-fr).
    """
    out = []
    for name, items in panels:
        its = []
        for it in items:
            it = dict(it)
            if not it.get('sep') and lang in it.get('tr', {}):
                it['name'] = it['tr'][lang]['name']
            its.append(it)
        title = (panel_tr or {}).get(lang, {}).get(name, name) if lang != 'en' else name
        out.append((title, its, slug(name) + ('' if lang == 'en' else '-' + lang)))
    return out


def section(panels, sizes, cmds, lang, panel_tr=None):
    """Return the Panels section of the page in lang: the tab, then each panel and its tools."""
    w = TEXT[lang]
    tab = 'Tab' + ('' if lang == 'en' else '-' + lang)
    out = [
        begin(),
        '<p>{}</p>'.format(html.escape(w['intro'], quote=False)),
        picture(tab, sizes[tab], w['tab'] % TAB),
    ]
    for (name, _), (title, items, base) in zip(
        panels, localized_panels(panels, lang, panel_tr), strict=True
    ):
        main = [
            tool(it, cmds, lang)
            for it in items
            if not it.get('sep') and not it['stack'].startswith('>')
        ]
        more = [
            tool(it, cmds, lang)
            for it in items
            if not it.get('sep') and it['stack'].startswith('>')
        ]
        out.append(
            '<h3 id="panel-{}{}">{}</h3>'.format(
                KEY.lower() + '-' if KEY else '', slug(name).lower(), html.escape(title)
            )
        )
        out.append(picture(base, sizes[base], w['panel'] % title))
        p = ', '.join(main) + '.'
        if more:
            p += ' ' + w['slide'] + ' ' + ', '.join(more) + '.'
        out.append('<p>' + p + '</p>')
    out.append(end())
    return '\n'.join(out)


def begin():
    """Return the comment that starts the Panels section of the tab (KEY: a module)."""
    return BEGIN if not KEY else BEGIN.replace(' -->', f' {KEY} -->')


def end():
    """Return the comment that ends the Panels section of the tab (KEY: a module)."""
    return END if not KEY else END.replace(' -->', f' {KEY} -->')


def write(panels, cmds, panel_tr=None, key='', tab='AggioCad'):
    """Write the pictures and the Panels section of the Ribbon page.

    In each language of TEXT (the French pictures: Draw-fr.png), for the tab of the host (key '')
    or of the module key. Return the files written.
    """
    global KEY, TAB
    KEY, TAB = key, tab
    out_dir = os.path.join(OUT, key) if key else OUT
    os.makedirs(out_dir, exist_ok=True)
    written, sizes, keep = [], {}, set()
    for lang in TEXT:
        lp = localized_panels(panels, lang, panel_tr)
        tab = 'Tab' + ('' if lang == 'en' else '-' + lang)
        for suffix, t in THEMES.items():
            # (each draw is bound to the values of this turn of the loop)
            jobs = [
                (
                    tab,
                    lambda lp=lp, t=t, lang=lang: tab_image(
                        [(ti, its) for ti, its, _ in lp], t, lang
                    ),
                )
            ]
            jobs += [
                (base, (lambda ti=ti, its=its, t=t, lang=lang: panel_image(ti, its, t, lang=lang)))
                for ti, its, base in lp
            ]
            for base, draw in jobs:
                im = draw()
                sizes[base] = im.width // S
                f = f'{base}{suffix}.png'
                keep.add(f.lower())
                if save(im, os.path.join(out_dir, f)):
                    written.append(f)
    for f in os.listdir(out_dir):
        if f.endswith('.png') and f.lower() not in keep:
            os.remove(os.path.join(out_dir, f))
            written.append(f + ' (removed)')
    for lang in TEXT:
        path = PAGE if lang == 'en' else PAGE[:-4] + '.' + lang + '.htm'
        if not os.path.exists(path):
            continue
        with open(path, encoding='utf-8', newline='') as f:
            page = f.read()
        i, j = page.find(begin()), page.find(end())
        if i < 0 or j < 0:
            written.append(
                f'(no {begin()} in {os.path.basename(path)}: its Panels section is not written)'
            )
            continue
        eol = '\r\n' if '\r\n' in page else '\n'
        new = (
            page[:i]
            + section(panels, sizes, cmds, lang, panel_tr).replace('\n', eol)
            + page[j + len(end()) :]
        )
        if new != page:
            with open(path, 'w', encoding='utf-8', newline='') as f:
                f.write(new)
            written.append(os.path.basename(path))
    return written
