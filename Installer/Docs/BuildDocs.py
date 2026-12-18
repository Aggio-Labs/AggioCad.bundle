# BuildDocs.py - the languages of the DynALisp docs
# Copyright (C) 2026  Samuel Martineau, GNU General Public License v3
#
#   python Installer\Docs\BuildDocs.py [--missing] [--check]
#
r"""Write the language switch, the links and the written blocks of the docs pages.

The docs are two sets: the User Guide (Contents\Modules\<Module>\Docs\**\*.htm), what each
tool does and how to use it, opened by the Open Docs buttons, and the Developer docs
(Contents\Modules\<Module>\DevDocs\**\*.htm, the same group folders and page names), how the
code works. A guide page is in English, Page.htm, and may have a copy in another language
beside it, Page.fr.htm (LANGS below); a dev page is in English only. Run this script after
adding, translating, moving or deleting a page. In every page of both sets it:
  - writes the language switch at the top right of the header (EN | FR): a link to the page
    in each language, greyed out for a language the page has no copy in yet
  - sets <html lang> to the language of the page
  - points the links of a page to the pages of its own language: Agl-LayerKeys.fr.htm from
    a French page once it exists, Agl-LayerKeys.htm while it does not
then reports the links that lead nowhere (a missing page or anchor), the LeeMac pages without
their credit to Lee Mac (LEEMAC_NOTE), the number of guide pages of each language, with a dev
page and with their pictures (--missing lists the others). A guide page names its pictures
in placeholders, <!-- picture: images/<Page>-window.png --> (the window) and
<!-- picture: images/<Page>-use.gif --> (a sample use), shown by BuildSite.py once the file
is in the images folder beside the page.

It also writes Contents\Resources\DocsPages.txt, the pages of the User Guide on the docs website
(https://aggio-labs.github.io/AggioCad.docs/, built by BuildSite.py and published by
.github/workflows/docs.yml): <Module>/<path> of each page, a module index followed by its
title and the first sentence of its first paragraph (tabs between them). The setup ships
that list, not the Docs folders: DynALisp opens a page on the website when the list has it
(Agl:DocsTarget of AggioCad.mnl), in the language of DynALisp (Language in Agl-Settings,
Agl:Lang), English when the page has no copy in it. The list holds only the pages git knows
(committed, or new and not ignored): never those of MyTools, ignored, which open from the
computer.

The windows of a program (the rows <tr class="window"> of the index of its module, under the
program or naming it in "Window of ...") are shown on the page of the program too, written
here between <!-- dyl:windows --> and <!-- /dyl:windows --> under "Its Windows": for each
window, its title, the first paragraph of its page, its pictures (not the GIF) and the section
of its window (the heading "<Name> Window", "The Window", "Fenêtre <Name>", "La fenêtre"),
then a link to its page. The block is placed once after the section of the window of the
program (else before its aliases), then kept where it is; the row Windows of the program
table links to each window.

The commands of a program are the first rows of its program table, written here from the
Startup Suite and the aliases of DynALisp (StartupSuite.csv, Aliases.csv, the defaults, never
the copies of the user): Command, its main command then its child commands as their Lisp file
spells them (the main one and "and N others" past three), and Default aliases, the short names
of all of them, outlined apart from the commands (six and "and N others" past eight, "None" when
it has none), each "see the commands" leading to its table of command names and aliases
(#aliases) when it has one. A page
whose Lisp file the Startup Suite does not index (a window, the core) keeps the rows written
by hand.

The page of the What's New window (Docs\Core\Agl-WhatsNew.htm and its French copy) lists every
version released, written here between <!-- dyl:releases --> and <!-- /dyl:releases --> from
What's New (CHANGELOG.md, CHANGELOG.fr.md for the French page, a version it lacks in English),
newest first, never Next: a heading per version, its changes by kind (New features, Changes,
Bug fixes), each its title, its text and its picture, the path of the picture made relative to
the page. The window shows one version; its All releases button opens that page.

--notes <version> <file> writes only the notes of the GitHub release of that version (Build.ps1
runs it): its section of CHANGELOG.md, a heading per kind (New features, Changes, Bug fixes)
and one bullet per change, its title in bold before its text, never the kind repeated on each
change; its picture under it from the docs website, at its true size (600 px wide at most).
It follows markdownlint (.markdownlint.jsonc) but for three rules it turns off in its first
line, which GitHub does not show: a release shows each line end as a line break, so a bullet
stays on one line (MD013); a picture needs its width, an <img> (MD033); the release has its
title apart, so the notes start with the heading of a kind (MD041).

A page is written only when it changed, its line endings kept. --check writes nothing: it
fails (exit code 1) when a page or DocsPages.txt is not up to date, or a LeeMac page has no
credit to Lee Mac (the docs workflow and Build.ps1 run it).
"""

