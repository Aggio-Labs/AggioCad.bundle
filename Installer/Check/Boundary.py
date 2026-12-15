# Boundary.py - the boundary between the AggioCad host and its modules
# Copyright (C) 2026  Samuel Martineau, GNU General Public License v3
#
#   python Installer\Check\Boundary.py [--write] [--all]
#
r"""Find the crossings between the AggioCad host and its modules.

AggioCad is a host that loads modules (Contents\Modules\<Module>: Dynalisp, LeeMac, gileCAD,
MyTools); the host and a module never reach into each other (see Conventions\Modules.md). This
script finds every place where they still do, the crossings:
  - call     the host (AggioCad.mnl, CommandIndex.lsp, the host files still kept in a module
             folder, HOST_IN_MODULE below) calls a function defined in a module
  - api      a module calls a function of the host (of its Lisp, or a LispFunction of its
             plugins) that is not in its published API (the table of the section Host API of
             Conventions\Modules.md, its first column, Agl:); a former name of the API (its
             second column, Agl:WinShow) is a function of the host like the others
  - path     the host names a module or its folders: the variables of their paths
             (*dyl:dyl, *dyl:dylres, *dyl:apps, *dyl:lmapps) or a path of the Startup Suite
             that starts with a module ("Dynalisp\\Apps\\...") in Lisp, or the folder of a
             module in the .NET plugins (Installer\**\*.cs: "Modules", "Dynalisp" or
             Modules\\Dynalisp or @"\Modules\Dynalisp"); *agl:custom, the folder of MyTools, the
             user's own module, is the host's (Saved settings, the setup); the former folder of
             a user copy made before its default moved to the host (FORMER below) is not one
  (the plugins are also checked for a Lisp function of a module that they send, as a call)
  - ribbon   a button of the host ribbon (Installer\Ribbon\Ribbon.csv) runs a command of a module,
             or a button of the tab of a module (Modules\<Module>\Ribbon\Ribbon.csv) a command
             that is not its own
A function defined on both sides is taken as the caller's own. Calls made through a string
((eval (read "...")), a command sent as text) are not seen, except the Lisp sent by the
plugins.

The crossings known when the work began are listed in Boundary.txt (this folder), one a line:
  <kind><TAB><file of the caller><TAB><name>
and are taken away step by step (Conventions\Modules.md, the steps of the split). The script
prints the crossings not in that list (new ones: exit code 1) and those of the list that are
gone (fixed: run it again with --write to take them out of the list). --write writes the list
again from the crossings found; --all prints every crossing found, by kind.

Run it before each commit that touches the host or a module, as BuildDocs.py; it reads the
files only and changes nothing but Boundary.txt (--write). Needs Python 3.
"""

import argparse
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(os.path.dirname(HERE))
CONTENTS = os.path.join(REPO, 'Contents')
MODULES = os.path.join(CONTENTS, 'Modules')
RESOURCES = os.path.join(CONTENTS, 'Resources')
INSTALLER = os.path.join(REPO, 'Installer')
CONVENTION = os.path.join(REPO, 'Conventions', 'Modules.md')
BASELINE = os.path.join(HERE, 'Boundary.txt')

# The files of the host still kept in the folder of the Dynalisp module, until they move to the
# host (Contents\Resources): the tools that are part of AggioCad (Conventions\Modules.md, Host
# and modules). Paths relative to Contents\Modules\Dynalisp; a folder takes every file under it.
# Remove each line in the commit that moves its file.
HOST_IN_MODULE = []

# The variables of the paths of the modules, never read by the host:
MODULE_PATHS = ['*dyl:dyl', '*dyl:dylres', '*dyl:apps', '*dyl:lmapps']

# The former folders of the user copies, read where they are declared (*agl:moved* of
# AggioCad.mnl, Bundle.Moved of the core, Host.UserFile of the ribbon plugin): a copy saved before
# its default left the module for the host (step 4 of the split, 2026-12-10) is still read, and
# written at its new path. Not a crossing: the host reads its own file where it used to be.
FORMER = {
    ('path', 'Installer/Core/Data/Bundle.cs', 'Dynalisp'),
    ('path', 'Installer/Ribbon/Plugin/Plugin.cs', 'Dynalisp'),
}

SYM = r'[^\s()\'";]+'

# Only the names of the shared functions are compared: those with a prefix (Dyl:, Remote>>,
# LM:, C:...). A name without one (f, sub, area) is a local helper or a variable, defined again
# by many files. S::STARTUP is AutoCAD's, appended to by any file.
IGNORED = {'S::STARTUP'}


def shared(name):
    """Tell if name is compared: a name with a prefix (Dyl:, LM:), not one of IGNORED."""
    return ':' in name and name not in IGNORED


