# BuildSite.py - the AggioCad docs website
# Copyright (C) 2026  Samuel Martineau, GNU General Public License v3
#
#   python Installer\Docs\BuildSite.py <folder>
#
# Builds the docs website in <folder>, published on GitHub Pages
# (https://aggio-labs.github.io/AggioCad.docs/) by .github/workflows/docs.yml, which pushes it
# to the public repository Aggio-Labs/AggioCad.docs. The docs are edited only here: the
# website is a copy of them, made again on every push to main, never edited in AggioCad.docs.
# Needs the markdown package (pip install markdown).
#
# Two sets, the User Guide and the Developer docs, each with its home: the navigation column of every
# page leads to the other set (Developer docs, Back to the User Guide), and the header has one tab,
# What's New: the page of every version released (Dynalisp\Docs\Core\Dyl-WhatsNew.htm):
#
#   <folder>\index.html             the User Guide home: the modules (index.fr.html in French,
#                                   index.<code>.html for each language of BuildDocs.LANGS),
#                                   and a search box filtering the tools of every module
#   <folder>\<Module>\...           the User Guide: Contents\Modules\<Module>\Docs
#   <folder>\dev\index.html         the Developer home: as the User Guide home, for programmers
#   <folder>\dev\readme.html        README.md
#   <folder>\dev\conventions.html   CONVENTIONS.md, the core of the conventions
#   <folder>\dev\conventions\...    Conventions\<Topic>.md, the conventions of each larger topic
#   <folder>\dev\<Module>\...       the Developer docs: Contents\Modules\<Module>\DevDocs
#   <folder>\dev\licences\...       the licences the README links to
#   <folder>\docs.css, images\, README.md, .nojekyll
#
# Every relative link of a page is pointed to the place of its target on the website (a
# guide page linking to its dev page, the stylesheet...). The link of the column to the other set
# leads to the page of the same tool there when it has one, else to the home of that set.
# The pictures a guide page names (<!-- picture: images/<Page>-window.png -->) are shown once
# their file is in the images folder beside the page, at their true size: a PNG drawn at
# 192 dpi (its pHYs, Installer\Windows\Shots) at half its pixels, never enlarged to fill the
# column (a picture wider than the column is scaled down to fit). A window is drawn in DynALisp Dark,
# shown in dark mode, and in the light theme (<Page>-window-light.png), shown in light mode.
#
# Every page has the same frame (docs.css): the header (the logo, which leads to the home of
# its set, the language switch and What's New), the navigation column (the link to the other set, first,
# then every page of its module index by group, the windows of a program under it, the page
# shown picked; the other modules,
# the conventions in the Developer docs and the Licence under it), the path of the page above its
# title (module / group / program of a window) and the same footer, which links the Licence (the
# credits of a page of Lee Mac are kept as they are). The link back to the index at the end of a
# page is dropped: the column and the path lead there. The two homes, of the User Guide and of
# the Developer docs, are made alike (home_body): the banner, two buttons, the search box of the
# tools and the modules.
#
# A page already in <folder> is kept, even when the docs no longer have it (renamed, moved,
# deleted): an installed DynALisp opens the pages of its own version, which stay on the
# website. Only the pages the docs have are written again.
#
# The pages are the ones git knows (never those of MyTools, ignored) of the modules of
# DocsPages.txt (BuildDocs.py): run BuildDocs.py first. DynALisp opens a guide page of the
# list on the website (Dyl:DocsTarget of dynalisp.mnl).

import html
import json
import os
import re
import shutil
import struct
import subprocess
import sys
import unicodedata

import BuildDocs

try:
    import markdown
except ImportError:
    markdown = None

REPO = BuildDocs.REPO
MODULES = BuildDocs.MODULES
PAGES = BuildDocs.PAGES
RESOURCES = os.path.join(REPO, 'Contents', 'Resources')
URL = 'https://aggio-labs.github.io/AggioCad.docs/'
RELEASES = 'https://github.com/Aggio-Labs/AggioCad/releases/latest'
SOURCE = 'https://github.com/Aggio-Labs/AggioCad.bundle'
VIEWPORT = '<meta name="viewport" content="width=device-width, initial-scale=1">'
# The fonts of the website (docs.css falls back to Segoe UI and Consolas without them):
FONTS = ('<link rel="preconnect" href="https://fonts.googleapis.com">\n'
         '    <link rel="preconnect" href="https://fonts.gstatic.com" crossorigin>\n'
         '    <link rel="stylesheet" href="https://fonts.googleapis.com/css2?family=Hanken+Grotesk:wght@400;500;600;700'
         '&amp;family=JetBrains+Mono:wght@400;500;600&amp;display=swap">\n    ')
# The logo in the header: the logo of Installer\Logo\BuildLogo.py, its ring the colour of the text
# The page of the licence, in the Dynalisp module, linked from the column and the footer:
LICENCE = 'Dynalisp/Licence.htm'
# The page of What's New, every version released (BuildDocs.py writes it from CHANGELOG.md),
# the third tab of the header:
NEWS = 'Dynalisp/Core/Dyl-WhatsNew.htm'

# The Markdown files rendered on the website: (source, page on the website, title):
MARKDOWN = [('README.md', 'dev/readme.html', 'Read Me'),
            ('CONVENTIONS.md', 'dev/conventions.html', 'AggioCad Conventions'),
            (os.path.join('Contents', 'Modules', 'LeeMac', 'LEE-MAC-LICENCE.md'), 'dev/licences/LEE-MAC-LICENCE.html',
             'Lee Mac Licence')]
# The conventions of each larger topic, Conventions\<Topic>.md, titled by their first heading:
CONVENTIONS = os.path.join(REPO, 'Conventions')
for _name in sorted(os.listdir(CONVENTIONS)) if os.path.isdir(CONVENTIONS) else []:
    if _name.lower().endswith('.md'):
        with open(os.path.join(CONVENTIONS, _name), encoding='utf-8') as _f:
            _h1 = re.match(r'#\s+(.*)', _f.readline())
        MARKDOWN.append((os.path.join('Conventions', _name), 'dev/conventions/%s.html' % _name[:-3],
                         '%s Conventions' % (_h1.group(1).strip() if _h1 else _name[:-3])))