import argparse
import glob
import html
import os
import re
import subprocess
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(os.path.dirname(HERE))
MODULES = os.path.join(REPO, 'Contents', 'Modules')
# The AggioCad host keeps its pages as a module does, in Contents\Resources\Docs and DevDocs:
# AggioCad/<path> on the website, before its modules (Conventions\Modules.md).
HOST = 'AggioCad'
RESOURCES = os.path.join(REPO, 'Contents', 'Resources')


def root_of(mod):
    r"""Return the folder of the module mod: Contents\Resources for the host (AggioCad)."""
    return RESOURCES if mod.lower() == HOST.lower() else os.path.join(MODULES, mod)


def roots():
    r"""Return [(module, folder)]: the host first, then each folder of Contents\Modules."""
    return [(HOST, RESOURCES)] + [
        (m, os.path.join(MODULES, m))
        for m in sorted(os.listdir(MODULES))
        if os.path.isdir(os.path.join(MODULES, m))
    ]


def split_path(path):
    """Return (module, [folder, ...]) of a path in the folder of a module (Docs, DevDocs)."""
    rel = os.path.relpath(path, RESOURCES)
    if not rel.startswith(os.pardir):
        return HOST, rel.split(os.sep)
    mod, *rest = os.path.relpath(path, MODULES).split(os.sep)
    return mod, rest


def shown(path):
    """Return the path of a page as the reports show it: <Module>/<path in its folder>."""
    mod, rest = split_path(path)
    return os.path.join(mod, *rest)


PAGES = os.path.join(REPO, 'Contents', 'Resources', 'DocsPages.txt')
# Every page of the LeeMac sample module credits Lee Mac in a note that begins with:
LEEMAC_NOTE = '<p class="note">This page is delivered for consistency purposes only'
# The pictures named by a guide page (BuildSite.py shows the ones found):
PICTURE = re.compile(r'<!--\s*picture:\s*(\S+)\s*-->')

# (code, suffix of its pages, label, its name, "not translated" in that language):
LANGS = [
    ('en', '', 'EN', 'English', 'Not translated yet'),
    ('fr', '.fr', 'FR', 'Français', 'Pas encore traduite'),
]
HEADER = '<p>AggioCad <span>Docs</span></p>'
NAV = re.compile(r'[ \t]*<nav class="lang"[^>]*>.*?</nav>\r?\n', re.S)
LINK = re.compile(r'(href=")([^"#:?]+\.htm)((?:#[^"]*)?")')
# The windows of a program shown on its page (see above):
WINDOWS = re.compile(r'[ \t]*<!-- dyl:windows -->.*?<!-- /dyl:windows -->[ \t]*\r?\n', re.S)
WINDOW_H2 = re.compile(r'<h2[^>]*>(?:[^<]+ Window|(?:La )?[Ff]en\u00eatre[^<]*)</h2>')
WINDOW_TEXTS = {'en': ('Its Windows', 'Windows'), 'fr': ('Ses fen\u00eatres', 'Fen\u00eatres')}
_windows = None
# The rows of the commands of a program table (see above), and the label they replace:
SUITE = os.path.join(REPO, 'Contents', 'Resources', 'StartupSuite.csv')
ALIASES = os.path.join(REPO, 'Contents', 'Resources', 'Aliases.csv')
COMMAND_TEXTS = {
    'en': {
        'cmd': ('Command', 'Commands'),
        'alias': ('Default alias', 'Default aliases'),
        'none': 'None',
        'others': 'and {n} others',
        'see': 'see the <a href="#aliases">commands</a>',
    },
    'fr': {
        'cmd': ('Commande', 'Commandes'),
        'alias': ('Alias par d\u00e9faut', 'Alias par d\u00e9faut'),
        'none': 'Aucun',
        'others': 'et {n} autres',
        'see': 'voir les <a href="#aliases">commandes</a>',
    },
}
OLD_SYNTAX = ('Function Syntax', 'Syntaxe')
_suite = None


def lang_of(path):
    """Return (code, base) of a page: its language and its English path."""
    for code, suf, *_ in LANGS[1:]:
        if path.lower().endswith(suf + '.htm'):
            return code, path[: -len(suf + '.htm')] + '.htm'
    return 'en', path


def in_lang(base, code):
    """Return the path of the copy of the English page base in the language code."""
    suf = next(s for c, s, *_ in LANGS if c == code)
    return base[:-4] + suf + '.htm'


def nav(path, eol, indent):
    """Return the language switch of the page (EN | FR), a line of its header."""
    code, base = lang_of(path)
    off = next(t for c, _, _, _, t in LANGS if c == code)
    if os.sep + 'DevDocs' + os.sep in path:
        off = 'The developer docs are in English only'
    out = []
    for c, _, label, name, _ in LANGS:
        target = in_lang(base, c)
        if c == code:
            out.append(f'<span class="on" title="{name}">{label}</span>')
        elif os.path.exists(target):
            out.append(
                f'<a href="{os.path.basename(target)}" hreflang="{c}" lang="{c}" '
                f'title="{name}">{label}</a>'
            )
        else:
            out.append(f'<span class="off" title="{off}">{label}</span>')
    return indent + '<nav class="lang" aria-label="Language">' + ''.join(out) + '</nav>' + eol