def rel(path):
    """Return path relative to the repository, with / between its folders."""
    return os.path.relpath(path, REPO).replace(os.sep, '/')


def strip_lisp(text, strings=None):
    """Return the code of a Lisp file without its comments and strings.

    Each string becomes "", and is added to the list strings when one is given.
    """
    out, i, n = [], 0, len(text)
    while i < n:
        c = text[i]
        if c == ';' and text.startswith(';|', i):
            j = text.find('|;', i + 2)
            i = n if j < 0 else j + 2
        elif c == ';':
            j = text.find('\n', i)
            i = n if j < 0 else j
        elif c == '"':
            j = i + 1
            while j < n and text[j] != '"':
                j += 2 if text[j] == '\\' else 1
            if strings is not None:
                strings.append(text[i + 1 : j])
            out.append('""')
            i = j + 1
        else:
            out.append(c)
            i += 1
    return ''.join(out)


def lisp_files(root):
    """Give the Lisp files (.lsp, .mnl) under root, the Trash folders left out."""
    for d, dirs, files in os.walk(root):
        dirs[:] = [x for x in dirs if x not in ('Trash',)]
        for f in files:
            if f.lower().endswith(('.lsp', '.mnl')):
                yield os.path.join(d, f)


def side_of(path):
    """Return ('host', None) or ('module', <Module>) for a Lisp file of Contents."""
    r = os.path.relpath(path, MODULES).replace(os.sep, '/')
    if r.startswith('..'):
        return 'host', None
    mod, _, rest = r.partition('/')
    if mod == 'Dynalisp' and any(
        rest == h or rest.startswith(h.rstrip('/') + '/') for h in HOST_IN_MODULE
    ):
        return 'host', None
    return 'module', mod


def read(path):
    """Return the text of a file, a byte that is not UTF-8 replaced."""
    with open(path, encoding='utf-8', errors='replace') as f:
        return f.read()


def api_table():
    """Return the (published, former) names of the table of ## Host API: its first two columns."""
    rows, inside = [], False
    for line in read(CONVENTION).splitlines():
        if line.startswith('## '):
            inside = line.strip() == '## Host API'
        elif inside and line.startswith('|'):
            m = re.match(r'\|\s*`([^`]+)`\s*\|\s*(?:`([^`]+)`)?', line)
            if m:
                rows.append((m.group(1), m.group(2)))
    return rows


def api_names():
    """Return the names of the published API (Agl:), the only ones a module calls."""
    return {a for a, _ in api_table()}


