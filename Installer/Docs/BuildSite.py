# BuildSite.py - the AggioCad docs website
# Copyright (C) 2026  Samuel Martineau, GNU General Public License v3
#
#   python Installer\Docs\BuildSite.py <folder>
#
r"""Build the AggioCad docs website in a folder.

Builds the docs website in <folder>, published on GitHub Pages
(https://aggio-labs.github.io/AggioCad.docs/) by .github/workflows/docs.yml, which pushes it
to the public repository Aggio-Labs/AggioCad.docs. The docs are edited only here: the
website is a copy of them, made again on every push to main, never edited in AggioCad.docs.
Needs the markdown package (pip install markdown).

Two sets, the User Guide and the Developer docs, each with its home: the navigation column of every
page leads to the other set (Developer docs, Back to the User Guide), and the header has one tab,
What's New: the page of every version released (Resources\Docs\Core\Agl-WhatsNew.htm):

  <folder>\index.html             the User Guide home: AggioCad, then its modules (index.fr.html
                                  in French, index.<code>.html for each language of
                                  BuildDocs.LANGS), and a search box filtering the tools of all
  <folder>\AggioCad\...           the User Guide of the host: Contents\Resources\Docs
  <folder>\<Module>\...           the User Guide of a module: Contents\Modules\<Module>\Docs
  <folder>\dev\index.html         the Developer home: as the User Guide home, for programmers
  <folder>\dev\readme.html        README.md
  <folder>\dev\conventions.html   Conventions\README.md, the core of the conventions
  <folder>\dev\conventions\...    Conventions\<Topic>.md, the conventions of each larger topic
  <folder>\dev\AggioCad\...       the Developer docs of the host: Contents\Resources\DevDocs
  <folder>\dev\<Module>\...       the Developer docs of a module: Contents\Modules\<Module>\DevDocs
  <folder>\dev\licences\...       the licences the README links to
  <folder>\docs.css, images\, README.md, AGENTS.md (AGENTS), .nojekyll; a CLAUDE.md there is removed
  <folder>\.editorconfig, .gitattributes  the parts of Aggio Labs of the ones of this repository
                                  (down to their line "# --- This repository ---", SHARED_END)

Every relative link of a page is pointed to the place of its target on the website (a
guide page linking to its dev page, the stylesheet...). The link of the column to the other set
leads to the page of the same tool there when it has one, else to the home of that set.
The pictures a guide page names (<!-- picture: images/<Page>-window.png -->) are shown once
their file is in the images folder beside the page, at their true size: a PNG drawn at
192 dpi (its pHYs, Installer\Windows\Shots) at half its pixels, never enlarged to fill the
column (a picture wider than the column is scaled down to fit). A window is drawn in AggioCad Dark,
shown in dark mode, and in the light theme (<Page>-window-light.png), shown in light mode.

Every page has the same frame (docs.css): the header (the logo, which leads to the home of
its set, the language switch and What's New), the navigation column (the link to the other set,
first, then every page of its module index by group, the windows of a program under it, the page
shown picked; the other modules,
the conventions in the Developer docs and the Licence under it), the path of the page above its
title (module / group / program of a window) and the same footer, which links the Licence (the
credits of a page of Lee Mac are kept as they are). The link back to the index at the end of a
page is dropped: the column and the path lead there. The two homes, of the User Guide and of
the Developer docs, are made alike (home_body): the banner, two buttons, the search box of the
tools and the modules.

A page already in <folder> is kept, even when the docs no longer have it (renamed, moved,
deleted): an installed DynALisp opens the pages of its own version, which stay on the
website. Only the pages the docs have are written again.

The pages are the ones git knows (never those of MyTools, ignored) of the modules of
DocsPages.txt (BuildDocs.py): run BuildDocs.py first. DynALisp opens a guide page of the
list on the website (Agl:DocsTarget of AggioCad.mnl).
"""

import argparse
import html
import json
import os
import re
import shutil
import struct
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
FONTS = (
    '<link rel="preconnect" href="https://fonts.googleapis.com">\n'
    '    <link rel="preconnect" href="https://fonts.gstatic.com" crossorigin>\n'
    '    <link rel="stylesheet" href="https://fonts.googleapis.com/css2?family=Hanken+Grotesk:wght@400;500;600;700'
    '&amp;family=JetBrains+Mono:wght@400;500;600&amp;display=swap">\n    '
)
# The logo in the header: the logo of Installer\Logo\BuildLogo.py, its ring the colour of the text
# The page of the licence, in the docs of the host, linked from the column and the footer:
LICENCE = 'AggioCad/Licence.htm'
# The page of What's New, every version released (BuildDocs.py writes it from CHANGELOG.md),
# the third tab of the header:
NEWS = 'AggioCad/Core/Agl-WhatsNew.htm'

# The Markdown files rendered on the website: (source, page on the website, title):
MARKDOWN = [
    ('README.md', 'dev/readme.html', 'Read Me'),
    (os.path.join('Conventions', 'README.md'), 'dev/conventions.html', 'AggioCad Conventions'),
    (
        os.path.join('Contents', 'Modules', 'LeeMac', 'LEE-MAC-LICENCE.md'),
        'dev/licences/LEE-MAC-LICENCE.html',
        'Lee Mac Licence',
    ),
]
# The conventions of each larger topic, Conventions\<Topic>.md, titled by their first heading (the
# core, Conventions\README.md, is above):
CONVENTIONS = os.path.join(REPO, 'Conventions')
for _name in sorted(os.listdir(CONVENTIONS)) if os.path.isdir(CONVENTIONS) else []:
    if _name.lower().endswith('.md') and _name.lower() != 'readme.md':
        with open(os.path.join(CONVENTIONS, _name), encoding='utf-8') as _f:
            _h1 = re.match(r'#\s+(.*)', _f.readline())
        MARKDOWN.append(
            (
                os.path.join('Conventions', _name),
                f'dev/conventions/{_name[:-3]}.html',
                '%s Conventions' % (_h1.group(1).strip() if _h1 else _name[:-3]),
            )
        )