def fix_links(text, path):
    """Return the page with its links pointed to the pages of its language, if any."""
    code, _ = lang_of(path)
    here = os.path.dirname(path)

    def sub(m):
        href = m.group(2)
        target = os.path.normpath(os.path.join(here, href))
        tcode, tbase = lang_of(target)
        want = in_lang(tbase, code)
        if not os.path.exists(want):
            want = tbase
        if os.path.normcase(want) == os.path.normcase(target):
            return m.group(0)
        new = os.path.relpath(want, here).replace(os.sep, '/')
        return m.group(1) + new + m.group(3)

    return LINK.sub(sub, text)


def windows_of():
    """Return {English path of a program page: [English paths of its windows]}.

    From the index of each module: a row <tr class="window"> belongs to the program above it and to
    the programs its "Window of ..." names.
    """
    global _windows
    if _windows is None:
        _windows = {}
        for idx in [
            os.path.join(r, 'Docs', 'index.htm')
            for _, r in roots()
            if os.path.exists(os.path.join(r, 'Docs', 'index.htm'))
        ]:
            with open(idx, encoding='utf-8') as f:
                text = f.read()
            here = os.path.dirname(idx)
            rows = re.findall(
                r'<tr( class="window")?><td><a href="([^"#]+)">(.*?)</a></td>(.*?)</tr>', text, re.S
            )
            progs = {
                text_of(name): os.path.normpath(os.path.join(here, href))
                for win, href, name, _ in rows
                if not win
            }
            last = None
            for win, href, _name, rest in rows:
                path = os.path.normpath(os.path.join(here, href))
                if not win:
                    last = path
                    continue
                owners = [last] if last else []
                m = re.search(r'Window of (.*)', text_of(rest))
                for n in re.split(r',\s*|\s+and\s+', m.group(1)) if m else []:
                    if n.strip() in progs and progs[n.strip()] not in owners:
                        owners.append(progs[n.strip()])
                for o in owners:
                    _windows.setdefault(o, []).append(path)
    return _windows


def window_block(prog, wins, code, eol):
    """Return the windows of the page prog in its language code (see the top of this file)."""
    here = os.path.dirname(prog)
    its, _ = WINDOW_TEXTS.get(code, WINDOW_TEXTS['en'])
    out = ['<!-- dyl:windows -->', f'<h2 id="windows">{its}</h2>']
    for w in wins:
        src = in_lang(w, code)
        if not os.path.exists(src):
            src = w
        with open(src, encoding='utf-8') as f:
            text = f.read()
        there = os.path.dirname(w)
        body = text.split('<div id="content">', 1)[-1]
        if '<div id="footer">' in body:
            body = body.split('<div id="footer">', 1)[0].rsplit('</div>', 1)[0]
        h1 = re.search(r'<h1>(.*?)</h1>', body, re.S)
        name = h1.group(1).strip() if h1 else os.path.basename(w)[:-4]
        body = body[h1.end() :] if h1 else body
        body = re.sub(r'<div class="programs">.*?</div>', '', body, count=1, flags=re.S)
        body = RELEASES.sub('', body)  # the versions of What's New stay on its page

        # (w and there bound as they are now: move is called in this turn of the loop only)
        def move(fragment, w=w, there=there):
            """Return the links of a fragment of w pointed from the page prog, without its ids."""

            def sub(link):
                href = link.group(2)
                if href.startswith('#'):
                    return link.group(1) + os.path.basename(w) + href + '"'
                file, _, anchor = href.partition('#')
                if re.match(r'[a-z]+:', file):
                    return link.group(0)
                target = os.path.normpath(os.path.join(there, file))
                if os.path.normcase(lang_of(target)[1]) == os.path.normcase(prog):
                    return link.group(1) + ('#' + anchor if anchor else '#') + '"'
                new = os.path.relpath(target, here).replace(os.sep, '/')
                return link.group(1) + new + ('#' + anchor if anchor else '') + '"'

            fragment = re.sub(r'((?:href|src)=")([^"]*)"', sub, fragment)
            return re.sub(r' id="[^"]*"', '', fragment)

        anchor = 'window-' + re.sub(r'^(agl|dyl)-', '', os.path.basename(w)[:-4].lower())
        out.append(f'<h3 id="{anchor}">{name}</h3>')
        desc = re.search(r'<p>(.*?)</p>', body, re.S)
        if desc:
            out.append(move(desc.group(0)))
        for pic in PICTURE.findall(body):
            if not pic.lower().endswith('.gif'):
                rel = os.path.relpath(os.path.join(there, *pic.split('/')), here).replace(
                    os.sep, '/'
                )
                out.append(f'<!-- picture: {rel} -->')
        m = WINDOW_H2.search(body)
        if m:
            part = re.split(r'<h2[\s>]', body[m.end() :], maxsplit=1)[0]
            part = PICTURE.sub('', part)
            part = re.sub(r'<p>(?:(?!</p>).)*&larr;.*?</p>', '', part, flags=re.S)
            part = re.sub(r'<(/?)h3', r'<\1h4', part)
            part = eol.join(line for line in part.strip().splitlines() if line.strip())
            if part:
                out.append(move(part))
        out.append(
            '<p class="more"><a href="{}">{} &rarr;</a></p>'.format(
                os.path.relpath(w, here).replace(os.sep, '/'), name
            )
        )
    out.append('<!-- /dyl:windows -->')
    return eol.join(out) + eol