# Other files the pages link to, copied to the website:
FILES = [(os.path.join('Contents', 'Resources', 'docs.css'), 'docs.css')] + [
    (os.path.join('Contents', 'Resources', 'Icons', _b), 'images/' + _b)
    for _b in ('aggiocad-logo.svg', 'aggiocad-logo-dark.svg', 'aggiocad-banner.svg', 'aggiocad-banner-dark.svg',
               'aggiocad-banner.fr.svg', 'aggiocad-banner-dark.fr.svg')]
# The links of the Markdown files to what is not on the website: their address (or None:
# the text is kept, without its link):
OUTSIDE = {'CHANGELOG.MD': RELEASES,
           'LICENSE': 'https://www.gnu.org/licenses/gpl-3.0.html',
           'LICENCES/LEE-MAC-LICENCE.MD': 'dev/licences/LEE-MAC-LICENCE.html'}

# The texts of the site in each language of BuildDocs.LANGS (English for another one):
TEXTS = {'en': {'guide': 'User Guide', 'dev': 'Developers', 'news': "What's New", 'home': 'Home', 'menu': 'Tools', 'pages': 'Pages',
                'basics': 'Basics', 'licence': 'Licence', 'conventions': 'Conventions',
                'to_dev': 'Developer docs', 'to_guide': 'Back to the User Guide',
                'footer': 'Author: Samuel Martineau, Copyright &copy; {year} &ndash; free software, see the '
                          '<a href="{licence}">Licence</a>',
                'search': 'Search the tools', 'hint': 'Name, command, alias or keyword',
                'tool': 'Tool', 'desc': 'Description',
                'found': ['No tool found', '1 tool found', '{n} tools found'],
                'download': 'Download', 'all': 'All the tools', 'modules': 'Modules',
                'needs': 'For AutoCAD 2025 and later, on Windows.'},
         'fr': {'guide': 'Guide d\'utilisation', 'dev': 'D&eacute;veloppeurs', 'news': 'Nouveaut&eacute;s', 'home': 'Accueil', 'menu': 'Outils',
                'pages': 'Pages', 'basics': 'Bases', 'licence': 'Licence', 'conventions': 'Conventions',
                'to_dev': 'Docs d&eacute;veloppeur', 'to_guide': 'Retour au guide d\'utilisation',
                'footer': 'Auteur : Samuel Martineau, Copyright &copy; {year} &ndash; logiciel libre, voir la '
                          '<a href="{licence}">Licence</a>',
                'search': 'Rechercher un outil', 'hint': 'Nom, commande, alias ou mot-clé',
                'tool': 'Outil', 'desc': 'Description',
                'found': ['Aucun outil trouvé', '1 outil trouvé', '{n} outils trouvés'],
                'download': 'Télécharger', 'all': 'Tous les outils', 'modules': 'Modules',
                'needs': 'Pour AutoCAD 2025 et plus récent, sous Windows.'}}
# The texts of the Developer home (in English only, as the Developer docs):
DEV = {'source': 'Source on GitHub', 'readme': 'Read me', 'search': 'Search the developer docs'}
# The What's New of the Developer docs: every change merged, from the history of git (dev_news):
DEV_NEWS = 'dev/whats-new.html'
# The short name of a module in the column and on the home (its index title for another one):
LABELS = {'Dynalisp': {'en': 'Tools', 'fr': 'Outils'},
          'LeeMac': {'en': 'Lee Mac samples', 'fr': 'Exemples Lee Mac'}}
HEADER = '<p>AggioCad <span>Docs</span></p>'
LINK = re.compile(r'((?:href|src|srcset)=")([^"#:]*)((?:#[^"]*)?")')


def text(code, key):
    return TEXTS.get(code, TEXTS['en'])[key]


def home_file(code):
    """The User Guide home of a language: index.html in English, index.<code>.html otherwise
    (the name Dyl:DocsAll opens)."""
    return 'index.html' if code == 'en' else 'index.%s.html' % code


def norm(path):
    return os.path.normcase(os.path.normpath(path))


def site_of(src):
    """The place on the website (a path with /) of the source file src (a full path), None
    when the website does not have it."""
    rel = os.path.relpath(src, REPO).split(os.sep)
    if len(rel) > 4 and rel[0] == 'Contents' and rel[1] == 'Modules' and rel[3] in ('Docs', 'DevDocs'):
        return '/'.join((['dev'] if rel[3] == 'DevDocs' else []) + [rel[2]] + rel[4:])
    for s, d, *_ in MARKDOWN + FILES:
        if norm(src) == norm(os.path.join(REPO, s)):
            return d
    return None


def relative(target, frm):
    """The link from the page frm to target, both places on the website."""
    return os.path.relpath(target, os.path.dirname(frm) or '.').replace(os.sep, '/')


def fix_links(text_, src, dst, missing):
    """Every relative link of the page src (on the website at dst) pointed to the place of
    its target on the website. A target the website does not have is listed in missing."""
    def sub(m):
        file = m.group(2)
        if not file:
            return m.group(0)
        target = site_of(os.path.normpath(os.path.join(os.path.dirname(src), file)))
        if target is None:
            missing.append((dst, file))
            return m.group(0)
        return m.group(1) + relative(target, dst) + m.group(3)
    return LINK.sub(sub, text_)


def news_of(code):
    """The What's New page in the language code (in English when it has no copy yet)."""
    page_ = BuildDocs.in_lang(NEWS, code)
    have = norm(os.path.join(MODULES, 'Dynalisp', 'Docs', *page_.split('/')[1:])) in SITE['have']
    return page_ if have or not SITE['have'] else NEWS


def news_link(dst, code, kind):
    """The What's New link of the column: in the User Guide, the page of every version for the
    users, in the language of the page; in the Developer docs, every change merged (dev_news)."""
    target = news_of(code) if kind == 'guide' else DEV_NEWS
    on = dst in ((NEWS, target) if kind == 'guide' else (DEV_NEWS,))
    return mod_link(dst, target, text(code, 'news'), on).replace('class="mod', 'class="mod news', 1)


def space_link(dst, code, kind, twin):
    """The link of the column to the other set: Developer docs from the User Guide, back to the
    User Guide from the Developer docs; to the same tool there (twin, a place on the website or
    None), else to the home of that set."""
    if kind == 'guide':
        return '<a class="space" href="%s">%s &rarr;</a>' % (relative(twin or 'dev/index.html', dst), text(code, 'to_dev'))
    return '<a class="space" href="%s">&larr; %s</a>' % (relative(twin or home_file(code), dst), text(code, 'to_guide'))