# Other files the pages link to, copied to the website:
FILES = [(os.path.join('Contents', 'Resources', 'docs.css'), 'docs.css')] + [
    (os.path.join('Contents', 'Resources', 'Icons', _b), 'images/' + _b)
    for _b in (
        'aggiocad-logo.svg',
        'aggiocad-logo-dark.svg',
        'aggiocad-banner.svg',
        'aggiocad-banner-dark.svg',
        'aggiocad-banner.fr.svg',
        'aggiocad-banner-dark.fr.svg',
    )
]
# The links of the Markdown files to what is not on the website: their address (or None:
# the text is kept, without its link):
OUTSIDE = {
    'CHANGELOG.MD': RELEASES,
    'LICENSE': 'https://www.gnu.org/licenses/gpl-3.0.html',
    'LICENCES/LEE-MAC-LICENCE.MD': 'dev/licences/LEE-MAC-LICENCE.html',
}

# The texts of the site in each language of BuildDocs.LANGS (English for another one):
TEXTS = {
    'en': {
        'guide': 'User Guide',
        'dev': 'Developers',
        'news': "What's New",
        'home': 'Home',
        'menu': 'Tools',
        'pages': 'Pages',
        'basics': 'Basics',
        'licence': 'Licence',
        'conventions': 'Conventions',
        'to_dev': 'Developer docs',
        'to_guide': 'Back to the User Guide',
        'footer': 'Author: Samuel Martineau, Copyright &copy; {year} &ndash; free software, '
        'see the <a href="{licence}">Licence</a>',
        'search': 'Search the tools',
        'hint': 'Name, command, alias or keyword',
        'tool': 'Tool',
        'desc': 'Description',
        'found': ['No tool found', '1 tool found', '{n} tools found'],
        'download': 'Download',
        'all': 'All the tools',
        'modules': 'Modules',
        'needs': 'For AutoCAD 2025 and later, on Windows.',
    },
    'fr': {
        'guide': "Guide d'utilisation",
        'dev': 'D&eacute;veloppeurs',
        'news': 'Nouveaut&eacute;s',
        'home': 'Accueil',
        'menu': 'Outils',
        'pages': 'Pages',
        'basics': 'Bases',
        'licence': 'Licence',
        'conventions': 'Conventions',
        'to_dev': 'Docs d&eacute;veloppeur',
        'to_guide': "Retour au guide d'utilisation",
        'footer': 'Auteur : Samuel Martineau, Copyright &copy; {year} &ndash; logiciel libre, '
        'voir la <a href="{licence}">Licence</a>',
        'search': 'Rechercher un outil',
        'hint': 'Nom, commande, alias ou mot-clé',
        'tool': 'Outil',
        'desc': 'Description',
        'found': ['Aucun outil trouvé', '1 outil trouvé', '{n} outils trouvés'],
        'download': 'Télécharger',
        'all': 'Tous les outils',
        'modules': 'Modules',
        'needs': 'Pour AutoCAD 2025 et plus récent, sous Windows.',
    },
}
# The texts of the Developer home (in English only, as the Developer docs):
DEV = {'source': 'Source on GitHub', 'readme': 'Read me', 'search': 'Search the developer docs'}
# The What's New of the Developer docs: every change merged, from
# Installer\Docs\CHANGELOG.dev.md (dev_news):
DEV_NEWS = 'dev/whats-new.html'
# The short name of a module in the column and on the home (its index title for another one):
LABELS = {
    'AggioCad': {'en': 'AggioCad'},
    'Dynalisp': {'en': 'DynALisp'},
    'LeeMac': {'en': 'LeeMac'},
}
HEADER = '<p>AggioCad <span>Docs</span></p>'
LINK = re.compile(r'((?:href|src|srcset)=")([^"#:]*)((?:#[^"]*)?")')


def order(mod):
    """Return the sort key of a module: the host (AggioCad), the Dynalisp module, then by name."""
    return (mod.upper() != BuildDocs.HOST.upper(), mod.upper() != 'DYNALISP', mod.upper())


def text(code, key):
    """Return the text key of the website in the language code (English when it has none)."""
    return TEXTS.get(code, TEXTS['en'])[key]


def home_file(code):
    """Return the User Guide home of a language.

    index.html in English, index.<code>.html otherwise (the name Agl:DocsAll opens).
    """
    return 'index.html' if code == 'en' else f'index.{code}.html'


def norm(path):
    """Return path normalized, for comparing paths (case ignored on Windows)."""
    return os.path.normcase(os.path.normpath(path))


def site_of(src):
    """Return the place on the website (a path with /) of the source file src.

    src is a full path. None when the website does not have it.
    """
    rel = os.path.relpath(src, REPO).split(os.sep)
    if (
        len(rel) > 4
        and rel[0] == 'Contents'
        and rel[1] == 'Modules'
        and rel[3] in ('Docs', 'DevDocs')
    ):
        return '/'.join((['dev'] if rel[3] == 'DevDocs' else []) + [rel[2]] + rel[4:])
    # (the docs of the host, AggioCad/<path>, see BuildDocs.root_of)
    if (
        len(rel) > 3
        and rel[0] == 'Contents'
        and rel[1] == 'Resources'
        and rel[2] in ('Docs', 'DevDocs')
    ):
        return '/'.join((['dev'] if rel[2] == 'DevDocs' else []) + [BuildDocs.HOST] + rel[3:])
    for s, d, *_ in MARKDOWN + FILES:
        if norm(src) == norm(os.path.join(REPO, s)):
            return d
    return None