def show_windows(text, path, eol):
    """Return the page with the windows of its program (see the top of this file)."""
    code, base = lang_of(path)
    if os.sep + 'Docs' + os.sep not in path:
        return text
    wins = windows_of().get(os.path.normpath(base))
    old = WINDOWS.search(text)
    if not wins:
        return WINDOWS.sub('', text) if old else text
    block = window_block(os.path.normpath(base), wins, code, eol)
    if old:
        text = text[: old.start()] + block + text[old.end() :]
    else:
        m = WINDOW_H2.search(text)
        nxt = re.compile(r'<h2[\s>]').search(text, m.end()) if m else None
        at = nxt.start() if nxt else text.find('<!-- dyl:aliases -->')
        if at < 0:
            at = text.find('<div id="footer">')
            at = text.rfind('</div>', 0, at)
        text = text[:at] + block + text[at:]
    # the row Windows of the program table:
    _, label = WINDOW_TEXTS.get(code, WINDOW_TEXTS['en'])
    links = ', '.join(
        f'<a href="#window-{a}">{n}</a>'
        for a, n in re.findall(r'<h3 id="window-([^"]+)">(.*?)</h3>', block)
    )
    m = re.search(r'(<div class="programs">\s*<table>)(.*?)(</table>)', text, re.S)
    if m:
        rows = [
            r
            for r in re.findall(r'<tr[^>]*>.*?</tr>', m.group(2), re.S)
            if not re.search(rf'<td>{re.escape(label)}</td>', r)
        ]
        cells = [re.findall(r'<td>(.*?)</td>', r, re.S) for r in rows]
        labels = command_labels()
        at = 0
        while at < len(cells) and cells[at] and cells[at][0] in labels:
            at += 1
        cells[at:at] = [[label, links]]
        inner = (
            eol
            + eol.join(
                ('<tr class="alt">' if i % 2 == 0 else '<tr>')
                + eol
                + eol.join(f'<td>{c}</td>' for c in r)
                + eol
                + '</tr>'
                for i, r in enumerate(cells)
            )
            + eol
        )
        text = text[: m.start()] + m.group(1) + inner + m.group(3) + text[m.end() :]
    return text


def suite():
    """Return the commands, aliases and spellings of the default Startup Suite.

    ({(module, file in lower case): [commands]}, {command: [aliases]}, {command: its spelling}):
    the commands in upper case, without C:.
    """
    global _suite
    if _suite is None:
        files, aliases, spelled = {}, {}, {}
        paths = {}
        with open(SUITE, encoding='utf-8') as f:
            head = f.readline().rstrip('\r\n').split(';')
            for line in f:
                row = dict(zip(head, line.rstrip('\r\n').split(';'), strict=False))
                cmd = row.get('Command', '')[2:].upper()
                if cmd:
                    files.setdefault((row['Module'].lower(), row['File'].lower()), []).append(cmd)
                    paths[row['Path']] = True
        with open(ALIASES, encoding='utf-8') as f:
            f.readline()
            for line in f:
                a, _, c = line.rstrip('\r\n').partition(';')
                if a and c:
                    aliases.setdefault(c[2:].upper(), []).append(a[2:])
        for path in paths:
            try:
                # (AggioCad\Apps\...: a file of the host, in Contents\Resources)
                parts = path.split('\\')
                full = os.path.join(root_of(parts[0]), *parts[1:])
                with open(full, encoding='utf-8', errors='replace') as f:
                    for name in re.findall(r'\(defun\s+c:([^\s()]+)', f.read(), re.I):
                        spelled.setdefault(name.upper(), name)
            except OSError:
                pass
        _suite = files, aliases, spelled
    return _suite


def table_rows(text):
    """Return (match, [[label, value]]) of the program table of a page, None when none."""
    m = re.search(r'(<div class="programs">\s*<table>)(.*?)(</table>)', text, re.S)
    if not m:
        return None, []
    rows = re.findall(r'<tr[^>]*>(.*?)</tr>', m.group(2), re.S)
    return m, [re.findall(r'<td>(.*?)</td>', r, re.S) for r in rows]


def write_rows(text, m, cells, eol):
    """Return the page with the rows cells written in its program table (match m)."""
    inner = (
        eol
        + eol.join(
            ('<tr class="alt">' if i % 2 == 0 else '<tr>')
            + eol
            + eol.join(f'<td>{c}</td>' for c in r)
            + eol
            + '</tr>'
            for i, r in enumerate(cells)
        )
        + eol
    )
    return text[: m.start()] + m.group(1) + inner + m.group(3) + text[m.end() :]