# ---- The frame of every page: the header, the navigation column, the path, the footer ----

# What the frame needs of the whole site, set by main(): the modules (the Dynalisp module first)
# and the files of their docs known to git
SITE = {'mods': [], 'have': set()}
TREES = {}
TOKEN = re.compile(r'<h2[^>]*>(.*?)</h2>|<h3[^>]*>(.*?)</h3>'
                   r'|<tr( class="window")?[^>]*><td><a href="([^"#:]+\.htm)[^"]*">(.*?)</a>', re.S)


def slug(fragment):
    """The id of a heading of a module index, from its text (accents dropped)."""
    t = unicodedata.normalize('NFD', plain(fragment))
    return re.sub(r'[^a-z0-9]+', '-', ''.join(c for c in t if not unicodedata.combining(c)).lower()).strip('-')


def short(fragment):
    """A heading of a module index in the column: its text without the English name in
    parentheses of a French group (Dessin (Draw))."""
    return html.escape(re.sub(r'\s*\([^)]*\)$', '', plain(fragment)))


def mark(dst):
    """The logo of AggioCad on the page dst, its dark version in the dark mode of the browser
    (docs.css: #home .mark)."""
    logo = relative('images/aggiocad-logo.svg', dst)
    return ('<picture class="mark"><source media="(prefers-color-scheme: dark)" srcset="%s">'
            '<img src="%s" width="26" height="24" alt=""></picture>' % (logo[:-4] + '-dark.svg', logo))


def index_of(mod, kind, code):
    """The source of the index of a module in a set and a language (the English one when it has
    none in that language), None when the website does not have it."""
    folder = os.path.join(MODULES, mod, 'Docs' if kind == 'guide' else 'DevDocs')
    for name in ([BuildDocs.in_lang('index.htm', code)] if kind == 'guide' else []) + ['index.htm']:
        src = os.path.join(folder, name)
        if norm(src) in SITE['have']:
            return src
    return None


def tree(src):
    """The pages of a module index by group: [(section, labelled, [(group, id, [(name, place,
    window, program)])])]. A group is an h3 of a section (h2), labelled in the column; a section
    whose rows have no h3 is a group itself. program: the place of the program of a window."""
    if src in TREES:
        return TREES[src]
    with open(src, encoding='utf-8') as f:
        index = f.read()
    secs = []
    for h2, h3, win, href, name in TOKEN.findall(index):
        if h2:
            secs.append([h2, False, []])
        elif h3:
            if not secs:
                secs.append(['', False, []])
            secs[-1][1] = True
            secs[-1][2].append([h3, slug(h3), []])
        else:
            if not secs:
                secs.append(['', False, []])
            if not secs[-1][2]:
                secs[-1][2].append([secs[-1][0], slug(secs[-1][0]), []])
            place = site_of(os.path.normpath(os.path.join(os.path.dirname(src), href)))
            items = secs[-1][2][-1][2]
            if place:
                program = next((i[1] for i in reversed(items) if not i[2]), None) if win else None
                items.append([name, place, bool(win), program])
    TREES[src] = secs
    return secs


def label(mod, kind, code, src):
    """The short name of a module: LABELS in the User Guide, the title of its index otherwise."""
    if kind == 'guide' and mod in LABELS:
        return LABELS[mod].get(code, LABELS[mod]['en'])
    with open(src, encoding='utf-8') as f:
        h1 = re.search(r'<h1>(.*?)</h1>', f.read(), re.S)
    t = plain(h1.group(1)) if h1 else mod
    return html.escape(re.sub(r'\s*\u2013\s*Developer docs$', '', t))


def mod_link(dst, place, name, cur=False):
    on = ' on' if cur else ''
    return '<a class="mod%s" href="%s"%s>%s</a>' % (on, relative(place, dst), ' aria-current="page"' if cur else '', name)


def nav_column(dst, code, kind, mod, twin=None):
    """The navigation column of the page dst: the link to the other set (space_link), the pages of
    its module, then the other modules, the conventions (Developer docs) and the Licence."""
    out = ['<nav id="nav" aria-label="%s">' % text(code, 'menu' if kind == 'guide' else 'pages'),
           space_link(dst, code, kind, twin)]
    src = index_of(mod, kind, code) if mod else None
    if src:
        place = site_of(src)
        out.append(mod_link(dst, place, label(mod, kind, code, src), place == dst))
        for sec, labelled, groups in tree(src):
            if labelled and sec:
                name = text(code, 'basics') if plain(sec) == 'AggioCad' else short(sec)
                out.append('<p class="sec">%s</p>' % name)
            for g, _, items in groups:
                here = any(p == dst for _, p, *_ in items)
                out.append('<details%s><summary>%s</summary><ul>' % (' open' if here else '', short(g)))
                for n, p, w, _ in items:
                    cls = ' '.join((['window'] if w else []) + (['on'] if p == dst else []))
                    out.append('<li%s><a href="%s"%s>%s</a></li>' % (' class="%s"' % cls if cls else '', relative(p, dst),
                                                                    ' aria-current="page"' if p == dst else '', n))
                out.append('</ul></details>')
    elif kind == 'dev':
        # a page made from Markdown: the Developer home, the conventions of every topic
        out.append(mod_link(dst, 'dev/index.html', text(code, 'dev'), dst == 'dev/index.html'))
        out.append(mod_link(dst, 'dev/readme.html', DEV['readme'], dst == 'dev/readme.html'))
        conv = [(t, d) for s, d, t in MARKDOWN if d.startswith('dev/conventions')]
        here = any(d == dst for _, d in conv)
        out.append('<details%s><summary>%s</summary><ul>' % (' open' if here else '', text(code, 'conventions')))
        for t, d in conv:
            name = 'Core' if d == 'dev/conventions.html' else html.escape(re.sub(r' Conventions$', '', t))
            out.append('<li%s><a href="%s"%s>%s</a></li>' % (' class="on"' if d == dst else '', relative(d, dst),
                                                            ' aria-current="page"' if d == dst else '', name))
        out.append('</ul></details>')
    for m in SITE['mods']:
        if m != mod:
            other = index_of(m, kind, code)
            if other:
                out.append(mod_link(dst, site_of(other), label(m, kind, code, other)))
    if kind == 'dev' and mod:
        out.append(mod_link(dst, 'dev/readme.html', DEV['readme']))
        out.append(mod_link(dst, 'dev/conventions.html', text(code, 'conventions')))
    out.append(news_link(dst, code, kind))
    out.append(mod_link(dst, licence_of(code), text(code, 'licence'), dst == licence_of(code)))
    out.append('</nav>')
    return '\n'.join('    ' + x for x in out)