def relative(target, frm):
    """Return the link from the page frm to target, both places on the website."""
    return os.path.relpath(target, os.path.dirname(frm) or '.').replace(os.sep, '/')


def fix_links(text_, src, dst, missing):
    """Return the page src with its relative links pointed to their targets on the website.

    The page is at dst on the website. A target the website does not have is listed in missing.
    """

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
    """Return the What's New page in the language code (in English when it has no copy yet)."""
    page_ = BuildDocs.in_lang(NEWS, code)
    have = (
        norm(os.path.join(BuildDocs.root_of(page_.split('/')[0]), 'Docs', *page_.split('/')[1:]))
        in SITE['have']
    )
    return page_ if have or not SITE['have'] else NEWS


def news_link(dst, code, kind):
    """Return the What's New link of the column.

    In the User Guide, the page of every version for the users, in the language of the page; in
    the Developer docs, every change merged (dev_news).
    """
    target = news_of(code) if kind == 'guide' else DEV_NEWS
    on = dst in ((NEWS, target) if kind == 'guide' else (DEV_NEWS,))
    return mod_link(dst, target, text(code, 'news'), on).replace('class="mod', 'class="mod news', 1)


def space_link(dst, code, kind, twin):
    """Return the link of the column to the other set.

    Developer docs from the User Guide, back to the User Guide from the Developer docs; to the same
    tool there (twin, a place on the website or None), else to the home of that set.
    """
    if kind == 'guide':
        return '<a class="space" href="{}">{} &rarr;</a>'.format(
            relative(twin or 'dev/index.html', dst),
            text(code, 'to_dev'),
        )
    return '<a class="space" href="{}">&larr; {}</a>'.format(
        relative(twin or home_file(code), dst),
        text(code, 'to_guide'),
    )


# ---- The frame of every page: the header, the navigation column, the path, the footer ----

# What the frame needs of the whole site, set by main(): the modules (the host first, see order)
# and the files of their docs known to git
SITE = {'mods': [], 'have': set()}
TREES = {}
TOKEN = re.compile(
    r'<h2[^>]*>(.*?)</h2>|<h3[^>]*>(.*?)</h3>'
    r'|<tr( class="window")?[^>]*><td><a href="([^"#:]+\.htm)[^"]*">(.*?)</a>',
    re.S,
)


def slug(fragment):
    """Return the id of a heading of a module index, from its text (accents dropped)."""
    t = unicodedata.normalize('NFD', plain(fragment))
    return re.sub(
        r'[^a-z0-9]+', '-', ''.join(c for c in t if not unicodedata.combining(c)).lower()
    ).strip('-')


def short(fragment):
    """Return a heading of a module index as the column shows it.

    Its text without the English name in parentheses of a French group (Dessin (Draw)).
    """
    return html.escape(re.sub(r'\s*\([^)]*\)$', '', plain(fragment)))


def mark(dst):
    """Return the logo of AggioCad on the page dst.

    Its dark version shows in the dark mode of the browser (docs.css: #home .mark).
    """
    logo = relative('images/aggiocad-logo.svg', dst)
    return (
        '<picture class="mark"><source media="(prefers-color-scheme: dark)" srcset="{}">'
        '<img src="{}" width="26" height="24" alt=""></picture>'.format(
            logo[:-4] + '-dark.svg', logo
        )
    )


def index_of(mod, kind, code):
    """Return the source of the index of a module in a set and a language.

    The English one when it has none in that language; None when the website does not have it.
    """
    folder = os.path.join(BuildDocs.root_of(mod), 'Docs' if kind == 'guide' else 'DevDocs')
    for name in ([BuildDocs.in_lang('index.htm', code)] if kind == 'guide' else []) + ['index.htm']:
        src = os.path.join(folder, name)
        if norm(src) in SITE['have']:
            return src
    return None


def tree(src):
    """Return the pages of a module index by group.

    [(section, labelled, [(group, id, [(name, place, window, program)])])]. A group is an h3 of a
    section (h2), labelled in the column; a section whose rows have no h3 is a group itself.
    program: the place of the program of a window.
    """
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
    """Return the short name of a module: LABELS, the same in both sets, else its index title."""
    if mod in LABELS:
        return LABELS[mod].get(code, LABELS[mod]['en'])
    with open(src, encoding='utf-8') as f:
        h1 = re.search(r'<h1>(.*?)</h1>', f.read(), re.S)
    t = plain(h1.group(1)) if h1 else mod
    return html.escape(re.sub(r'\s*\u2013\s*Developer docs$', '', t))


def mod_link(dst, place, name, cur=False):
    """Return a link of the column to place, named name, marked as the page shown when cur."""
    on = ' on' if cur else ''
    return '<a class="mod{}" href="{}"{}>{}</a>'.format(
        on,
        relative(place, dst),
        ' aria-current="page"' if cur else '',
        name,
    )


