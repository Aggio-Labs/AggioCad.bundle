# Lisp.py - the variables an AutoLISP function sets without declaring them
# Copyright (C) 2026  Samuel Martineau, GNU General Public License v3
#
#   python Installer\Check\Lisp.py [--write] [--all]
#
r"""Find the variables an AutoLISP function sets without declaring them.

AutoLISP keeps a variable a function sets with setq in the drawing, as a global, unless the
function declares it after the / of its arguments (the variable of a foreach or a vlax-for is
local to its loop, and may be set inside it): the next command finds it set, and two functions
that use the same name change each other's values. The convention of Aggio Labs
(conventions/AutoLisp.md of Aggio-Labs/.github) asks every function to declare what it sets,
but for the globals, written between stars with their prefix (*agl:startms*). This script finds
the others, the leaks, in the AutoLISP of the host (Contents\Resources) and of the Dynalisp
module; the code of Lee Mac and gileCAD is kept as it comes and is not read.

A function defined inside another one (a defun or a lambda) sees the locals of the functions
around it: setting one of them is not a leak. A function defined apart that sets a local of
the function that calls it does so on purpose (AutoLISP looks a name up in the functions
running): those are listed in Lisp.txt (this folder), one a line,
  <file><TAB><function><TAB><variable>
with the comment of the function saying so. The script prints the leaks not in that list
(exit code 1) and those of the list that are gone (run it again with --write to take them
out). --write writes the list again from the leaks found; --all prints every leak found.

Not checked yet: a name with a prefix (sv:idx, qd:opt), the state a dialog shares with the
code of its tiles (action_tile strings run later); a name set through a string
((set (read "x") ...)) or a list built at run time.
Run it before each commit that changes AutoLISP code, as Boundary.py; it reads the files only
and changes nothing but Lisp.txt (--write). Needs Python 3.
"""

import argparse
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(os.path.dirname(HERE))
BASELINE = os.path.join(HERE, 'Lisp.txt')
# The folders read, relative to the repository:
FOLDERS = [os.path.join('Contents', 'Resources'), os.path.join('Contents', 'Modules', 'Dynalisp')]
# The first lines of Lisp.txt:
HEADER = (
    '# The variables a function sets on purpose for another one (a local of its caller, or a\n'
    '# result), as its comment says (written by Installer\\Check\\Lisp.py --write).\n'
    '# <file>\t<function>\t<variable>\n'
)

# A string, a block or line comment, a parenthesis, a quote or an atom:
TOKEN = re.compile(r'"(?:[^"\\]|\\.)*"|;\|.*?\|;|;[^\n]*|[()]|\'|[^\s()\';"]+', re.S)


def parse(text):
    """Give the forms of an AutoLISP text, as nested lists of atoms (comments, quotes left out)."""
    stack = [[]]
    for m in TOKEN.finditer(text):
        tok = m.group()
        if tok.startswith(';') or tok == "'":
            continue
        if tok == '(':
            stack.append([])
        elif tok == ')':
            if len(stack) > 1:
                form = stack.pop()
                stack[-1].append(form)
        else:
            stack[-1].append(tok)
    while len(stack) > 1:
        form = stack.pop()
        stack[-1].append(form)
    return stack[0]


def is_global(name):
    """Tell if a name is left out of the check.

    A global between stars, a name with a prefix (sv:idx, or Remote>>Agl:Name, a function kept
    in a variable), a constant or a string.
    """
    return (
        (len(name) > 2 and name[0] == name[-1] == '*')
        or ':' in name
        or '>>' in name
        or name.startswith('"')
        or name in ('t', 'nil')
    )


def names_of(form):
    """Give the arguments and locals of a defun or a lambda, lower case (the / left out)."""
    return {a.lower() for a in form if isinstance(a, str) and a != '/'}


def leaks_of(form, scope, func, found):
    """Add to found the (function, variable) of every name set in form outside of scope."""
    if not isinstance(form, list) or not form:
        return
    head = form[0].lower() if isinstance(form[0], str) else None
    if head in ('defun', 'defun-q') and len(form) > 2 and isinstance(form[2], list):
        name = form[1] if isinstance(form[1], str) else '?'
        inner = scope | names_of(form[2])
        for part in form[3:]:
            leaks_of(part, inner, name, found)
        return
    if head == 'lambda' and len(form) > 1 and isinstance(form[1], list):
        inner = scope | names_of(form[1])
        for part in form[2:]:
            leaks_of(part, inner, func, found)
        return
    if head in ('foreach', 'vlax-for') and len(form) > 2 and isinstance(form[1], str):
        inner = scope | {form[1].lower()}
        for part in form[2:]:
            leaks_of(part, inner, func, found)
        return
    if func and head == 'setq':
        for n in form[1::2]:
            if isinstance(n, str) and n.lower() not in scope and not is_global(n.lower()):
                found.add((func, n.lower()))
    for part in form[1:]:
        leaks_of(part, scope, func, found)


def read(path):
    """Give the text of a file, UTF-8 or else ANSI (the older files)."""
    with open(path, 'rb') as f:
        data = f.read()
    try:
        return data.decode('utf-8')
    except UnicodeDecodeError:
        return data.decode('latin-1')


def leaks():
    """Return every leak: {(file, function, variable)}, file relative to the repository with /."""
    out = set()
    for folder in FOLDERS:
        for root, _, files in os.walk(os.path.join(REPO, folder)):
            for name in files:
                if not name.lower().endswith(('.lsp', '.mnl')):
                    continue
                path = os.path.join(root, name)
                rel = os.path.relpath(path, REPO).replace(os.sep, '/')
                found = set()
                for form in parse(read(path)):
                    leaks_of(form, set(), None, found)
                out |= {(rel, f, v) for f, v in found}
    return out


def main():
    """Print the leaks not listed in Lisp.txt and those listed that are gone.

    Return 1 when a leak is new, else 0.
    """
    parser = argparse.ArgumentParser(
        description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter
    )
    parser.add_argument(
        '--write', action='store_true', help='write Lisp.txt again from the leaks found'
    )
    parser.add_argument('--all', action='store_true', help='print every leak found')
    args = parser.parse_args()
    found = leaks()
    if args.write:
        with open(BASELINE, 'w', encoding='utf-8', newline='\n') as f:
            f.write(HEADER + ''.join('\t'.join(x) + '\n' for x in sorted(found)))
        print(f'{len(found)} leaks written to Lisp.txt')
        return 0
    known = set()
    if os.path.exists(BASELINE):
        with open(BASELINE, encoding='utf-8') as f:
            known = {
                tuple(line.rstrip('\n').split('\t'))
                for line in f
                if line.strip() and not line.startswith('#')
            }
    new, gone = sorted(found - known), sorted(known - found)
    for x in sorted(found) if args.all else new:
        print('{}  {}  sets {} without declaring it'.format(*x))
    for x in gone:
        print('gone: {}  {}  {} (--write takes it out of Lisp.txt)'.format(*x))
    print(f'{len(found)} leaks, {len(new)} new, {len(gone)} gone')
    return 1 if new else 0


if __name__ == '__main__':
    sys.exit(main())