def licence_of(code):
    lic = BuildDocs.in_lang(LICENCE, code)
    return lic if norm(os.path.join(MODULES, *lic.split('/')[:1], 'Docs', *lic.split('/')[1:])) in SITE['have'] else LICENCE


def crumbs(dst, code, kind, mod):
    """The path of the page dst above its title: its module, its group, the program of a window
    (none on a home)."""
    if dst in [home_file(c) for c, *_ in BuildDocs.LANGS] + ['dev/index.html']:
        return ''
    if mod is None:
        if dst == 'dev/index.html':
            return ''
        parts = [('dev/index.html', text(code, 'dev'))]
        if dst.startswith('dev/conventions/'):
            parts.append(('dev/conventions.html', text(code, 'conventions')))
    else:
        src = index_of(mod, kind, code)
        if not src or site_of(src) == dst:
            return ''
        idx = site_of(src)
        parts = [(idx, label(mod, kind, code, src))]
        for sec, labelled, groups in tree(src):
            for g, gid, items in groups:
                for n, p, w, prog in items:
                    if p == dst:
                        parts.append((idx + '#' + gid, short(g)))
                        if prog:
                            parts.append((prog, next(x[0] for x in items if x[1] == prog)))
                        break
                else:
                    continue
                break
            else:
                continue
            break
    return ('<p class="crumbs">' + '<span>/</span>'.join('<a href="%s">%s</a>' % (relative(p, dst), n) for p, n in parts)
            + '</p>\n')


def footer(code, dst, year='2026'):
    return text(code, 'footer').format(year=year, licence=relative(licence_of(code), dst))


def header_home(dst, code, kind):
    """The logo of the header, a link to the home of the set, and the link to the column on a phone."""
    home = home_file(code) if kind == 'guide' else 'dev/index.html'
    return ('<a id="home" href="%s" title="%s">%sAggioCad <span>Docs</span></a>\n        <a class="menu" href="#nav">%s</a>'
            % (relative(home, dst), text(code, 'home'), mark(dst), text(code, 'menu' if kind == 'guide' else 'pages')))


def frame(text_, dst, code, kind, mod, twin=None):
    """A page of the docs in the frame of the website: the logo in its header, the path above its
    title, the column after it, the footer of the site; the link back to the index dropped."""
    text_ = text_.replace(HEADER, header_home(dst, code, kind), 1)
    if 'fonts.googleapis.com' not in text_:
        text_ = text_.replace('<link rel="stylesheet"', FONTS + '<link rel="stylesheet"', 1)
    text_ = re.sub(r'[ \t]*<p><a href="[^"]*">&larr;[^<]*</a></p>[ \t]*\r?\n', '', text_)
    if mod and kind and site_of(index_of(mod, kind, code) or '') == dst:
        # the headings of a module index get the ids the path of its pages links to
        text_ = re.sub(r'<h([23])>(.*?)</h\1>', lambda m: '<h%s id="%s">%s</h%s>' % (m.group(1), slug(m.group(2)),
                                                                                    m.group(2), m.group(1)), text_)
    c = crumbs(dst, code, kind, mod)
    if c:
        text_ = re.sub(r'(<div id="content"[^>]*>\s*)', lambda m: m.group(1) + c, text_, count=1)

    def foot(m):
        if 'Samuel Martineau' not in m.group(1):
            return m.group(0)
        year = re.search(r'&copy; (\d{4})', m.group(1))
        return '<div id="footer">\n        <p>%s</p>\n    </div>' % footer(code, dst, year.group(1) if year else '2026')
    text_ = re.sub(r'<div id="footer">(.*?)</div>', foot, text_, count=1, flags=re.S)
    i = text_.rfind('<div id="footer">')
    nav = nav_column(dst, code, kind, mod, twin)
    if i < 0:
        i = text_.rfind('</body>')
        return text_[:i] + nav + '\n' + text_[i:]
    j = text_.rfind('\n', 0, i) + 1
    return text_[:j] + nav + '\n\n' + text_[j:]


def true_size(path):
    """(width, height) of a picture in CSS pixels: a PNG at 96 dpi per pixel of its pHYs (192 dpi:
    half its pixels), a GIF at its pixels; None when it cannot be read."""
    try:
        with open(path, 'rb') as f:
            data = f.read()
    except OSError:
        return None
    if data[:8] == b'\x89PNG\r\n\x1a\n':
        w, h = struct.unpack('>II', data[16:24])
        i = data.find(b'pHYs', 0, 4096)
        if i > 0:
            x, _, unit = struct.unpack('>IIB', data[i + 4:i + 13])
            dpi = round(x * 0.0254) if unit == 1 else 96
            if dpi > 96:
                w, h = round(w * 96 / dpi), round(h * 96 / dpi)
        return w, h
    if data[:4] == b'GIF8':
        return struct.unpack('<HH', data[6:10])
    return None


def show_pictures(text_, src):
    """The pictures the page names, shown when their file is beside it."""
    title = re.search(r'<h1>(.*?)</h1>', text_, re.S)
    title = BuildDocs.text_of(title.group(1)) if title else ''

    def sub(m):
        name = m.group(1)
        if not os.path.exists(os.path.join(os.path.dirname(src), *name.split('/'))):
            return m.group(0)
        what = 'sample use' if name.lower().endswith('.gif') else 'window'
        size = true_size(os.path.join(os.path.dirname(src), *name.split('/')))
        wh = ' width="%d" height="%d"' % size if size else ''
        alt = html.escape('%s: %s' % (title, what))
        img = '<img src="%s"%s alt="%s">' % (html.escape(name), wh, alt)
        # a window drawn in the light theme too (<Page>-window-light.png, by Shots): that one in
        # light mode, the one of DynALisp Dark in dark mode (docs.css)
        light = re.sub(r'(\.png)$', r'-light\1', name, flags=re.I)
        lpath = os.path.join(os.path.dirname(src), *light.split('/'))
        if light != name and os.path.exists(lpath):
            lsize = true_size(lpath)
            lwh = ' width="%d" height="%d"' % lsize if lsize else ''
            img = ('<img class="light" src="%s"%s alt="%s" loading="lazy">' % (html.escape(light), lwh, alt)
                   + img.replace('<img ', '<img class="dark" ', 1).replace('>', ' loading="lazy">', 1))
        return '<figure class="shot">%s</figure>' % img
    return BuildDocs.PICTURE.sub(sub, text_)