def nav_column(dst, code, kind, mod, twin=None):
    """Return the navigation column of the page dst.

    The link to the other set (space_link); in the Developer docs their home, the Read me and the
    conventions; then the section Modules, a sub-section per module, the pages of the module of the
    page under it; What's New and the Licence at its foot.
    """
    out = [
        '<nav id="nav" aria-label="{}">'.format(text(code, 'menu' if kind == 'guide' else 'pages')),
        space_link(dst, code, kind, twin),
    ]
    if kind == 'dev':
        out.append(mod_link(dst, 'dev/index.html', text(code, 'dev'), dst == 'dev/index.html'))
        out.append(mod_link(dst, 'dev/readme.html', DEV['readme'], dst == 'dev/readme.html'))
        conv = [(t, d) for s_, d, t in MARKDOWN if d.startswith('dev/conventions')]
        here = any(d == dst for _, d in conv)
        out.append(
            '<details class="top"{}><summary>{}</summary><ul>'.format(
                ' open' if here else '', text(code, 'conventions')
            )
        )
        for t, d in conv:
            name = (
                'Core'
                if d == 'dev/conventions.html'
                else html.escape(re.sub(r' Conventions$', '', t))
            )
            out.append(
                '<li{}><a href="{}"{}>{}</a></li>'.format(
                    ' class="on"' if d == dst else '',
                    relative(d, dst),
                    ' aria-current="page"' if d == dst else '',
                    name,
                )
            )
        out.append('</ul></details>')
    for m in SITE['mods']:
        src = index_of(m, kind, code)
        if not src:
            continue
        # (two levels: AggioCad, then the heading Modules and its modules)
        if m.upper() != BuildDocs.HOST.upper() and '<p class="sec mods">' not in ''.join(out):
            out.append('<p class="sec mods">{}</p>'.format(text(code, 'modules')))
        place = site_of(src)
        link = mod_link(dst, place, label(m, kind, code, src), place == dst)
        out.append(
            link
            if m.upper() == BuildDocs.HOST.upper()
            else link.replace('class="mod', 'class="mod sub', 1)
        )
        if m != mod:
            continue
        out.append('<div class="modtree">')
        for sec, labelled, groups in tree(src):
            if labelled and sec:
                name = text(code, 'basics') if plain(sec) == 'AggioCad' else short(sec)
                out.append(f'<p class="sec">{name}</p>')
            for g, _, items in groups:
                here = any(p == dst for _, p, *_ in items)
                out.append(
                    '<details{}><summary>{}</summary><ul>'.format(' open' if here else '', short(g))
                )
                for n, p, w, _ in items:
                    cls = ' '.join((['window'] if w else []) + (['on'] if p == dst else []))
                    out.append(
                        '<li{}><a href="{}"{}>{}</a></li>'.format(
                            f' class="{cls}"' if cls else '',
                            relative(p, dst),
                            ' aria-current="page"' if p == dst else '',
                            n,
                        )
                    )
                out.append('</ul></details>')
        out.append('</div>')
    out.append(news_link(dst, code, kind))
    out.append(mod_link(dst, licence_of(code), text(code, 'licence'), dst == licence_of(code)))
    out.append('</nav>')
    return '\n'.join('    ' + x for x in out)


def licence_of(code):
    """Return the Licence page in the language code (in English when it has no copy)."""
    lic = BuildDocs.in_lang(LICENCE, code)
    return (
        lic
        if norm(os.path.join(BuildDocs.root_of(lic.split('/')[0]), 'Docs', *lic.split('/')[1:]))
        in SITE['have']
        else LICENCE
    )


def crumbs(dst, code, kind, mod):
    """Return the path of the page dst above its title.

    Its module, its group, the program of a window (none on a home).
    """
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
        for _sec, _labelled, groups in tree(src):
            for g, gid, items in groups:
                for _n, p, _w, prog in items:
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
    return (
        '<p class="crumbs">'
        + '<span>/</span>'.join(f'<a href="{relative(p, dst)}">{n}</a>' for p, n in parts)
        + '</p>\n'
    )


def footer(code, dst, year='2026'):
    """Return the footer of the website in the language code, its link to the Licence."""
    return text(code, 'footer').format(year=year, licence=relative(licence_of(code), dst))


def header_home(dst, code, kind):
    """Return the logo of the header (a link to the home of the set) and the menu link."""
    home = home_file(code) if kind == 'guide' else 'dev/index.html'
    return (
        '<a id="home" href="{}" title="{}">{}AggioCad <span>Docs</span></a>\n'
        '        <a class="menu" href="#nav">{}</a>'
    ).format(
        relative(home, dst),
        text(code, 'home'),
        mark(dst),
        text(code, 'menu' if kind == 'guide' else 'pages'),
    )


def frame(text_, dst, code, kind, mod, twin=None):
    """Return a page of the docs in the frame of the website.

    The logo in its header, the path above its title, the column after it, the footer of the site;
    the link back to the index dropped.
    """
    text_ = text_.replace(HEADER, header_home(dst, code, kind), 1)
    if 'fonts.googleapis.com' not in text_:
        text_ = text_.replace('<link rel="stylesheet"', FONTS + '<link rel="stylesheet"', 1)
    text_ = re.sub(r'[ \t]*<p><a href="[^"]*">&larr;[^<]*</a></p>[ \t]*\r?\n', '', text_)
    if mod and kind and site_of(index_of(mod, kind, code) or '') == dst:
        # the headings of a module index get the ids the path of its pages links to
        text_ = re.sub(
            r'<h([23])>(.*?)</h\1>',
            lambda m: f'<h{m.group(1)} id="{slug(m.group(2))}">{m.group(2)}</h{m.group(1)}>',
            text_,
        )
    c = crumbs(dst, code, kind, mod)
    if c:
        text_ = re.sub(r'(<div id="content"[^>]*>\s*)', lambda m: m.group(1) + c, text_, count=1)

    def foot(m):
        if 'Samuel Martineau' not in m.group(1):
            return m.group(0)
        year = re.search(r'&copy; (\d{4})', m.group(1))
        return '<div id="footer">\n        <p>{}</p>\n    </div>'.format(
            footer(code, dst, year.group(1) if year else '2026')
        )

    text_ = re.sub(r'<div id="footer">(.*?)</div>', foot, text_, count=1, flags=re.S)
    i = text_.rfind('<div id="footer">')
    nav = nav_column(dst, code, kind, mod, twin)
    if i < 0:
        i = text_.rfind('</body>')
        return text_[:i] + nav + '\n' + text_[i:]
    j = text_.rfind('\n', 0, i) + 1
    return text_[:j] + nav + '\n\n' + text_[j:]