def command_labels():
    """Return every label of the rows Command and Default aliases, in all languages."""
    return {name for t in COMMAND_TEXTS.values() for k in ('cmd', 'alias') for name in t[k]} | set(
        OLD_SYNTAX
    )


def show_commands(text, path, eol):
    """Return the page with the rows Command and Default aliases of its program table."""
    if os.sep + 'Docs' + os.sep not in path:
        return text
    code, base = lang_of(path)
    mod = kind_of(path)[0]
    files, aliases, spelled = suite()
    stem = os.path.basename(base)[:-4]
    cmds = files.get((mod.lower(), stem.lower() + '.lsp'))
    if not cmds or stem.upper() not in cmds:
        return text
    m, cells = table_rows(text)
    labels = command_labels()
    at = next((i for i, c in enumerate(cells) if c and c[0] in labels), None)
    # (a page of Lee Mac whose syntax is a function, (Steal [dwg] [lst]), keeps it)
    if at is None or (cells[at][0] in OLD_SYNTAX and cells[at][1].lstrip().startswith('(')):
        return text
    t = COMMAND_TEXTS.get(code, COMMAND_TEXTS['en'])
    see = (' &ndash; ' + t['see']) if 'id="aliases"' in text else ''
    cmds = [stem.upper()] + [c for c in cmds if c != stem.upper()]
    names = [f'<span class="fixw">{spelled.get(c, c)}</span>' for c in cmds]
    cmd = (
        ', '.join(names)
        if len(names) <= 3
        else names[0] + ' ' + t['others'].format(n=len(names) - 1) + see
    )
    als = [f'<span class="fixw alias">{a}</span>' for c in cmds for a in aliases.get(c, [])]
    alias = (
        ', '.join(als)
        if len(als) <= 8
        else ', '.join(als[:6]) + ' ' + t['others'].format(n=len(als) - 6) + see
    ) or t['none']
    new = [[t['cmd'][len(names) > 1], cmd], [t['alias'][len(als) > 1], alias]]
    cells = [c for c in cells if not (c and c[0] in labels)]
    cells[at:at] = new
    return write_rows(text, m, cells, eol)


def git_files():
    """Return the files git knows under Contents/Modules and the docs of the host.

    Committed, or new and not ignored, as normalized full paths.
    """
    out = subprocess.run(
        [
            'git',
            '-C',
            REPO,
            '-c',
            'core.quotepath=false',
            'ls-files',
            '--cached',
            '--others',
            '--exclude-standard',
            '--',
            'Contents/Modules',
            'Contents/Resources/Docs',
            'Contents/Resources/DevDocs',
        ],
        capture_output=True,
        text=True,
        encoding='utf-8',
        check=True,
    ).stdout
    return {
        os.path.normcase(os.path.normpath(os.path.join(REPO, f))) for f in out.splitlines() if f
    }


RELEASES = re.compile(r'<!-- dyl:releases -->.*?<!-- /dyl:releases -->', re.S)
KINDS = {'NEW': 0, 'NOUVEAU': 0, 'CHANGE': 1, 'MODIFICATION': 1, 'FIX': 2, 'CORRECTION': 2}
KIND_HEADS = {
    'en': ('New features', 'Changes', 'Bug fixes'),
    'fr': ('Nouveaut\u00e9s', 'Modifications', 'Corrections de bogues'),
}


def changelog(code):
    """Return the versions released of What's New in the language code, newest first.

    [(heading, [(kind, title, lines, picture)])], the picture from the root of the repository.
    """
    name = 'CHANGELOG.md' if code == 'en' else f'CHANGELOG.{code}.md'
    path = os.path.join(REPO, name)
    if not os.path.exists(path):
        return []
    vers, head, chg = [], None, None
    with open(path, encoding='utf-8') as f:
        for line in f.read().splitlines():
            s = line.strip()
            if s.startswith('## '):
                head = s[3:].strip()
                vers.append((head, []))
                chg = None
            elif head is None or head.upper().startswith('NEXT'):
                continue
            elif s.startswith('### '):
                title = s[4:].replace('`', '').replace('**', '').strip()
                kind = None
                k, sep, rest = title.partition(':')
                if sep and k.strip(' \u00a0').upper() in KINDS:
                    kind, title = KINDS[k.strip(' \u00a0').upper()], rest.strip(' \u00a0')
                chg = [kind, title, [], None]
                vers[-1][1].append(chg)
            elif chg is None or not s:
                continue
            elif re.match(r'!\[[^]]*\]\(([^)]+)\)$', s):
                chg[3] = re.match(r'!\[[^]]*\]\(([^)]+)\)$', s).group(1)
            elif re.match(r'\[[^]]*\]\([^)]+\)$', s):
                continue
            else:
                chg[2].append(s.replace('`', '').replace('**', ''))
    return [v for v in vers if not v[0].upper().startswith('NEXT')]