def page(text_, src, dst, kind, twin, missing):
    """A page of the docs for the website."""
    code = BuildDocs.lang_of(src)[0]
    text_ = fix_links(text_, src, dst, missing)
    if kind == 'guide':
        text_ = show_pictures(text_, src)
    if 'name="viewport"' not in text_:
        text_ = text_.replace('<meta charset="utf-8">', '<meta charset="utf-8">\n    ' + VIEWPORT, 1)
    return frame(text_, dst, code, kind, BuildDocs.kind_of(src)[0], twin)


def template(dst, code, kind, title, body, twin=None, langs=True, mod=None, home=False):
    """A page of the website made here (the homes, the Markdown files), in the frame of the
    others: mod, the module whose column it shows."""
    nav = ''
    if langs:
        if kind == 'guide':
            nav = ('\n        <nav class="lang" aria-label="Language">'
                   + ''.join('<span class="on" title="%s">%s</span>' % (name, label_) if c == code
                             else '<a href="%s" hreflang="%s" lang="%s" title="%s">%s</a>'
                             % (home_file(c), c, c, name, label_)
                             for c, _, label_, name, _ in BuildDocs.LANGS)
                   + '</nav>')
        else:
            nav = ('\n        <nav class="lang" aria-label="Language">'
                   + ''.join('<span class="on" title="%s">%s</span>' % (name, label_) if c == 'en'
                             else '<span class="off" title="The developer docs are in English only">%s</span>' % label_
                             for c, _, label_, name, _ in BuildDocs.LANGS)
                   + '</nav>')
    page_ = ('<!DOCTYPE html>\n<html lang="%s">\n<head>\n    <meta charset="utf-8">\n    %s\n'
             '    <title>%s</title>\n    <link rel="stylesheet" href="%s">\n</head>\n<body%s>\n'
             '    <div id="header">\n        %s%s\n    </div>\n'
             '    <div id="content"%s>\n%s\n    </div>\n'
             '    <div id="footer">\n        <p>%s</p>\n    </div>\n</body>\n</html>\n'
             % (code, VIEWPORT, html.escape(title), relative('docs.css', dst), ' class="home"' if home else '',
                HEADER, nav, ' class="md"' if kind == 'dev' and not home else '', body,
                footer(code, dst)))
    return frame(page_, dst, code, kind, mod, twin)


def module_indexes(pages, code):
    """{module: (path, title, sentence)} of the module indexes of DocsPages.txt in the
    language code, the English one for a module without an index in that language."""
    suf = next(s for c, s, *_ in BuildDocs.LANGS if c == code)
    idx = {}
    for path, t, s in pages:
        mod, _, rest = path.partition('/')
        if rest == 'index.htm':
            idx.setdefault(mod, (path, t, s))
        elif suf and rest == 'index%s.htm' % suf:
            idx[mod] = (path, t, s)
    return idx


ROW = re.compile(r'<tr[^>]*><td><a href="([^"#:]+\.htm)[^"]*">(.*?)</a></td>(.*?)</tr>', re.S)
HEADING = re.compile(r'<h([23])>(.*?)</h\1>', re.S)
FIXW = re.compile(r'<span class="fixw[^"]*">(.*?)</span>', re.S)


def plain(fragment):
    return html.unescape(BuildDocs.text_of(fragment))


def command_names(fragments):
    """The commands and aliases named in fixw in the html fragments, each once (never a
    pattern such as Pst-*, a path or a file)."""
    names = []
    for frag in fragments:
        for n in FIXW.findall(frag):
            n = plain(n)
            if re.fullmatch(r'[\w-]+', n) and n.upper() not in (x.upper() for x in names):
                names.append(n)
    return names


def tools(pages, code):
    """The tools of every module for the search box of the home in the language code:
    [title, link, module, group, commands, description, words], read from the rows of the
    module indexes (the group: their h3, else their h2) and from each page: its h1, its
    commands and aliases (the syntax of its index row, its rows Command and Default aliases, its table of
    command names and aliases, whose names go in words), and its description (the paragraphs
    of its first h2; the first paragraph after its h1 when it has no h2)."""
    out, seen = [], set()
    listed = {p for p, *_ in pages}
    for mod, (path, mtitle, _) in sorted(module_indexes(pages, code).items(),
                                         key=lambda i: (i[0].upper() != 'DYNALISP', i[0].upper())):
        src = os.path.join(MODULES, mod, 'Docs', *path.split('/')[1:])
        with open(src, encoding='utf-8') as f:
            index = f.read()
        heads = [(m.start(), plain(m.group(2))) for m in HEADING.finditer(index)]
        for m in ROW.finditer(index):
            link = mod + '/' + m.group(1)
            if link not in listed or link in seen:
                continue
            seen.add(link)
            group = ''
            for at, h in heads:
                if at < m.start():
                    group = h
            with open(os.path.join(MODULES, mod, 'Docs', *m.group(1).split('/')), encoding='utf-8') as f:
                text_ = f.read()
            h1 = re.search(r'<h1>(.*?)</h1>', text_, re.S)
            title = plain(h1.group(1)) if h1 else plain(m.group(2))
            labels = '|'.join(re.escape(l) for l in BuildDocs.command_labels())
            syntax = ' '.join(re.findall(r'<td>(?:%s)</td>\s*<td>(.*?)</td>' % labels, text_, re.S))
            block = re.search(r'<!-- dyl:aliases -->(.*?)<!-- /dyl:aliases -->', text_, re.S)
            rows = re.findall(r'<tr><td>(.*?)</td><td>(.*?)</td><td>(.*?)</td></tr>', block.group(1), re.S) if block else []
            names = command_names([m.group(3), syntax] + [r[0] + r[1] for r in rows])
            h2 = re.search(r'<h2[^>]*>.*?</h2>(.*?)(?=<h2|$)', text_, re.S)
            paras = [plain(x) for x in re.findall(r'<p>(.*?)</p>', h2.group(1) if h2 else '', re.S)]
            if not paras:
                first = re.search(r'<p>(.*?)</p>', text_[h1.end():] if h1 else text_, re.S)
                paras = [plain(first.group(1))] if first else []
            words = ' '.join(dict.fromkeys(plain(r[2]) for r in rows if plain(r[2]).upper() != title.upper()))
            out.append([title, link, mtitle or mod, group, ' '.join(names), ' '.join(paras), words])
    return out