def true_size(path):
    """Return (width, height) of a picture in CSS pixels, or None when it cannot be read.

    A PNG at 96 dpi per pixel of its pHYs (192 dpi: half its pixels), a GIF at its pixels.
    """
    try:
        with open(path, 'rb') as f:
            data = f.read()
    except OSError:
        return None
    if data[:8] == b'\x89PNG\r\n\x1a\n':
        w, h = struct.unpack('>II', data[16:24])
        i = data.find(b'pHYs', 0, 4096)
        if i > 0:
            x, _, unit = struct.unpack('>IIB', data[i + 4 : i + 13])
            dpi = round(x * 0.0254) if unit == 1 else 96
            if dpi > 96:
                w, h = round(w * 96 / dpi), round(h * 96 / dpi)
        return w, h
    if data[:4] == b'GIF8':
        return struct.unpack('<HH', data[6:10])
    return None


def show_pictures(text_, src):
    """Return the page with the pictures it names, shown when their file is beside it."""
    title = re.search(r'<h1>(.*?)</h1>', text_, re.S)
    title = BuildDocs.text_of(title.group(1)) if title else ''

    def sub(m):
        name = m.group(1)
        if not os.path.exists(os.path.join(os.path.dirname(src), *name.split('/'))):
            return m.group(0)
        what = 'sample use' if name.lower().endswith('.gif') else 'window'
        size = true_size(os.path.join(os.path.dirname(src), *name.split('/')))
        wh = ' width="{}" height="{}"'.format(*size) if size else ''
        alt = html.escape(f'{title}: {what}')
        img = f'<img src="{html.escape(name)}"{wh} alt="{alt}">'
        # a window drawn in the light theme too (<Page>-window-light.png, by Shots): that one in
        # light mode, the one of AggioCad Dark in dark mode (docs.css)
        light = re.sub(r'(\.png)$', r'-light\1', name, flags=re.I)
        lpath = os.path.join(os.path.dirname(src), *light.split('/'))
        if light != name and os.path.exists(lpath):
            lsize = true_size(lpath)
            lwh = ' width="{}" height="{}"'.format(*lsize) if lsize else ''
            img = (
                f'<img class="light" src="{html.escape(light)}"{lwh} alt="{alt}" loading="lazy">'
                + img.replace('<img ', '<img class="dark" ', 1).replace('>', ' loading="lazy">', 1)
            )
        return f'<figure class="shot">{img}</figure>'

    return BuildDocs.PICTURE.sub(sub, text_)


def page(text_, src, dst, kind, twin, missing):
    """Return a page of the docs made for the website."""
    code = BuildDocs.lang_of(src)[0]
    text_ = fix_links(text_, src, dst, missing)
    if kind == 'guide':
        text_ = show_pictures(text_, src)
    if 'name="viewport"' not in text_:
        text_ = text_.replace(
            '<meta charset="utf-8">', '<meta charset="utf-8">\n    ' + VIEWPORT, 1
        )
    return frame(text_, dst, code, kind, BuildDocs.kind_of(src)[0], twin)


def template(dst, code, kind, title, body, twin=None, langs=True, mod=None, home=False):
    """Return a page of the website made here (the homes, the Markdown files).

    It is in the frame of the others; mod is the module whose column it shows.
    """
    nav = ''
    if langs:
        if kind == 'guide':
            nav = (
                '\n        <nav class="lang" aria-label="Language">'
                + ''.join(
                    f'<span class="on" title="{name}">{label_}</span>'
                    if c == code
                    else (
                        f'<a href="{home_file(c)}" hreflang="{c}" lang="{c}" '
                        f'title="{name}">{label_}</a>'
                    )
                    for c, _, label_, name, _ in BuildDocs.LANGS
                )
                + '</nav>'
            )
        else:
            nav = (
                '\n        <nav class="lang" aria-label="Language">'
                + ''.join(
                    f'<span class="on" title="{name}">{label_}</span>'
                    if c == 'en'
                    else (
                        '<span class="off" title="The developer docs are in English only">'
                        f'{label_}</span>'
                    )
                    for c, _, label_, name, _ in BuildDocs.LANGS
                )
                + '</nav>'
            )
    page_ = (
        '<!DOCTYPE html>\n<html lang="{}">\n<head>\n    <meta charset="utf-8">\n    {}\n'
        '    <title>{}</title>\n    <link rel="stylesheet" href="{}">\n</head>\n<body{}>\n'
        '    <div id="header">\n        {}{}\n    </div>\n'
        '    <div id="content"{}>\n{}\n    </div>\n'
        '    <div id="footer">\n        <p>{}</p>\n    </div>\n</body>\n</html>\n'.format(
            code,
            VIEWPORT,
            html.escape(title),
            relative('docs.css', dst),
            ' class="home"' if home else '',
            HEADER,
            nav,
            ' class="md"' if kind == 'dev' and not home else '',
            body,
            footer(code, dst),
        )
    )
    return frame(page_, dst, code, kind, mod, twin)