def releases_block(path, eol):
    """Return the block of the versions released, for the page path in its language."""
    code, _ = lang_of(path)
    mine = {h.split(' ')[0]: c for h, c in changelog(code)} if code != 'en' else {}
    heads = KIND_HEADS.get(code, KIND_HEADS['en'])
    out = ['<!-- dyl:releases -->']
    for head, chgs in changelog('en'):
        ver = head.split(' ')[0]
        chgs = mine.get(ver) or chgs
        out.append(
            '<h2 id="v{}">Version {}</h2>'.format(
                re.sub(r'[^0-9A-Za-z]+', '-', ver), html_text(head)
            )
        )
        last = -1
        for kind in (0, 1, 2, None):
            for k, title, lines, pic in chgs:
                if k != kind:
                    continue
                if kind is not None and kind != last:
                    out.append(f'<h3>{heads[kind]}</h3>')
                    last = kind
                out.append(f'<h4>{html_text(title)}</h4>')
                para, items = [], []
                for line in lines:
                    if line.startswith('- '):
                        items.append(line[2:])
                    elif items:
                        items[-1] += ' ' + line
                    else:
                        para.append(line)
                if para:
                    out.append('<p>{}</p>'.format(html_text(' '.join(para))))
                if items:
                    out.append('<ul>')
                    out += [f'<li>{html_text(i)}</li>' for i in items]
                    out.append('</ul>')
                if pic:
                    rel = os.path.relpath(
                        os.path.join(REPO, *pic.split('/')), os.path.dirname(path)
                    )
                    out.append('<!-- picture: {} -->'.format(rel.replace(os.sep, '/')))
    out.append('<!-- /dyl:releases -->')
    return eol.join(out)


SITE = 'https://aggio-labs.github.io/AggioCad.docs/'


def site_url(pic):
    """Return the address of the picture pic (from the root of the repository) on the website."""
    m = re.match(r'Contents/Modules/([^/]+)/Docs/(.+)$', pic)
    if m:
        return SITE + m.group(1) + '/' + m.group(2)
    m = re.match(r'Contents/Resources/Docs/(.+)$', pic)
    return SITE + 'AggioCad/' + m.group(1) if m else pic


def true_width(pic):
    """Return the width in pixels at which the picture pic keeps its true size.

    pic is from the root of the repository. Its pixels at its dpi (the docs draw them at 192 dpi,
    twice their size on screen). None when it is not a PNG this computer has.
    """
    try:
        with open(os.path.join(REPO, *pic.split('/')), 'rb') as f:
            data = f.read()
    except OSError:
        return None
    if data[:8] != b'\x89PNG\r\n\x1a\n':
        return None
    width = int.from_bytes(data[16:20], 'big')
    i = data.find(b'pHYs')
    if i > 0 and data[i + 12] == 1:
        dpi = int.from_bytes(data[i + 4 : i + 8], 'big') * 0.0254
        if dpi > 0:
            return round(width * 96 / dpi)
    return width


# The widest a picture of the release notes is shown, so a large window never fills the page:
NOTES_WIDTH = 600
# The rules of markdownlint the release notes turn off (see --notes above), hidden by GitHub:
NOTES_LINT = '<!-- markdownlint-disable MD013 MD033 MD041 -->'


def release_notes(version):
    """Return the notes of the GitHub release of version, or None.

    Its section of CHANGELOG.md: a heading per kind (New features, Changes, Bug fixes), then one
    bullet per change, its title in bold and its text after it, its picture under it from the docs
    website at its true size, NOTES_WIDTH at most (an <img> with its width: a Markdown picture
    would fill the column). None when CHANGELOG.md has no section for version.
    """
    for head, chgs in changelog('en'):
        if head.split(' ')[0].lstrip('v') != version:
            continue
        out = [NOTES_LINT, '']
        for kind in (0, 1, 2, None):
            mine = [c for c in chgs if c[0] == kind]
            if not mine:
                continue
            if out[-1]:
                out.append('')
            if kind is not None:
                out += ['## ' + KIND_HEADS['en'][kind], '']
            for _, title, lines, pic in mine:
                para, items = [], []
                for line in lines:
                    if line.startswith('- '):
                        items.append(line[2:])
                    elif items:
                        items[-1] += ' ' + line
                    else:
                        para.append(line)
                text = ' '.join(para)
                out.append('- **{}**{}'.format(title.rstrip('.'), ': ' + text if text else ''))
                out += ['    - ' + i for i in items]
                if pic:
                    out.append('')
                    w = min(true_width(pic) or NOTES_WIDTH, NOTES_WIDTH)
                    out.append(
                        f'  <img src="{site_url(pic)}" alt="{html.escape(title.rstrip("."))}" '
                        f'width="{w}">'
                    )
                    out.append('')
        return (
            '\n'.join(line for i, line in enumerate(out) if line or (i and out[i - 1])).strip()
            + '\n'
        )
    return None


def html_text(t):
    """Return the text t escaped for HTML (&, < and >)."""
    return t.replace('&', '&amp;').replace('<', '&lt;').replace('>', '&gt;')