SEARCH_JS = """(function () {
  var box = document.getElementById('search'), q = document.getElementById('q'),
      found = document.getElementById('found'), res = document.getElementById('results'),
      body = res.querySelector('tbody'), mods = document.getElementById('modules'),
      tools = JSON.parse(document.getElementById('tools').textContent),
      words = JSON.parse(box.getAttribute('data-found'));
  function fold(s) {
    return s.normalize('NFD').replace(/[\\u0300-\\u036f]/g, '').toLowerCase();
  }
  tools.forEach(function (t) {
    t.name = fold(t[0]); t.cmds = fold(t[4]);
    t.all = fold(t.join(' '));
    var i = t[5].search(/[.!?](\\s|$)/);
    t.short = i < 0 ? t[5] : t[5].slice(0, i + 1);
  });
  function cell(tr) {
    var td = document.createElement('td');
    tr.appendChild(td);
    return td;
  }
  function show() {
    var terms = fold(q.value).split(/\\s+/).filter(Boolean);
    body.textContent = '';
    if (!terms.length) {
      res.hidden = true; mods.hidden = false; found.textContent = '';
      return;
    }
    function all(s) { return terms.every(function (w) { return s.indexOf(w) >= 0; }); }
    var hits = tools.filter(function (t) { return all(t.all); }).map(function (t) {
      return [all(t.name) ? 0 : all(t.cmds) ? 1 : 2, t];
    }).sort(function (a, b) { return a[0] - b[0] || a[1][0].localeCompare(b[1][0]); });
    hits.forEach(function (h) {
      var t = h[1], tr = document.createElement('tr'), td = cell(tr), a = document.createElement('a');
      a.href = t[1]; a.textContent = t[0]; td.appendChild(a);
      var where = document.createElement('span');
      where.className = 'where'; where.textContent = t[2] + (t[3] ? ' \\u00b7 ' + t[3] : '');
      td.appendChild(where);
      cell(tr).textContent = t.short;
      body.appendChild(tr);
    });
    var n = hits.length;
    found.textContent = (n > 1 ? words[2] : words[n]).replace('{n}', n);
    res.hidden = !n; mods.hidden = true;
  }
  function keep() {
    try {
      var u = new URL(location.href);
      if (q.value) { u.searchParams.set('q', q.value); } else { u.searchParams.delete('q'); }
      history.replaceState(null, '', u);
    } catch (e) {}
  }
  q.addEventListener('input', function () { show(); keep(); });
  q.addEventListener('keydown', function (e) {
    if (e.key === 'Escape') { q.value = ''; show(); keep(); }
    if (e.key === 'Enter') {
      var a = body.querySelector('a');
      if (a) { location.href = a.href; }
    }
  });
  document.addEventListener('keydown', function (e) {
    if (e.key === '/' && document.activeElement !== q && !/INPUT|TEXTAREA/.test(document.activeElement.tagName)) {
      e.preventDefault(); q.focus();
    }
  });
  try { q.value = new URLSearchParams(location.search).get('q') || ''; } catch (e) {}
  box.hidden = false;
  show();
})();"""


def search_box(data, code, label=None):
    """The search box of the home: the tools as JSON in the page, filtered as the user types
    (every word in the name, the commands, the module, the group or the description, accents
    and case ignored), the module table hidden while it shows results. Without JavaScript
    the box stays hidden and the home is the module table alone. (box, script): the script
    goes after the module table, which it hides. data: the tools (tools()), label: the label of
    the box (Search the tools)."""
    data = json.dumps(data, ensure_ascii=False, separators=(',', ':')).replace('</', '<\\/')
    found = html.escape(json.dumps(text(code, 'found'), ensure_ascii=False), quote=True)
    return ('<div class="search" id="search" data-found="%s" hidden>\n'
            '<label for="q">%s</label>\n'
            '<input type="search" id="q" placeholder="%s" autocomplete="off" spellcheck="false" aria-describedby="found">\n'
            '<p class="found" id="found" aria-live="polite"></p>\n</div>\n'
            '<div class="programs commands wide" id="results" hidden>\n<table>\n<thead><tr><th>%s</th><th>%s</th></tr></thead>\n'
            '<tbody></tbody>\n</table>\n</div>\n'
            % (found, label or text(code, 'search'), html.escape(text(code, 'hint')), text(code, 'tool'), text(code, 'desc')),
            '\n<script type="application/json" id="tools">%s</script>\n<script>\n%s\n</script>' % (data, SEARCH_JS))


def banner(code, dst=None):
    """The banner of the User Guide home in the language code (English for a language it does not
    have), its dark version in the dark mode of the browser: copies of the AggioCad banner of the
    brand kit (Aggio-Labs/.github, assets/brand/produits), shown 760 px wide at most."""
    ext = '.fr' if code == 'fr' else ''
    with open(os.path.join(REPO, 'Contents', 'Resources', 'Icons', 'aggiocad-banner%s.svg' % ext), encoding='utf-8') as f:
        w, h = (float(v) for v in re.search(r'width="([\d.]+)" height="([\d.]+)"', f.read()).groups())
    img = relative('images/aggiocad-banner', dst or home_file(code))
    return ('<div class="hero"><h1><picture><source media="(prefers-color-scheme: dark)" srcset="%s-dark%s.svg">'
            '<img src="%s%s.svg" width="760" height="%d" alt="AggioCad"></picture></h1></div>\n'
            % (img, ext, img, ext, round(760 * h / w)))


def guide_home(pages, code):
    """The User Guide home in the language code, kept simple: the banner, the search box of the
    tools, the Download and All the tools buttons, and the modules, the Dynalisp module first, each
    one its index in that language when it has one. The Developer home is built the same way."""
    dst = home_file(code)
    idx = module_indexes(pages, code)
    mods = sorted(idx, key=lambda m: (m.upper() != 'DYNALISP', m.upper()))
    cards = ''.join('<a href="%s"><strong>%s</strong><span>%s</span></a>\n'
                    % (html.escape(idx[m][0]), LABELS[m].get(code, LABELS[m]['en']) if m in LABELS else idx[m][1] or m,
                       idx[m][2]) for m in mods)
    first = idx[mods[0]][0] if mods else dst
    body = home_body(code, dst, tools(pages, code), text(code, 'search'),
                     [(RELEASES, text(code, 'download')), (first, text(code, 'all'))], cards, text(code, 'needs'))
    return template(dst, code, 'guide', 'AggioCad Docs', body, mod='Dynalisp', home=True)