def module_indexes(pages, code):
    """Return {module: (path, title, sentence)} of the module indexes of DocsPages.txt.

    In the language code, the English one for a module without an index in that language.
    """
    suf = next(s for c, s, *_ in BuildDocs.LANGS if c == code)
    idx = {}
    for path, t, s in pages:
        mod, _, rest = path.partition('/')
        if rest == 'index.htm':
            idx.setdefault(mod, (path, t, s))
        elif suf and rest == f'index{suf}.htm':
            idx[mod] = (path, t, s)
    return idx


ROW = re.compile(r'<tr[^>]*><td><a href="([^"#:]+\.htm)[^"]*">(.*?)</a></td>(.*?)</tr>', re.S)
HEADING = re.compile(r'<h([23])>(.*?)</h\1>', re.S)
FIXW = re.compile(r'<span class="fixw[^"]*">(.*?)</span>', re.S)


def plain(fragment):
    """Return the text of an html fragment, its entities decoded."""
    return html.unescape(BuildDocs.text_of(fragment))


def command_names(fragments):
    """Return the commands and aliases named in fixw in the html fragments, each once.

    Never a pattern such as Pst-*, a path or a file.
    """
    names = []
    for frag in fragments:
        for n in FIXW.findall(frag):
            n = plain(n)
            if re.fullmatch(r'[\w-]+', n) and n.upper() not in (x.upper() for x in names):
                names.append(n)
    return names