def show_releases(text, path, eol):
    """Return the page with the versions released, when it has their block (What's New)."""
    if '<!-- dyl:releases -->' not in text:
        return text
    block = releases_block(path, eol)
    return RELEASES.sub(lambda m: block, text, count=1)


def build_page(path, write=True):
    """Write the page again with its switch, links and blocks; tell if it changed.

    With write False, nothing is written (--check).
    """
    with open(path, encoding='utf-8', newline='') as f:
        old = f.read()
    eol = '\r\n' if '\r\n' in old else '\n'
    # the links first, the switch after (its links lead to the other languages on purpose):
    text = fix_links(
        show_releases(
            show_windows(show_commands(NAV.sub('', old), path, eol), path, eol), path, eol
        ),
        path,
    )
    i = text.find(HEADER)
    if i >= 0:
        line_start = text.rfind('\n', 0, i) + 1
        indent = text[line_start:i]
        j = text.find('\n', i) + 1
        text = text[:j] + nav(path, eol, indent) + text[j:]
    code, _ = lang_of(path)
    text = re.sub(r'<html lang="[^"]*">', f'<html lang="{code}">', text, count=1)
    if text != old:
        if write:
            with open(path, 'w', encoding='utf-8', newline='') as f:
                f.write(text)
        return True
    return False


def check(path):
    """Return the links of the page that lead nowhere: [(href, why)]."""
    with open(path, encoding='utf-8') as f:
        text = f.read()
    bad = []
    for href in re.findall(r'(?:href|src|srcset)="([^"]+)"', text):
        if re.match(r'[a-z]+:', href) or href.startswith('#'):
            if href.startswith('#') and len(href) > 1 and (f'id="{href[1:]}"') not in text:
                bad.append((href, 'no such anchor'))
            continue
        file, _, anchor = href.partition('#')
        target = os.path.normpath(os.path.join(os.path.dirname(path), file))
        if not os.path.exists(target):
            bad.append((href, 'no such file'))
        elif anchor and target.lower().endswith('.htm'):
            with open(target, encoding='utf-8') as f:
                if (f'id="{anchor}"') not in f.read():
                    bad.append((href, 'no such anchor'))
    return bad


def text_of(html):
    """Return the text of an html fragment, without its tags, its spaces joined."""
    return re.sub(r'\s+', ' ', re.sub(r'<[^>]*>', '', html)).strip()


def index_info(path):
    """Return (title, sentence) of a module index.

    Its first h1, the first sentence of the first paragraph after it (as Agl:DocsIndexInfo reads a
    local index).
    """
    with open(path, encoding='utf-8') as f:
        text = f.read()
    title, sentence = '', ''
    m = re.search(r'<h1>(.*?)</h1>', text, re.S)
    if m:
        title = text_of(m.group(1))
        text = text[m.end() :]
    m = re.search(r'<p>(.*?)</p>', text, re.S)
    if m:
        sentence = text_of(m.group(1))
        i = sentence.find('. ')
        if i >= 0:
            sentence = sentence[: i + 1]
    return title, sentence


def site_path(page):
    """Return <Module>/<path> of a page on the website.

    Contents/Modules/<Module>/Docs/<path>, AggioCad/<path> for Contents/Resources/Docs/<path>.
    """
    mod, (_, *rest) = split_path(page)
    return '/'.join([mod] + rest)


def write_pages(pages, write=True):
    """Write DocsPages.txt (only when it changed). Returns True when it changed."""
    lines = [
        '# DocsPages.txt - the pages of the DynALisp docs website, written by '
        'Installer/Docs/BuildDocs.py',
        '# <Module>/<path> of each page; a module index: its title and first sentence after tabs',
    ]
    for p in sorted(pages, key=site_path):  # the same order on every system
        line = site_path(p)
        if os.path.basename(lang_of(p)[1]) == 'index.htm' and os.path.dirname(p).endswith(
            os.sep + 'Docs'
        ):
            line += '\t{}\t{}'.format(*index_info(p))
        lines.append(line)
    new = '\r\n'.join(lines) + '\r\n'
    old = None
    if os.path.exists(PAGES):
        with open(PAGES, encoding='utf-8', newline='') as f:
            old = f.read()
    # (its line endings as git checked it out: CRLF on Windows, LF on the Linux of the workflow)
    if old is None or new.replace('\r\n', '\n') != old.replace('\r\n', '\n'):
        if write:
            with open(PAGES, 'w', encoding='utf-8', newline='') as f:
                f.write(new)
        return True
    return False


def kind_of(path):
    """Return (module, set, path in the set) of a page: set 'guide' (Docs) or 'dev' (DevDocs)."""
    mod, (folder, *rest) = split_path(path)
    return mod, ('dev' if folder == 'DevDocs' else 'guide'), rest


def twin(path):
    """Return the page of the other set for the same tool, whether it exists or not.

    A dev page has no language: the twin of a French guide page is the English dev page.
    """
    mod, kind, rest = kind_of(path)
    if kind == 'guide':
        rest = rest[:-1] + [os.path.basename(lang_of(path)[1])]
    return os.path.join(root_of(mod), 'Docs' if kind == 'dev' else 'DevDocs', *rest)