def home_body(code, dst, found, label, buttons, cards, needs=None):
    """The content of a home: the banner, the buttons [(link, text)], the first one primary, what
    it needs in a short line (the version of AutoCAD, said only on the User Guide home), the search
    box (found: the tools it searches, label: its label) and the cards of the modules, which its
    results replace."""
    box, script = search_box(found, code, label)
    links = ''.join('<a%s href="%s">%s</a>' % (' class="primary"' if i == 0 else '', html.escape(h), t)
                    for i, (h, t) in enumerate(buttons))
    return (banner(code, dst) + '<p class="cta">%s</p>\n' % links +
            ('<p class="needs">%s</p>\n' % needs if needs else '') + box +
            '<div id="modules">\n<h2>%s</h2>\n<div class="modcards">\n%s</div>\n</div>%s'
            % (text(code, 'modules'), cards, script))


def dev_home(pages):
    """The Developer home, built as the User Guide home: the banner, the search box of the
    developer docs of the tools (those that have a dev page), the Source on GitHub and Read me
    buttons, and the modules (their developer index)."""
    dst = 'dev/index.html'
    found = []
    for t in tools(pages, 'en'):
        mod, _, rest = t[1].partition('/')
        if norm(os.path.join(MODULES, mod, 'DevDocs', *rest.split('/'))) in SITE['have']:
            found.append([t[0], relative('dev/' + t[1], dst)] + t[2:])
    cards = ''
    for m in SITE['mods']:
        src = index_of(m, 'dev', 'en')
        if not src:
            continue
        with open(src, encoding='utf-8') as f:
            first = re.search(r'</h1>\s*<p>(.*?)</p>', f.read(), re.S)
        sentence = re.split(r'(?<=[.:])\s', plain(first.group(1)))[0].rstrip(':') if first else ''
        cards += '<a href="%s"><strong>%s</strong><span>%s</span></a>\n' % (
            relative(site_of(src), dst), label(m, 'dev', 'en', src), html.escape(sentence))
    body = home_body('en', dst, found, DEV['search'],
                     [(SOURCE, DEV['source']), (relative('dev/readme.html', dst), DEV['readme'])], cards)
    return template(dst, 'en', 'dev', 'AggioCad for Developers', body, mod='Dynalisp', home=True)


def git(*args):
    """The output of a git command in the repository, None when git cannot run it."""
    try:
        return subprocess.run(['git', '-C', REPO] + list(args), capture_output=True, text=True,
                              encoding='utf-8', check=True).stdout
    except (OSError, subprocess.CalledProcessError):
        return None


def commits(rng, *opts):
    """[(hash, date, subject, body)] of the commits of the range rng, newest first."""
    out = git('log', *opts, '--format=%H%x1f%cs%x1f%s%x1f%b%x1e', rng) or ''
    return [tuple(c.strip('\n').split('\x1f')) for c in out.split('\x1e') if c.strip()]


def dev_news():
    """What's New of the Developer docs: every change merged into the branch built, newest first,
    as git records it, by version (the tags v<version> it holds; Next before the last one): each
    pull request merged, its title and number, then each of its commits; each commit made on the
    branch itself alone. Needs the whole history (fetch-depth: 0 in docs.yml)."""
    dst = DEV_NEWS
    sha = lambda h: '<a class="sha" href="%s/commit/%s">%s</a>' % (SOURCE, h, h[:7])
    tags = [t for t in (git('tag', '--merged', 'HEAD', '--sort=-creatordate', 'v*') or '').split() if t]
    ranges, top = [], 'HEAD'
    for t in tags:
        ranges.append(('Next' if top == 'HEAD' else top, top, t))
        top = t
    ranges.append(('Next' if top == 'HEAD' else top, top, None))
    parts = []
    for name, hi, lo in ranges:
        rows = commits(hi if lo is None else '%s..%s' % (lo, hi), '--first-parent')
        if not rows:
            continue
        if name == 'Next':
            head, when = 'Next', 'Not released yet'
        else:
            head = '<a href="https://github.com/Aggio-Labs/AggioCad/releases/tag/%s">%s</a>' % (name, name[1:])
            when = 'Released ' + (git('log', '-1', '--format=%cs', name) or '').strip()
            if lo is None:
                when += ', with what came before'
        items = []
        for h, date, subject, body in rows:
            parents = (git('rev-list', '--parents', '-n', '1', h) or '').split()[1:]
            if len(parents) > 1:
                pr = re.search(r'#(\d+)', subject)
                lines = [l.strip() for l in body.splitlines() if l.strip() and not l.startswith('Co-Authored')]
                title = lines[0] if lines else re.sub(r'^Merge pull request #\d+:?\s*(from \S+)?', '', subject).strip()
                title = title or subject
                inner = commits('%s..%s' % (parents[0], parents[1]), '--no-merges')
                items.append('<li class="pr"><p>%s %s <span class="when">%s</span> %s</p>\n<ul>\n%s</ul></li>' % (
                    '<a class="num" href="%s/pull/%s">#%s</a>' % (SOURCE, pr.group(1), pr.group(1)) if pr else '',
                    html.escape(title), date, sha(h),
                    ''.join('<li>%s %s <span class="when">%s</span></li>\n' % (sha(c), html.escape(t), d)
                            for c, d, t, _ in inner)))
            else:
                items.append('<li class="one"><p>%s %s <span class="when">%s</span></p></li>' % (sha(h), html.escape(subject), date))
        parts.append('<h2>%s</h2>\n<p class="released">%s</p>\n<ul class="log">\n%s\n</ul>' % (head, when, '\n'.join(items)))
    if not parts:
        parts = ['<p>The history of git is not available where the website was built.</p>']
    body = ('<h1>What\'s New for Developers</h1>\n<p>Every change merged, newest first, as git records it: '
            'each pull request with its commits, by version. What the users see of them is in the '
            '<a href="%s">What\'s New</a> of the User Guide.</p>\n%s'
            % (relative(NEWS, dst), '\n'.join(parts)))
    return template(dst, 'en', 'dev', "What's New for Developers", body, twin=NEWS)