def tools(pages, code):
    """Return the tools of every module for the search box of the home in the language code.

    [title, link, module, group, commands, description, words], read from the rows of the module
    indexes (the group: their h3, else their h2) and from each page: its h1, its commands and
    aliases (the syntax of its index row, its rows Command and Default aliases, its table of
    command names and aliases, whose names go in words), and its description (the paragraphs of
    its first h2; the first paragraph after its h1 when it has no h2).
    """
    out, seen = [], set()
    listed = {p for p, *_ in pages}
    for mod, (path, mtitle, _) in sorted(
        module_indexes(pages, code).items(), key=lambda i: order(i[0])
    ):
        src = os.path.join(BuildDocs.root_of(mod), 'Docs', *path.split('/')[1:])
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
            with open(
                os.path.join(BuildDocs.root_of(mod), 'Docs', *m.group(1).split('/')),
                encoding='utf-8',
            ) as f:
                text_ = f.read()
            h1 = re.search(r'<h1>(.*?)</h1>', text_, re.S)
            title = plain(h1.group(1)) if h1 else plain(m.group(2))
            labels = '|'.join(re.escape(name) for name in BuildDocs.command_labels())
            syntax = ' '.join(re.findall(rf'<td>(?:{labels})</td>\s*<td>(.*?)</td>', text_, re.S))
            block = re.search(r'<!-- dyl:aliases -->(.*?)<!-- /dyl:aliases -->', text_, re.S)
            rows = (
                re.findall(
                    r'<tr><td>(.*?)</td><td>(.*?)</td><td>(.*?)</td></tr>', block.group(1), re.S
                )
                if block
                else []
            )
            names = command_names([m.group(3), syntax] + [r[0] + r[1] for r in rows])
            h2 = re.search(r'<h2[^>]*>.*?</h2>(.*?)(?=<h2|$)', text_, re.S)
            paras = [plain(x) for x in re.findall(r'<p>(.*?)</p>', h2.group(1) if h2 else '', re.S)]
            if not paras:
                first = re.search(r'<p>(.*?)</p>', text_[h1.end() :] if h1 else text_, re.S)
                paras = [plain(first.group(1))] if first else []
            words = ' '.join(
                dict.fromkeys(plain(r[2]) for r in rows if plain(r[2]).upper() != title.upper())
            )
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
      var t = h[1], tr = document.createElement('tr'), td = cell(tr);
      var a = document.createElement('a');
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
    var el = document.activeElement;
    if (e.key === '/' && el !== q && !/INPUT|TEXTAREA/.test(el.tagName)) {
      e.preventDefault(); q.focus();
    }
  });
  try { q.value = new URLSearchParams(location.search).get('q') || ''; } catch (e) {}
  box.hidden = false;
  show();
})();"""


def search_box(data, code, label=None):
    """Return (box, script): the search box of the home and its script.

    The tools are JSON in the page, filtered as the user types (every word in the name, the
    commands, the module, the group or the description, accents and case ignored), the module
    table hidden while it shows results. Without JavaScript the box stays hidden and the home is
    the module table alone. The script goes after the module table, which it hides. data: the
    tools (tools()), label: the label of the box (Search the tools).
    """
    data = json.dumps(data, ensure_ascii=False, separators=(',', ':')).replace('</', '<\\/')
    found = html.escape(json.dumps(text(code, 'found'), ensure_ascii=False), quote=True)
    return (
        '<div class="search" id="search" data-found="{}" hidden>\n'
        '<label for="q">{}</label>\n'
        '<input type="search" id="q" placeholder="{}" autocomplete="off" spellcheck="false" '
        'aria-describedby="found">\n'
        '<p class="found" id="found" aria-live="polite"></p>\n</div>\n'
        '<div class="programs commands wide" id="results" hidden>\n'
        '<table>\n<thead><tr><th>{}</th><th>{}</th></tr></thead>\n'
        '<tbody></tbody>\n</table>\n</div>\n'.format(
            found,
            label or text(code, 'search'),
            html.escape(text(code, 'hint')),
            text(code, 'tool'),
            text(code, 'desc'),
        ),
        f'\n<script type="application/json" id="tools">{data}</script>\n'
        f'<script>\n{SEARCH_JS}\n</script>',
    )


def banner(code, dst=None):
    """Return the banner of the User Guide home in the language code.

    English for a language it does not have, its dark version in the dark mode of the browser:
    copies of the AggioCad banner of the brand kit (Aggio-Labs/.github, assets/brand/produits),
    shown 760 px wide at most.
    """
    ext = '.fr' if code == 'fr' else ''
    with open(
        os.path.join(REPO, 'Contents', 'Resources', 'Icons', f'aggiocad-banner{ext}.svg'),
        encoding='utf-8',
    ) as f:
        w, h = (
            float(v) for v in re.search(r'width="([\d.]+)" height="([\d.]+)"', f.read()).groups()
        )
    img = relative('images/aggiocad-banner', dst or home_file(code))
    return (
        '<div class="hero"><h1><picture>'
        f'<source media="(prefers-color-scheme: dark)" srcset="{img}-dark{ext}.svg">'
        f'<img src="{img}{ext}.svg" width="760" height="{round(760 * h / w)}" alt="AggioCad">'
        '</picture></h1></div>\n'
    )


def guide_home(pages, code):
    """Return the User Guide home in the language code, kept simple.

    The banner, the search box of the tools, the Download and All the tools buttons, and AggioCad
    then its modules (order), each one its index in that language when it has one. The Developer
    home is built the same way.
    """
    dst = home_file(code)
    idx = module_indexes(pages, code)
    mods = sorted(idx, key=order)
    cards = {
        m: '<a href="{}"><strong>{}</strong><span>{}</span></a>\n'.format(
            html.escape(idx[m][0]),
            LABELS[m].get(code, LABELS[m]['en']) if m in LABELS else idx[m][1] or m,
            idx[m][2],
        )
        for m in mods
    }
    first = idx[mods[0]][0] if mods else dst
    body = home_body(
        code,
        dst,
        tools(pages, code),
        text(code, 'search'),
        [(RELEASES, text(code, 'download')), (first, text(code, 'all'))],
        cards,
        text(code, 'needs'),
    )
    return template(dst, code, 'guide', 'AggioCad Docs', body, mod=BuildDocs.HOST, home=True)


def home_body(code, dst, found, label, buttons, cards, needs=None):
    """Return the content of a home.

    The banner, the buttons [(link, text)], the first one primary, what it needs in a short line
    (the version of AutoCAD, said only on the User Guide home), the search box (found: the tools it
    searches, label: its label) and the cards ({module: card}) on two levels, AggioCad then its
    modules, which its results replace.
    """
    box, script = search_box(found, code, label)
    host = cards.pop(BuildDocs.HOST, '')
    cards = ''.join(cards.values())
    if host:
        cards = '{}</div>\n<h2>{}</h2>\n<div class="modcards">\n{}'.format(
            host,
            text(code, 'modules'),
            cards,
        )
    links = ''.join(
        '<a{} href="{}">{}</a>'.format(' class="primary"' if i == 0 else '', html.escape(h), t)
        for i, (h, t) in enumerate(buttons)
    )
    return (
        banner(code, dst)
        + f'<p class="cta">{links}</p>\n'
        + (f'<p class="needs">{needs}</p>\n' if needs else '')
        + box
        + '<div id="modules">\n<h2>{}</h2>\n<div class="modcards">\n{}</div>\n</div>{}'.format(
            'AggioCad' if host else text(code, 'modules'), cards, script
        )
    )


def dev_home(pages):
    """Return the Developer home, built as the User Guide home.

    The banner, the search box of the developer docs of the tools (those that have a dev page),
    the Source on GitHub and Read me buttons, and the modules (their developer index).
    """
    dst = 'dev/index.html'
    found = []
    for t in tools(pages, 'en'):
        mod, _, rest = t[1].partition('/')
        if norm(os.path.join(BuildDocs.root_of(mod), 'DevDocs', *rest.split('/'))) in SITE['have']:
            found.append([t[0], relative('dev/' + t[1], dst)] + t[2:])
    cards = {}
    for m in SITE['mods']:
        src = index_of(m, 'dev', 'en')
        if not src:
            continue
        with open(src, encoding='utf-8') as f:
            first = re.search(r'</h1>\s*<p>(.*?)</p>', f.read(), re.S)
        sentence = re.split(r'(?<=[.:])\s', plain(first.group(1)))[0].rstrip(':') if first else ''
        cards[m] = '<a href="{}"><strong>{}</strong><span>{}</span></a>\n'.format(
            relative(site_of(src), dst),
            label(m, 'dev', 'en', src),
            html.escape(sentence),
        )
    body = home_body(
        'en',
        dst,
        found,
        DEV['search'],
        [(SOURCE, DEV['source']), (relative('dev/readme.html', dst), DEV['readme'])],
        cards,
    )
    return template(
        dst, 'en', 'dev', 'AggioCad for Developers', body, mod=BuildDocs.HOST, home=True
    )


def dev_news():
    """Return What's New of the Developer docs, from CHANGELOG.dev.md.

    Kept by each pull request when it is merged: its versions, each pull request (its number
    linked to GitHub) and its lines; the version of a release linked to its page; the explanation
    above the first version left out.
    """
    with open(os.path.join(REPO, 'Installer', 'Docs', 'CHANGELOG.dev.md'), encoding='utf-8') as f:
        md = f.read()
    md = md[md.find('\n## ') + 1 :] if '\n## ' in md else md
    body = markdown.markdown(md, extensions=['sane_lists'])
    # A version: its number linked to its release, its date apart (smaller):
    body = re.sub(
        r'<h2>(\d+(?:\.\d+)+)(?:\s*-\s*)?(.*?)</h2>',
        lambda m: (
            '<h2><a href="https://github.com/Aggio-Labs/AggioCad/'
            'releases/tag/v{}">{}</a>{}</h2>'.format(
                m.group(1),
                m.group(1),
                f' <span class="date">{m.group(2)}</span>' if m.group(2) else '',
            )
        ),
        body,
    )
    body = re.sub(
        r'<h3>#(\d+) ',
        lambda m: f'<h3><a class="num" href="{SOURCE}/pull/{m.group(1)}">#{m.group(1)}</a> ',
        body,
    )
    body = (
        "<h1>What's New for Developers</h1>\n"
        '<p>Every change merged, newest first: each pull request and what it changed. '
        f'What the users see of them is in the <a href="{relative(NEWS, DEV_NEWS)}">'
        "What's New</a> of the User Guide.</p>\n"
        f'<div class="devnews">\n{body}\n</div>'
    )
    return template(DEV_NEWS, 'en', 'dev', "What's New for Developers", body, twin=NEWS)


def render_md(src, dst, title, missing):
    """Return a Markdown file of the repository as a page of the Developer docs."""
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
        body = f'<h1>{html.escape(title)}</h1>\n{body}'
    return template(dst, 'en', 'dev', title, body)


README = """# AggioCad Docs