def crossings():
    """Return every crossing found: {(kind, file of the caller, name)}."""
    files, strings = {}, {}
    for root in (RESOURCES, MODULES):
        for p in lisp_files(root):
            strings[p] = []
            files[p] = strip_lisp(read(p), strings[p])
    defs = {'host': set()}
    for p, code in files.items():
        side, mod = side_of(p)
        key = 'host' if side == 'host' else mod
        found = re.findall(r'\(\s*defun(?:-q)?\s+(' + SYM + ')', code, re.I)
        defs.setdefault(key, set()).update(n.upper() for n in found if shared(n.upper()))
    # The Lisp functions the .NET plugins of the host define ([LispFunction("Agl:Data")]):
    for d, dirs, fs in os.walk(INSTALLER):
        dirs[:] = [x for x in dirs if x not in ('obj', 'bin', 'Tests')]
        for f in fs:
            if f.endswith('.cs'):
                found = re.findall(r'LispFunction\(\s*"([^"]+)"', read(os.path.join(d, f)))
                defs['host'].update(n.upper() for n in found if shared(n.upper()))
    # The former names of the API stay aliases of the host ((setq Agl:WinShow Agl:WinShow)):
    defs['host'].update(f.upper() for _, f in api_table() if f)
    module_defs = set().union(*(v for k, v in defs.items() if k != 'host'))
    api = {n.upper() for n in api_names()}
    out = set()
    modnames = [m for m in os.listdir(MODULES) if os.path.isdir(os.path.join(MODULES, m))] + [
        'MyTools'
    ]
    for p, code in files.items():
        side, mod = side_of(p)
        tokens = {t.upper() for t in re.findall(SYM, code)}
        if side == 'host':
            for t in tokens & (module_defs - defs['host']):
                out.add(('call', rel(p), t))
            for v in MODULE_PATHS:
                if v.upper() in tokens:
                    out.add(('path', rel(p), v))
            # a path of the Startup Suite in a module ("Dynalisp\\Apps\\...\\X.lsp"):
            for s in strings[p]:
                m = re.match(r'(' + '|'.join(modnames) + r')\\{1,2}', s, re.I)
                if m:
                    out.add(('path', rel(p), m.group(1)))
        else:
            for t in tokens & (defs['host'] - defs[mod] - api):
                out.add(('api', rel(p), t))
    # The .NET plugins of the host:
    for d, dirs, fs in os.walk(INSTALLER):
        dirs[:] = [x for x in dirs if x not in ('obj', 'bin', 'Tests')]
        for f in fs:
            if not f.endswith('.cs'):
                continue
            p = os.path.join(d, f)
            text = read(p)
            code = re.sub(r'(?m)^\s*//.*$', '', text)
            for m in modnames:
                # (a line of comment names what it likes:)
                if re.search(r'"Modules"\s*,\s*"' + m + r'"|Modules\\{1,2}' + m + r'\b', code):
                    out.add(('path', rel(p), m))
            for s in re.findall(r'"((?:[^"\\\n]|\\.)*)"', text):
                for t in re.findall(SYM, s):
                    if t.upper() in module_defs - defs['host']:
                        out.add(('call', rel(p), t.upper()))
    # The ribbon of the host:
    suite = {}
    for line in read(os.path.join(RESOURCES, 'StartupSuite.csv')).splitlines()[1:]:
        c = line.split(';')
        if len(c) >= 9:
            pth = c[8].replace('\\', os.sep)
            # (the first folder is the module; AggioCad, the host, is the Resources folder:)
            if pth.split(os.sep)[0].lower() == 'aggiocad':
                suite[c[1].upper().replace('C:', '')] = os.path.join(
                    RESOURCES, pth.split(os.sep, 1)[1]
                )
            else:
                suite[c[1].upper().replace('C:', '')] = os.path.join(MODULES, pth)
    ribbon = os.path.join(INSTALLER, 'Ribbon', 'Ribbon.csv')
    for line in read(ribbon).splitlines()[1:]:
        c = line.split(';')
        cmd = c[2].upper() if len(c) > 2 else ''
        if cmd in suite and side_of(suite[cmd])[0] == 'module':
            out.add(('ribbon', rel(ribbon), cmd))
    # The tab of a module (Modules\<Module>\Ribbon\Ribbon.csv) holds only its own commands:
    for mod in sorted(os.listdir(MODULES)):
        ribbon = os.path.join(MODULES, mod, 'Ribbon', 'Ribbon.csv')
        if not os.path.exists(ribbon):
            continue
        for line in read(ribbon).splitlines()[1:]:
            c = line.split(';')
            cmd = c[2].upper() if len(c) > 2 else ''
            if cmd in suite and side_of(suite[cmd]) != ('module', mod):
                out.add(('ribbon', rel(ribbon), cmd))
    return out - FORMER


def load_baseline():
    """Return the crossings listed in Boundary.txt, an empty set when it is missing."""
    if not os.path.exists(BASELINE):
        return set()
    return {
        tuple(row.split('\t'))
        for row in read(BASELINE).splitlines()
        if row and not row.startswith('#')
    }


def main():
    """Print the crossings not listed in Boundary.txt and those listed that are gone.

    Return 1 when a crossing is new, else 0.
    """
    parser = argparse.ArgumentParser(
        description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter
    )
    parser.add_argument(
        '--write', action='store_true', help='write Boundary.txt again from the crossings found'
    )
    parser.add_argument('--all', action='store_true', help='print every crossing found, by kind')
    args = parser.parse_args()
    found = crossings()
    if args.write:
        with open(BASELINE, 'w', encoding='utf-8', newline='\n') as f:
            f.write(
                '# The crossings between the AggioCad host and its modules still to take away\n'
                '# (written by Installer\\Check\\Boundary.py --write; see '
                'Conventions\\Modules.md).\n'
                '# <kind>\t<file of the caller>\t<name>\n'
            )
            for c in sorted(found):
                f.write('\t'.join(c) + '\n')
        print(f'Boundary.txt: {len(found)} crossings')
        return 0
    base = load_baseline()
    new, gone = sorted(found - base), sorted(base - found)
    if args.all:
        for kind in ('call', 'api', 'path', 'ribbon'):
            items = sorted(c for c in found if c[0] == kind)
            print(f'{kind}: {len(items)}')
            for c in items:
                print(f'  {c[1]}  {c[2]}')
    for c in new:
        print('New crossing: {}  {}  {}'.format(*c))
    for c in gone:
        print('Gone (run with --write): {}  {}  {}'.format(*c))
    print(f'{len(found)} crossings, {len(new)} new, {len(gone)} gone')
    return 1 if new else 0


if __name__ == '__main__':
    sys.exit(main())