def pictures(path):
    """Return [(name, found)] of the pictures a page names."""
    with open(path, encoding='utf-8') as f:
        names = PICTURE.findall(f.read())
    return [(n, os.path.exists(os.path.join(os.path.dirname(path), *n.split('/')))) for n in names]


def main():
    """Write the docs pages and DocsPages.txt, check them, or write the notes of a release."""
    parser = argparse.ArgumentParser(
        description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter
    )
    parser.add_argument(
        '--check', action='store_true', help='write nothing, fail when not up to date'
    )
    parser.add_argument(
        '--missing',
        action='store_true',
        help='list the pages without a copy, a dev page or pictures',
    )
    parser.add_argument(
        '--notes', nargs=2, metavar=('VERSION', 'FILE'), help='write the notes of a release to FILE'
    )
    args = parser.parse_args()
    if args.notes:
        version, dest = args.notes
        notes = release_notes(version)
        if notes is None:
            print(f"CHANGELOG.md has no notes for version {version} (a '## {version}' section).")
            sys.exit(1)
        with open(dest, 'w', encoding='utf-8', newline='\n') as f:
            f.write(notes)
        print(f'Notes of the release of {version} written: {dest}')
        return
    check_only = args.check
    missing = args.missing
    pages = sorted(
        p
        for _, r in roots()
        for k in ('Docs', 'DevDocs')
        for p in glob.glob(os.path.join(r, k, '**', '*.htm'), recursive=True)
    )
    changed = [p for p in pages if build_page(p, not check_only)]
    nbad = 0
    ncredit = 0
    for p in pages:
        for href, why in check(p):
            print(f'Broken link: {shown(p)} -> {href} ({why})')
            nbad += 1
        mod, kind, _ = kind_of(p)
        if mod == 'LeeMac' and kind == 'guide' and os.path.basename(p) != 'index.htm':
            with open(p, encoding='utf-8') as f:
                if LEEMAC_NOTE not in f.read():
                    print(f'No credit to Lee Mac: {shown(p)} (a note beginning {LEEMAC_NOTE}...)')
                    ncredit += 1
    # The website has the pages git knows only (never MyTools, ignored); the app opens the
    # guide pages, the ones of DocsPages.txt:
    known = git_files()
    guide = [
        p
        for p in pages
        if kind_of(p)[1] == 'guide' and os.path.normcase(os.path.normpath(p)) in known
    ]
    listed = write_pages(guide, not check_only)
    if check_only:
        for p in changed:
            print(f'Not up to date: {shown(p)}')
        if listed:
            print('Not up to date: Contents/Resources/DocsPages.txt')
        print(f'{nbad} broken links, {ncredit} LeeMac pages without their credit.')
        if changed or listed or ncredit:
            print('Run python Installer\\Docs\\BuildDocs.py, then commit what it changed.')
            sys.exit(1)
        print(f'The docs are up to date ({len(guide)} guide pages listed for the app).')
        return
    print(
        f'{len(changed)} pages written, {nbad} broken links, '
        f'{ncredit} LeeMac pages without their credit.'
    )
    print(f'DocsPages.txt {"written" if listed else "up to date"}: {len(guide)} guide pages.')
    for mod in sorted({kind_of(p)[0] for p in pages}):
        base = [
            p
            for p in pages
            if kind_of(p)[0] == mod and kind_of(p)[1] == 'guide' and lang_of(p)[0] == 'en'
        ]
        dev = [p for p in pages if kind_of(p)[0] == mod and kind_of(p)[1] == 'dev']
        for c, _, label, *_ in LANGS[1:]:
            have = [p for p in base if os.path.exists(in_lang(p, c))]
            print(f'{mod}: {len(have)} of {len(base)} guide pages in {label}.')
            if missing:
                for p in base:
                    if p not in have:
                        print('   ' + shown(p))
        if mod == 'LeeMac':
            print(
                f"{mod}: {len(dev)} dev pages (the guide pages are Lee Mac's own: no dev page "
                f'each).'
            )
            continue
        withdev = [p for p in base if os.path.exists(twin(p))]
        print(
            f'{mod}: {len(withdev)} of {len(base)} guide pages with a dev page '
            f'({len(dev)} dev pages).'
        )
        if missing:
            for p in base:
                if p not in withdev:
                    print('   ' + shown(p))
        pics = [(p, pictures(p)) for p in base]
        done = [p for p, shots in pics if shots and all(f for _, f in shots)]
        print(f'{mod}: {len(done)} of {len(base)} guide pages with their pictures.')
        if missing:
            for p, shots in pics:
                if p not in done:
                    what = (
                        ', '.join(n for n, f in shots if not f)
                        if shots
                        else 'no picture placeholder'
                    )
                    print(f'   {shown(p)} ({what})')


if __name__ == '__main__':
    main()