The documentation of [AggioCad](https://github.com/Aggio-Labs/AggioCad),
published at <{url}>:
the **User Guide** (what each tool does and how to use it) and the **Developer
docs** (`dev/`: how the code works).

This repository is **generated**: every push to the main branch of the source,
[AggioCad.bundle](https://github.com/Aggio-Labs/AggioCad.bundle), rebuilds it
(`Installer/Docs/BuildSite.py`, `.github/workflows/docs.yml`). Do not edit it
here: a change made here is overwritten by the next publication. A page the docs
no longer have is kept, for the versions of AggioCad installed that still open
it.

The pages of the LeeMac sample module are copies of the help pages of Lee Mac's
programs, delivered for consistency purposes only: the programs and their
descriptions are the work of Lee Mac (<https://www.lee-mac.com>), who keeps all
the credit for them, and each page links to its original.
"""
AGENTS = """# AggioCad Docs

Instructions for any AI model or coding agent working in this repository (Claude
Code, Codex, Cursor, Copilot, Gemini...). There is no `CLAUDE.md`: Claude Code
reads this file too.

This repository is the docs website of AggioCad
(<{url}>), and it is **generated**:
`Installer/Docs/BuildSite.py` of
[AggioCad.bundle](https://github.com/Aggio-Labs/AggioCad.bundle) writes every
file of it, this one too, and `.github/workflows/docs.yml` pushes it here. Never
edit, add or remove a file here: the next publication overwrites the change.
Make it in AggioCad.bundle instead (the `Docs` and `DevDocs` folders of the host
and of each module, or `BuildSite.py`), following its `AGENTS.md`, its
conventions (`Conventions/README.md`) and those of Aggio Labs
(<https://github.com/Aggio-Labs/.github/tree/main/conventions>).
"""
# The line that ends the part of Aggio Labs of .editorconfig and .gitattributes
# (conventions/Files.md of Aggio-Labs/.github); the website takes that part of the copies of this
# repository, then:
SHARED_END = '# --- This repository ---'
SHARED_OWN = """
# Every file of this repository is written by Installer/Docs/BuildSite.py of
# AggioCad.bundle, this one too: it has no settings of its own.
"""


def shared(name):
    """Return the part of Aggio Labs of the file name of this repository, then SHARED_OWN."""
    with open(os.path.join(REPO, name), encoding='utf-8') as f:
        lines = f.read().split('\n')
    return '\n'.join(lines[: lines.index(SHARED_END) + 1]) + '\n' + SHARED_OWN


def inside(path, folder):
    """Tell if path is folder or a folder under it (False on another drive)."""
    try:
        return os.path.commonpath([norm(path), norm(folder)]) == norm(folder)
    except ValueError:
        return False


def write(out, dst, content):
    """Write content to the place dst of the website in the folder out (UTF-8, LF)."""
    d = os.path.join(out, *dst.split('/'))
    os.makedirs(os.path.dirname(d), exist_ok=True)
    with open(d, 'w', encoding='utf-8', newline='\n') as f:
        f.write(content)


def main():
    """Build the docs website in the folder given on the command line."""
    parser = argparse.ArgumentParser(
        description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter
    )
    parser.add_argument('folder', help='the folder of the website, outside the repository')
    args = parser.parse_args()
    if markdown is None:
        sys.exit('The markdown package is needed: pip install markdown')
    out = os.path.abspath(args.folder)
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
            src_dir = os.path.join(BuildDocs.root_of(mod), folder)
            for root, _, names in os.walk(src_dir):
                for name in names:
                    s = os.path.join(root, name)
                    if norm(s) in known:
                        files.append((s, kind))
    have = {norm(s) for s, _ in files}
    SITE['have'] = have
    SITE['mods'] = sorted(mods, key=order)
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
            idx = os.path.join(
                BuildDocs.root_of(mod), 'DevDocs' if kind == 'guide' else 'Docs', 'index.htm'
            )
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
    write(out, 'AGENTS.md', AGENTS.format(url=URL))
    for name in ('.editorconfig', '.gitattributes'):
        write(out, name, shared(name))
    # No CLAUDE.md, so Claude Code reads AGENTS.md (the one written before 2026-12-13 removed):
    if os.path.exists(os.path.join(out, 'CLAUDE.md')):
        os.remove(os.path.join(out, 'CLAUDE.md'))
    open(os.path.join(out, '.nojekyll'), 'w').close()
    for dst, file in missing:
        print(f'Not on the website: {dst} links to {file}')
    print(
        f'Docs website built in {out}: {count["guide"]} guide pages, {count["dev"]} dev pages '
        'written, the pages already there kept.'
    )


def read_pages():
    """Return the pages of DocsPages.txt: [(path, title, sentence)], the last two for an index."""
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