def render_md(src, dst, title, missing):
    """A Markdown file of the repository as a page of the Developer docs."""
    with open(os.path.join(REPO, src), encoding='utf-8') as f:
        md = f.read()
    body = markdown.markdown(md, extensions=['tables', 'fenced_code', 'toc', 'sane_lists'])

    def sub(m):
        file = m.group(2)
        if not file:
            return m.group(0)
        target = site_of(os.path.normpath(os.path.join(REPO, os.path.dirname(src), file)))
        if target is None:
            target = OUTSIDE.get(file.replace('\\', '/').upper())
            if target and target.startswith('http'):
                return m.group(1) + target + m.group(3)
        if target is None:
            missing.append((dst, file))
            return m.group(1) + '#' + m.group(3)
        return m.group(1) + relative(target, dst) + m.group(3)
    body = LINK.sub(sub, body)
    # A link to nothing on the website keeps its text only:
    body = re.sub(r'<a href="#">(.*?)</a>', r'\1', body)
    if not body.lstrip().startswith('<h1'):
        body = '<h1>%s</h1>\n%s' % (html.escape(title), body)
    return template(dst, 'en', 'dev', title, body)


README = """# AggioCad Docs

The documentation of [AggioCad](https://github.com/Aggio-Labs/AggioCad), published at
{url}:
the **User Guide** (what each tool does and how to use it) and the **Developer docs**
(`dev/`: how the code works).

This repository is **generated**: every push to the main branch of the source,
[AggioCad.bundle](https://github.com/Aggio-Labs/AggioCad.bundle), rebuilds it
(`Installer/Docs/BuildSite.py`, `.github/workflows/docs.yml`). Do not edit it here: a
change made here is overwritten by the next publication. A page the docs no longer have
is kept, for the versions of AggioCad installed that still open it.

The pages of the LeeMac sample module are copies of the help pages of Lee Mac's programs,
delivered for consistency purposes only: the programs and their descriptions are the work
of Lee Mac (https://www.lee-mac.com), who keeps all the credit for them, and each page
links to its original.
"""


def inside(path, folder):
    """True when path is folder or a folder under it (False on another drive)."""
    try:
        return os.path.commonpath([norm(path), norm(folder)]) == norm(folder)
    except ValueError:
        return False


def write(out, dst, content):
    d = os.path.join(out, *dst.split('/'))
    os.makedirs(os.path.dirname(d), exist_ok=True)
    with open(d, 'w', encoding='utf-8', newline='\n') as f:
        f.write(content)


def main():
    if len(sys.argv) != 2:
        sys.exit('Usage: python Installer\\Docs\\BuildSite.py <folder>')
    if markdown is None:
        sys.exit('The markdown package is needed: pip install markdown')
    out = os.path.abspath(sys.argv[1])
    releases = os.path.join(REPO, 'Releases')
    # Outside the repository, or in a folder of its own under Releases (never Releases itself,
    # which holds the build of the setup):
    if inside(out, REPO) and not (inside(out, releases) and norm(out) != norm(releases)):
        sys.exit('Build the website outside the repository, or in a folder under Releases: ' + out)
    pages = read_pages()
    known = BuildDocs.git_files()
    mods = sorted({p.split('/')[0] for p, *_ in pages})
    os.makedirs(out, exist_ok=True)
    missing = []
    count = {'guide': 0, 'dev': 0}
    # The files of both sets, and the twin of each page (the same tool in the other set):
    files = []
    for mod in mods:
        for folder, kind in (('Docs', 'guide'), ('DevDocs', 'dev')):
            src_dir = os.path.join(MODULES, mod, folder)
            for root, _, names in os.walk(src_dir):
                for name in names:
                    s = os.path.join(root, name)
                    if norm(s) in known:
                        files.append((s, kind))
    have = {norm(s) for s, _ in files}
    SITE['have'] = have
    SITE['mods'] = sorted(mods, key=lambda m: (m.upper() != 'DYNALISP', m.upper()))
    for s, kind in files:
        dst = site_of(s)
        d = os.path.join(out, *dst.split('/'))
        os.makedirs(os.path.dirname(d), exist_ok=True)
        if not s.lower().endswith('.htm'):
            shutil.copyfile(s, d)
            continue
        t = BuildDocs.twin(s)
        twin = site_of(t) if norm(t) in have else None
        if dst in (NEWS, BuildDocs.in_lang(NEWS, 'fr')):
            twin = DEV_NEWS
        if twin is None:
            # no page of the other set for this tool: the index of its module in that set
            mod = BuildDocs.kind_of(s)[0]
            idx = os.path.join(MODULES, mod, 'DevDocs' if kind == 'guide' else 'Docs', 'index.htm')
            twin = site_of(idx) if norm(idx) in have else None
        with open(s, encoding='utf-8', newline='') as f:
            content = f.read()
        with open(d, 'w', encoding='utf-8', newline='') as f:
            f.write(page(content, s, dst, kind, twin, missing))
        count[kind] += 1
    for s, d in FILES:
        d = os.path.join(out, *d.split('/'))
        os.makedirs(os.path.dirname(d), exist_ok=True)
        shutil.copyfile(os.path.join(REPO, s), d)
    for code, *_ in BuildDocs.LANGS:
        write(out, home_file(code), guide_home(pages, code))
    for src, dst, title in MARKDOWN:
        write(out, dst, render_md(src, dst, title, missing))
    write(out, 'dev/index.html', dev_home(pages))
    write(out, DEV_NEWS, dev_news())
    write(out, 'README.md', README.format(url=URL))
    open(os.path.join(out, '.nojekyll'), 'w').close()
    for dst, file in missing:
        print('Not on the website: %s links to %s' % (dst, file))
    print('Docs website built in %s: %d guide pages, %d dev pages written, the pages already there kept.'
          % (out, count['guide'], count['dev']))


def read_pages():
    """The pages of DocsPages.txt: [(path, title, sentence)], title and sentence for an index."""
    out = []
    with open(PAGES, encoding='utf-8') as f:
        for line in f:
            line = line.rstrip('\r\n')
            if line and not line.startswith('#'):
                path, *info = line.split('\t')
                out.append((path, *(info + ['', ''])[:2]))
    return out


if __name__ == '__main__':
    main()
