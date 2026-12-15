# BuildRibbon.py - build the ribbon tabs of AggioCad: the tab of the host
# (Contents\Resources\AggioCad.cuix), its AggioDevs tab (Contents\Resources\AggioDevs.cuix) and
# the tab of each module that has one (Modules\Dynalisp\DynALispModule.cuix)
# Copyright (C) 2026  Samuel Martineau, GNU General Public License v3
#
#   python Installer\Ribbon\BuildRibbon.py [--sheet <icons.png>] [--pictures]
#
r"""Build the ribbon tabs of AggioCad, of its AggioDevs tab and of its modules.

Each tab is a partial CUIx of its own (see Ribbons in Conventions\Modules.md):
  - the host: Ribbon.csv, Ribbon.<code>.csv and ContextMenus.csv of this folder ->
    Contents\Resources\AggioCad.cuix (AutoCAD loads AggioCad.mnl by the name of this CUIx; menu
    group DYNALISP, tab AggioCad, UIDs RBN_DYL_*: the names AutoCAD keeps in the workspaces, renamed
    later with the user's data) and Contents\Resources\AggioCad.Ribbon.<code>.csv
  - the AggioDevs tab of the host, the tools of its developers (Developer mode of Agl-Settings:
    AggioCad.Ribbon.dll hides the tab while it is off): Ribbon.csv and Ribbon.<code>.csv of
    AggioDevs (this folder) -> Contents\Resources\AggioDevs.cuix (menu group AGGIODEVS, tab
    AggioDevs, UIDs RBN_AGGIODEVS_*) and Contents\Resources\AggioDevs.Ribbon.<code>.csv. It holds
    commands of the host that are on the AggioCad tab too (Diagnostics, Reload): it is not
    checked for the main commands missing from it
  - a module whose manifest (Modules\<Module>\Module.csv) has a Ribbon line (DynALispModule.cuix):
    Ribbon.csv and Ribbon.<code>.csv of Modules\<Module>\Ribbon -> Modules\<Module>\<Ribbon>
    (menu group: its name in capitals, DYNALISPMODULE; tab: the Title of the manifest; UIDs
    RBN_<menu group>_*) and Modules\<Module>\<name>.Ribbon.<code>.csv. Its name is never the name of
    an MNL file (AutoCAD would load it with the CUIx). A tab holds only the commands of its
    module (Installer\Check\Boundary.py).

A tab is written from:
  - Ribbon.csv: its panels and buttons, in their order. Columns:
      Panel        the panel of the button (the panels follow the order of the file)
      Stack        empty: a large button; a number: a small button, stacked with the
                   buttons of the same number that follow it (3 at most); a number
                   after > (>1): a row of small buttons in the slide-out of the panel
                   (under its title), for the tools used less often
      Command      the command, without C: (AGL-QUICKDRAW); | : a dividing line between
                   the buttons before it and after it (around the Layer Transfer group)
      Children     the child commands (Pst-*) listed under its arrow: * every child,
                   or patterns divided by | (PST-SHOW*|PST-HIDE*); empty: none. Or
                   @<variable>=<value>|<value>...: items labelled by the values, each
                   setting the Lisp variable to its value, then running the command
                   (@*qd:gallerygroup*=All|Phase|Section: the gallery on a group); the
                   button keeps its name and runs the item picked last
      Name         the label (empty: the Name of StartupSuite.csv)
      Description  the tooltip (empty: the Description of StartupSuite.csv)
      Selection    1: the command works on the objects selected, so its macro has no ^C^C,
                   which would drop them (as the context menus); empty: ^C^C first
  - Contents\Resources\StartupSuite.csv: the names, descriptions and children of the
    commands (a child is a Pst-* command of the same file as its main command).
  - RibbonIcons.py (this folder): the icon of each command, drawn at 16 and 32 px and
    stored in the CUIx. A child without an icon uses the icon of its main command.
  - Ribbon.<code>.csv (beside its Ribbon.csv, Ribbon.fr.csv): the texts of the tab in another
    language (see translations); written by UID in <CUIx name>.Ribbon.<code>.csv beside the CUIx,
    its first row the tab itself, which the ribbon plugin puts on the tab when AutoCAD is in that
    language (Plugin\Translations.cs).
  - ContextMenus.csv (this folder, the host only): the commands added to the right-click menus of
    AutoCAD. Columns: Menu (the alias of an object menu: OBJECT_MTEXT for one mtext
    selected, OBJECTS_MTEXT for several; AutoCAD adds the items of a partial CUIx to its
    own menu of that alias), Command, Name (empty: the Name of StartupSuite.csv). Their
    macros keep the selection (no ^C^C): the command works on the objects selected.

A CUIx holds no drop-down of its own: the drop-downs (Auto-phase and Phase after the
Layer Phase button of the Drawing Behaviors panel; Level, From and To in the Layer Transfer panel,
between its Transfer and Manager buttons) are added at run time by AggioCad.Ribbon.dll
(Plugin, this folder: dotnet build Installer\Ribbon\Plugin -c Release), which finds the
tab, the panels and the buttons by their UIDs, titles or labels (RBN_DYL_TAB,
RBN_DYL_PANEL_DRAWING_BEHAVIORS / Drawing Behaviors, RBN_DYL_PANEL_LAYER_TRANSFER / Layer Transfer,
RBN_DYL_CMD_AGL_LAYERPHASE / Layer Phase, RBN_DYL_CMD_PST_TRANSFERFIELD / Transfer): keep them.

Then RibbonPanels.py (this folder) draws the pictures of the panels for the Ribbon docs page
(Docs\Plugins\Ribbon\*.png) and writes its Panels section: commit them with the CUIx.
--pictures draws them only, without writing the CUIx.

The parts of a CUIx that hold no command (Header.cui, the empty roots...) are kept from the
CUIx itself, or from AggioCad.cuix for a new one (its UIDs made its own). Never edit a CUIx in
the CUI editor: run this script again. Needs Python 3 and Pillow (pip install pillow).
"""

import argparse
import csv
import datetime
import fnmatch
import io
import os
import re
import sys
import zipfile
from xml.sax.saxutils import escape

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(os.path.dirname(HERE))
SUITE = os.path.join(REPO, 'Contents', 'Resources', 'StartupSuite.csv')
MODULES_DIR = os.path.join(REPO, 'Contents', 'Modules')
TEMPLATE = os.path.join(REPO, 'Contents', 'Resources', 'AggioCad.cuix')

sys.path.insert(0, HERE)
import RibbonIcons  # noqa: E402
import RibbonPanels  # noqa: E402


class Target:
    """A tab of the ribbon and its CUIx: the host, or a module (see the top of this file)."""

    def __init__(
        self, key, src, cuix, menugroup, tab, tag, keytip, modules, context=None, complete=True
    ):
        """Keep the files and names of a tab (see targets)."""
        self.key = key  # '' for the host, else the folder of the module (Dynalisp)
        self.src = src  # the folder of its Ribbon.csv and Ribbon.<code>.csv
        self.cuix = cuix
        self.menugroup = menugroup
        self.tab = tab  # the title of the tab
        self.tag = tag  # the UIDs: RBN_<tag>_..., MM_<tag>_...
        self.keytip = keytip
        self.modules = modules  # the modules (Module of StartupSuite.csv) of its commands
        self.context = context  # its ContextMenus.csv
        self.complete = complete  # every main command of its modules on it (warned otherwise)


def targets():
    """Return the tabs to build: the host, its AggioDevs tab, then each module with a ribbon."""
    out = [
        Target(
            '',
            HERE,
            TEMPLATE,
            'DYNALISP',
            'AggioCad',
            'DYL',
            'AG',
            {'AggioCad'},
            os.path.join(HERE, 'ContextMenus.csv'),
        ),
        Target(
            'AggioDevs',
            os.path.join(HERE, 'AggioDevs'),
            os.path.join(REPO, 'Contents', 'Resources', 'AggioDevs.cuix'),
            'AGGIODEVS',
            'AggioDevs',
            'AGGIODEVS',
            'AD',
            {'AggioCad'},
            complete=False,
        ),
    ]
    for m in sorted(os.listdir(MODULES_DIR)) if os.path.isdir(MODULES_DIR) else []:
        man = os.path.join(MODULES_DIR, m, 'Module.csv')
        if not os.path.exists(man):
            continue
        keys = {(r.get('Key') or '').strip(): (r.get('Value') or '').strip() for r in read_csv(man)}
        if not keys.get('Ribbon'):
            continue
        group = re.sub(r'[^A-Z0-9]', '', os.path.splitext(keys['Ribbon'])[0].upper())
        out.append(
            Target(
                m,
                os.path.join(MODULES_DIR, m, 'Ribbon'),
                os.path.join(MODULES_DIR, m, keys['Ribbon']),
                group,
                keys.get('Title') or m,
                group,
                (keys.get('Prefix') or m)[:2].upper(),
                {m},
            )
        )
    return out


# The tab being built (use):
T = None
LAYOUT = CONTEXT = CUIX = MENUGROUP = TAB = None


def use(target):
    """Make target the tab being built: its files and names in the globals of this script."""
    global T, LAYOUT, CONTEXT, CUIX, MENUGROUP, TAB
    T = target
    LAYOUT = os.path.join(target.src, 'Ribbon.csv')
    CONTEXT = target.context
    CUIX, MENUGROUP, TAB = target.cuix, target.menugroup, target.tab


# The main commands that open a tab of the Gallery or of the Manager: no button of their own,
# the Gallery and Manager buttons open them (Samuel, 2026-12-08):
IN_GALLERY_MANAGER = {'AGL-QUICKDRAW', 'AGL-QUICKSHAPE', 'AGL-MATERIALS', 'AGL-HATCHPRESETS'}
REV = '<ModifiedRev MajorVersion="24" MinorVersion="1" UserVersion="1" />'
WARNING = """<!--
Warning! This file is written by Installer\\Ribbon\\BuildRibbon.py of DynALisp.
Do not edit it in the Customize User Interface dialog: edit Ribbon.csv or
RibbonIcons.py, then run BuildRibbon.py again.
-->"""
GENERATED = {
    'MenuGroup.cui',
    'RibbonRoot.cui',
    'PopMenuRoot.cui',
    '[Content_Types].xml',
    '_rels/.rels',
    'Menu_Package_Info.xml',
}


def read_csv(path):
    """Return the rows of a CSV file divided by semicolons, as dictionaries."""
    with open(path, encoding='utf-8-sig', newline='') as f:
        return list(csv.DictReader(f, delimiter=';'))


def suite_commands():
    """Return {COMMAND: row} of StartupSuite.csv and {file: [COMMAND...]} in file order."""
    cmds, files = {}, {}
    for r in read_csv(SUITE):
        c = (r.get('Command') or '').upper()
        if not c.startswith('C:'):
            continue
        c = c[2:]
        cmds[c] = r
        files.setdefault(r.get('File') or '', []).append(c)
    return cmds, files


def children_of(cmd, pats, cmds, files):
    """Return the children of cmd matching the patterns pats (*: all), in the suite order."""
    if not pats or cmd not in cmds:
        return []
    kids = [c for c in files.get(cmds[cmd].get('File') or '', []) if c.startswith('PST-')]
    pats = [p.strip().upper() for p in pats.split('|') if p.strip()]
    return [c for c in kids if any(fnmatch.fnmatchcase(c, p) for p in pats)]


def short_names(names):
    """Return the names of the children without the words they all start with (Quick Draw)."""
    if len(names) < 2:
        return names
    words = [n.split(' ') for n in names]
    k = 0
    while all(len(w) > k + 1 and w[k] == words[0][k] for w in words):
        k += 1
    return [' '.join(w[k:]) for w in words]


def two_lines(text):
    """Return the label of a large button on two lines, cut at the space nearest the middle."""
    sp = [i for i, ch in enumerate(text) if ch == ' ']
    if not sp:
        return text
    i = min(sp, key=lambda i: abs(i - len(text) / 2))
    return text[:i] + '\r' + text[i + 1 :]


def attr(s):
    """Return s escaped for an XML attribute, its line breaks kept."""
    return escape(s, {'"': '&quot;', '\r': '&#xD;'})


def image_name(cmd, size):
    """Return the name of the image of cmd at size pixels in the CUIx (AGL_QUICKDRAW_16.png)."""
    return re.sub(r'[^A-Z0-9]', '_', cmd.upper()) + f'_{size}.png'


class Builder:
    """The parts of a CUIx as they are built: its macros, images, buttons and translations."""

    def __init__(self):
        """Start a tab with no macro, image or button yet."""
        self.n = 0
        self.macros = []  # MenuMacro XML
        self.macro_ids = {}  # command -> macro UID
        self.images = {}  # file name -> PNG bytes
        self.warnings = []
        self.buttons = set()  # the UIDs of the command buttons
        self.tr = {}  # lang -> [(UID, macro, English text, text, tooltip title, tooltip)]
        self.macro_cmd = {}  # command -> the text of its macro, without ^C^C
        self.tr_desc = {}  # lang -> {command: tooltip}

    def uid(self, kind='RBN'):
        """Return a new UID of kind for the tab (RBN_DYL_0001)."""
        self.n += 1
        return f'{kind}_{T.tag}_{self.n:04d}'

    def icon(self, cmd, parent=None):
        """Return the image names (small, large) of cmd: its icon, its parent's or a placeholder."""
        own = cmd if RibbonIcons.render(cmd, 16) is not None else None
        src = own or (parent if parent and RibbonIcons.render(parent, 16) is not None else None)
        if not src:
            self.warnings.append(
                f'No icon for {cmd}: a placeholder is used (add it to RibbonIcons.py).'
            )
            src = cmd
        names = []
        for size in (16, 32):
            name = image_name(src, size)
            if name not in self.images:
                im = RibbonIcons.render(src, size) or placeholder(src, size)
                buf = io.BytesIO()
                im.save(buf, 'PNG', optimize=True)
                self.images[name] = buf.getvalue()
            names.append(name)
        return names

    def macro(self, cmd, name, desc, parent=None, command=None, cancel=True):
        """Return the UID of the macro running cmd, made once.

        command is the text command when cmd is only its key; cancel puts ^C^C first (ends the
        command running; a context menu keeps the selection).
        """
        if cmd in self.macro_ids:
            return self.macro_ids[cmd]
        uid = f'MM_{T.tag}_' + re.sub(r'[^A-Z0-9]', '_', cmd.upper())
        self.macro_cmd[cmd] = command or cmd
        small, large = self.icon(cmd, parent)
        self.macros.append(
            '\n'.join(
                [
                    f'    <MenuMacro UID="{uid}">',
                    '      <Macro type="Any">',
                    '        <Revision MajorVersion="16" MinorVersion="2" UserVersion="1" />',
                    '        ' + REV,
                    '        <Name xlate="true" UID="{}">{}</Name>'.format(
                        self.uid('XLS'), escape(name)
                    ),
                    '        <Command>{}{}</Command>'.format(
                        '^C^C' if cancel else '', escape(command or cmd)
                    ),
                    '        <HelpString xlate="true" UID="{}">{}</HelpString>'.format(
                        self.uid('XLS'), escape(desc)
                    ),
                    f'        <SmallImage Name="{small}" />',
                    f'        <LargeImage Name="{large}" />',
                    '        <CLICommand xlate="true" UID="{}">{}</CLICommand>'.format(
                        self.uid('XLS'), escape(parent if command else cmd)
                    ),
                    '      </Macro>',
                    '    </MenuMacro>',
                ]
            )
        )
        self.macro_ids[cmd] = uid
        return uid

    def button(self, cmd, text, title, style, ind, tr=None):
        r"""Return the XML of a command button.

        The first button of a command has the UID RBN_DYL_CMD_<command>, so that the ribbon plugin
        finds it (Plugin\PhaseCombos.cs adds its drop-downs after the Layer Phase button).
        tr: {lang: (label, title)}, its text in the other languages (see translations).
        """
        sp = ' ' * ind
        uid = f'RBN_{T.tag}_CMD_' + re.sub(r'[^A-Z0-9]', '_', cmd.upper())
        if uid in self.buttons:
            uid = self.uid()
        self.buttons.add(uid)
        for lang, (label, ttl) in (tr or {}).items():
            desc = self.tr_desc.get(lang, {})
            self.tr.setdefault(lang, []).append(
                (
                    uid,
                    self.macro_cmd.get(cmd, ''),
                    text,
                    label,
                    ttl,
                    desc.get(cmd) or desc.get(cmd.split('=')[0], ''),
                )
            )
        return '\n'.join(
            [
                sp + f'<RibbonCommandButton UID="{uid}" Id="AcRibbonCommandButton" '
                f'Text="{attr(text)}" ButtonStyle="{style}" '
                f'MenuMacroID="{self.macro_ids[cmd]}" KeyTip="">',
                sp
                + '  <TooltipTitle xlate="true" UID="{}">{}</TooltipTitle>'.format(
                    self.uid('XLS'), escape(title)
                ),
                sp + '  ' + REV,
                sp + '</RibbonCommandButton>',
            ]
        )

    def separator(self, ind):
        """Return the XML of a dividing line between buttons."""
        sp = ' ' * ind
        return '\n'.join(
            [
                sp + f'<RibbonSeparator UID="{self.uid()}" Id="AcRibbonSeparator" '
                f'SeparatorStyle="Line">',
                sp + '  ' + REV,
                sp + '</RibbonSeparator>',
            ]
        )

    def item(self, it, large, ind):
        """Return the XML of a button of the panel: a command button, or a split button.

        The split button follows the item picked last (the main command first): its face shows the
        image of that item's macro. A split button that does not follow shows its own SmallImage /
        LargeImage, which AutoCAD reads only from its resources, never from the images stored in a
        partial CUIx (its face would have no icon).
        """
        if it.get('sep'):
            return self.separator(ind)
        style = 'LargeWithText' if large else 'SmallWithText'
        text = two_lines(it['name']) if large else it['name']
        tr = {lang: (t['name'], t['name']) for lang, t in it.get('tr', {}).items()}
        if not it['kids']:
            return self.button(it['cmd'], text, it['name'], style, ind, tr)
        sp = ' ' * ind
        # The items of a variable (@): the button keeps its name (their icon is the same)
        # and runs the item picked last; no main command above them:
        static = it.get('static')
        split = self.uid()
        for lang, (label, _) in tr.items():
            self.tr.setdefault(lang, []).append((split, '', text, label, '', ''))
        out = [
            sp
            + '<RibbonSplitButton UID="{}" Id="AcRibbonSplitButton" Text="{}" KeyTip="" '
            'SmallImage="" LargeImage="" Behavior="{}" ListStyle="IconText" ButtonStyle="{}" '
            'Grouping="false">'.format(
                split, attr(text), 'SplitFollowStaticText' if static else 'SplitFollow', style
            ),
            sp + '  ' + REV,
        ]
        if not static:
            out += [
                self.button(it['cmd'], text, it['name'], style, ind + 2, tr),
                self.separator(ind + 2),
            ]
        for n, (kid, label, title) in enumerate(it['kids']):
            ktr = {lang: (t['kids'][n][0], t['kids'][n][1]) for lang, t in it.get('tr', {}).items()}
            out.append(self.button(kid, label, title, 'SmallWithText', ind + 2, ktr))
        out.append(sp + '</RibbonSplitButton>')
        return '\n'.join(out)

    def panel(self, name, items, tr=None):
        """Return the XML of a panel and of its buttons; tr: its title in other languages."""
        uid = f'RBN_{T.tag}_PANEL_' + re.sub(r'[^A-Z0-9]', '_', name.upper())
        for lang, title in (tr or {}).items():
            self.tr.setdefault(lang, []).append((uid, '', name, title, '', ''))
        out = [
            f'    <RibbonPanelSource UID="{uid}" Text="{attr(name)}" HiddenInEditor="false">',
            '      ' + REV,
            '      <Name xlate="true" UID="{}">{} - {}</Name>'.format(
                self.uid('XLS'), TAB, escape(name)
            ),
            f'      <RibbonRow UID="{self.uid()}">',
            '        ' + REV,
        ]
        main = [it for it in items if not it['stack'].startswith('>')]
        slide = [it for it in items if it['stack'].startswith('>')]
        i = 0
        items = main
        while i < len(items):
            it = items[i]
            if not it['stack'] or it.get('sep'):
                out.append(self.item(it, True, 8))
                i += 1
                continue
            stack = [it]
            i += 1
            while i < len(items) and items[i]['stack'] == it['stack'] and len(stack) < 3:
                stack.append(items[i])
                i += 1
            out += [f'        <RibbonRowPanel UID="{self.uid()}">', '          ' + REV]
            for s in stack:
                out += [
                    f'          <RibbonRow UID="{self.uid()}">',
                    '            ' + REV,
                    self.item(s, False, 12),
                    '          </RibbonRow>',
                ]
            out.append('        </RibbonRowPanel>')
        out.append('      </RibbonRow>')
        # the slide-out: a row per stack, under the panel break
        if slide:
            out += [
                f'      <RibbonPanelBreak UID="{self.uid()}" Id="AcRibbonPanelBreak">',
                '        ' + REV,
                '      </RibbonPanelBreak>',
            ]
            rows = []
            for it in slide:
                if not rows or rows[-1][0] != it['stack']:
                    rows.append((it['stack'], []))
                rows[-1][1].append(it)
            for _, its in rows:
                out += [f'      <RibbonRow UID="{self.uid()}">', '        ' + REV]
                out += [self.item(it, False, 8) for it in its]
                out.append('      </RibbonRow>')
        out.append('    </RibbonPanelSource>')
        return uid, '\n'.join(out)


def translations():
    """Return {lang: {key: (name, tooltip)}} of each Ribbon.<lang>.csv of the tab.

    The files are beside the Ribbon.csv of the tab. Key: a command (AGL-QUICKDRAW,
    PST-DRAWINGSCALE1-100), an item of a variable (AGL-GALLERY=Section) or Panel:<title>. Name: the
    label of the button (for a command whose label is set by the Name of Ribbon.csv, that label:
    Quick Draw Manager), the full name of a child (its label is made the same way as in English,
    see short_names), the label of an item of a variable; tooltip: its description.
    """
    out = {}
    for f in sorted(os.listdir(T.src)):
        m = re.match(r'Ribbon\.([a-z]{2})\.csv$', f)
        if m:
            out[m.group(1)] = {
                (r.get('Key') or '').strip(): (
                    (r.get('Name') or '').strip(),
                    (r.get('Description') or '').strip(),
                )
                for r in read_csv(os.path.join(T.src, f))
                if (r.get('Key') or '').strip()
            }
    return out


def item_translations(cmd, name, kids, static, langs, b):
    """Return {lang: {'name': label, 'kids': [(label, title)...]}} of a button.

    The labels of the button and of its children; the English text where a translation is
    missing (with a warning).
    """
    out = {}
    for lang, table in langs.items():

        def get(key, en, table=table, lang=lang):
            t = table.get(key)
            if not t or not t[0]:
                b.warnings.append(f'No {lang} name for {key} in Ribbon.{lang}.csv.')
                return en
            return t[0]

        if static:
            labels = [get(k, lbl) for k, lbl, _ in kids]
            titles = [
                ('%s : %s' if lang == 'fr' else '%s: %s') % (get(cmd, name), short)
                for short in labels
            ]
        else:
            titles = [get(k, title) for k, _, title in kids]
            labels = short_names(titles)
        out[lang] = {'name': get(cmd, name), 'kids': list(zip(labels, titles, strict=True))}
    return out


def write_translations(b):
    r"""Write <CUIx name>.Ribbon.<lang>.csv beside the CUIx; return the files written.

    The file (Contents\Resources\AggioCad.Ribbon.fr.csv) is read by the ribbon plugin
    (Plugin\Translations.cs): the text of each item of the tab in that language, by its UID.
    Columns: Id;Macro;English;Text;Title;Description: its UID, its macro without ^C^C and its
    English label (to find it when AutoCAD does not give it its UID), then its label, the title and
    the text of its tooltip in that language. The first row is the tab (RBN_<tag>_TAB), by which the
    plugin finds the tab of the file.
    """
    done = []
    for lang, rows in b.tr.items():
        path = os.path.splitext(CUIX)[0] + f'.Ribbon.{lang}.csv'
        rows = [(f'RBN_{T.tag}_TAB', '', TAB, b.tab_tr.get(lang, TAB), '', '')] + rows
        text = 'Id;Macro;English;Text;Title;Description\r\n' + ''.join(
            '{};{};{};{};{};{}\r\n'.format(
                *tuple(v.replace(';', ',').replace('\r', ' ').replace('\n', ' ') for v in row)
            )
            for row in rows
        )
        old = None
        if os.path.exists(path):
            with open(path, encoding='utf-8-sig') as f:
                old = f.read()
        if old != text.replace('\r\n', '\n'):
            with open(path, 'w', encoding='utf-8-sig', newline='') as f:
                f.write(text)
            done.append(os.path.basename(path))
    return done


def placeholder(cmd, size):
    """Draw a grey tile with the first letter of the command, for one without an icon."""
    c = RibbonIcons.Ic(size)
    c.rect(2, 2, 30, 30, RibbonIcons.GRAY_L, RibbonIcons.INK, r=4)
    c.text(16, 16.5, cmd.split('-')[-1][:1], 18, RibbonIcons.INK)
    return c.result()


def part_xml(root):
    """Return the XML of a part of the CUIx: its declaration, the warning, CRLF line ends."""
    return (
        '<?xml version="1.0"?>\r\n'
        + WARNING.replace('\n', '\r\n')
        + '\r\n'
        + root.replace('\n', '\r\n')
        + '\r\n'
    )


def build():
    """Build the tab: return its menu group, ribbon and pop menus XML and the Builder."""
    cmds, files = suite_commands()
    b = Builder()
    langs = translations()
    for lang, table in langs.items():
        b.tr_desc[lang] = {k: v[1] for k, v in table.items() if v[1]}
    panels = []  # (name, [items])
    for r in read_csv(LAYOUT):
        cmd = (r.get('Command') or '').strip().upper()
        if not cmd:
            continue
        panel = (r.get('Panel') or '').strip() or 'AggioCad'
        if cmd == '|':
            # a dividing line (not stacked: it ends the stack before it)
            if panels and panels[-1][0] == panel:
                panels[-1][1].append(
                    {
                        'cmd': cmd,
                        'sep': True,
                        'stack': '>' if (r.get('Stack') or '').strip().startswith('>') else '',
                    }
                )
            continue
        row = cmds.get(cmd, {})
        name = (r.get('Name') or '').strip() or row.get('Name') or ''
        desc = (r.get('Description') or '').strip() or row.get('Description') or ''
        if not name:
            b.warnings.append(
                f'{cmd} is not in StartupSuite.csv and has no Name in Ribbon.csv: skipped.'
            )
            continue
        b.macro(cmd, name, desc, cancel=(r.get('Selection') or '').strip() != '1')
        spec = (r.get('Children') or '').strip()
        items = []
        if spec.startswith('@') and '=' in spec:
            # @<variable>=<value>|...: each item sets the variable, then runs the command:
            var, vals = spec[1:].split('=', 1)
            for v in [v.strip() for v in vals.split('|') if v.strip()]:
                key = f'{cmd}={v}'
                b.macro(
                    key,
                    f'{name}: {v}',
                    desc,
                    cmd,
                    f'(setq {var.strip()} "{v}") {cmd}',
                )
                items.append((key, v, f'{name}: {v}'))
        else:
            kids = children_of(cmd, spec, cmds, files)
            labels = short_names([cmds[k].get('Name') or k for k in kids])
            for k, label in zip(kids, labels, strict=True):
                b.macro(k, cmds[k].get('Name') or k, cmds[k].get('Description') or '', cmd)
                items.append((k, label, cmds[k].get('Name') or k))
        if not panels or panels[-1][0] != panel:
            if any(p[0] == panel for p in panels):
                b.warnings.append(f'The rows of panel {panel} are not together in Ribbon.csv.')
            panels.append((panel, []))
        panels[-1][1].append(
            {
                'cmd': cmd,
                'name': name,
                'stack': (r.get('Stack') or '').strip(),
                'kids': items,
                'static': spec.startswith('@'),
                'tr': item_translations(cmd, name, items, spec.startswith('@'), langs, b),
            }
        )

    # main commands of the module that are not on the ribbon (but those of a window of the
    # Gallery or the Manager, opened by their two buttons):
    on = {it['cmd'] for _, its in panels for it in its} | IN_GALLERY_MANAGER
    for c, r in cmds.items() if T.complete else []:
        if c.startswith(('AGL-', 'DYL-')) and (r.get('Module') or '') in T.modules and c not in on:
            b.warnings.append(
                '{} ({}) is not on the ribbon: add it to Ribbon.csv.'.format(c, r.get('Name'))
            )

    b.panel_tr = {}  # lang -> {panel: title}
    b.tab_tr = {
        lang: (table.get('Tab:' + TAB) or (TAB, ''))[0] or TAB for lang, table in langs.items()
    }
    for lang, table in langs.items():
        b.panel_tr[lang] = {}
        for name, _ in panels:
            t = table.get('Panel:' + name)
            if not t:
                b.warnings.append(f'No {lang} title for the panel {name} in Ribbon.{lang}.csv.')
            b.panel_tr[lang][name] = t[0] if t else name
    srcs = [
        b.panel(name, items, {lang: b.panel_tr[lang][name] for lang in langs})
        for name, items in panels
    ]
    pre = f'RBN_{T.tag}_PANEL_'
    refs = [
        f'      <RibbonPanelSourceReference UID="RBN_{T.tag}_REF_{uid[len(pre) :]}" '
        f'PanelId="{uid}" ResizeStyle="Default">\n'
        f'        {REV}\n      </RibbonPanelSourceReference>'
        for uid, _ in srcs
    ]
    ribbon = '\n'.join(
        [
            '<RibbonRoot>',
            '  <RibbonPanelSourceCollection xmlns:xsd="http://www.w3.org/2001/XMLSchema" '
            'xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">',
        ]
        + [x for _, x in srcs]
        + [
            '  </RibbonPanelSourceCollection>',
            '  <RibbonTabSourceCollection>',
            # WorkspaceBehavior: the tab of a partial CUIx is added to the workspaces of the
            # main CUIx (without it, it is never shown nor offered in Show Tabs):
            f'    <RibbonTabSource Text="{TAB}" UID="RBN_{T.tag}_TAB" KeyTip="{T.keytip}" '
            f'WorkspaceBehavior="MergeOrAddTab">',
            '      ' + REV,
            f'      <Name xlate="true" UID="XLS_{T.tag}_TAB">{TAB}</Name>',
        ]
        + refs
        + ['    </RibbonTabSource>', '  </RibbonTabSourceCollection>', '</RibbonRoot>']
    )
    popmenus = context_menus(b, cmds)
    menugroup = '\n'.join(
        [
            '<MenuGroup xmlns:xsd="http://www.w3.org/2001/XMLSchema" '
            'xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" '
            f'Name="{MENUGROUP}" DisplayName="{MENUGROUP}">',
            '  <MacroGroup Name="%s">' % ('DynALisp' if not T.key else TAB),
        ]
        + b.macros
        + ['  </MacroGroup>', '</MenuGroup>']
    )
    b.panels, b.cmds = panels, cmds
    return part_xml(menugroup), part_xml(ribbon), part_xml(popmenus), b


def context_menus(b, cmds):
    """Return PopMenuRoot.cui: a menu per alias of ContextMenus.csv, with its commands."""
    menus = []  # (alias, [(macro uid, name)])
    for r in read_csv(CONTEXT) if CONTEXT and os.path.exists(CONTEXT) else []:
        alias = (r.get('Menu') or '').strip().upper()
        cmd = (r.get('Command') or '').strip().upper()
        if not alias or not cmd:
            continue
        row = cmds.get(cmd, {})
        name = (r.get('Name') or '').strip() or row.get('Name') or ''
        if not name:
            b.warnings.append(
                f'{cmd} (context menu {alias}) is not in StartupSuite.csv and has no Name: skipped.'
            )
            continue
        uid = b.macro('CTX-' + cmd, name, row.get('Description') or '', cmd, cmd, cancel=False)
        if not menus or menus[-1][0] != alias:
            menus.append((alias, []))
        menus[-1][1].append((uid, name))
    out = [
        '<PopMenuRoot xmlns:xsd="http://www.w3.org/2001/XMLSchema" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">'
    ]
    # Each context menu has a POPnnn alias first (500 and over: the context menus, as those of
    # acad.cuix: POP507 + OBJECT_MTEXT), then its object alias; without it AutoCAD crashed on
    # the right click (to confirm, see ContextMenus.csv):
    for n, (alias, items) in enumerate(menus):
        out += [
            '  <PopMenu hasDiesel="false" UID="PM_{}_{}">'.format(
                T.tag, re.sub(r'[^A-Z0-9]', '_', alias)
            ),
            '    ' + REV,
            f'    <Alias>POP{900 + n}</Alias>',
            f'    <Alias>{escape(alias)}</Alias>',
            '    <Name xlate="true" UID="{}">{} - {}</Name>'.format(
                b.uid('XLS'), TAB, escape(alias)
            ),
        ]
        for uid, name in items:
            out += [
                '    <PopMenuItem IsSeparator="false" hasDiesel="false" UID="{}">'.format(
                    b.uid('PMI')
                ),
                '      ' + REV,
                '      <NameRef UID="{}" xlate="true">{}</NameRef>'.format(
                    b.uid('XLS'), escape(name)
                ),
                '      <MenuItem>',
                f'        <MacroRef MenuMacroID="{uid}" />',
                '      </MenuItem>',
                '    </PopMenuItem>',
            ]
        out.append('  </PopMenu>')
    out.append('</PopMenuRoot>')
    return '\n'.join(out)


def write_cuix(menugroup, ribbon, popmenus, images):
    """Write the CUIx of the tab, a zip of its parts, its images and their lists.

    The parts without command come from the CUIx, else from AggioCad.cuix, their UIDs
    (BGU_241_..., blank button groups) made its own so that two CUIx loaded never share one.
    """
    own = os.path.exists(CUIX)
    old = zipfile.ZipFile(CUIX if own else TEMPLATE)
    keep = [
        (i.filename, old.read(i.filename))
        for i in old.infolist()
        if i.filename not in GENERATED and i.filename.endswith('.cui')
    ]
    old.close()
    if not own:
        keep = [
            (n, re.sub(rb'UID="([A-Z]+)_241_', (f'UID="\\1_{T.tag}_').encode(), d)) for n, d in keep
        ]
    parts = keep + [
        ('MenuGroup.cui', menugroup.encode('utf-8')),
        ('RibbonRoot.cui', ribbon.encode('utf-8')),
        ('PopMenuRoot.cui', popmenus.encode('utf-8')),
    ]
    parts.sort(key=lambda p: p[0].lower())
    imgs = sorted(images.items())
    bom = '﻿'
    ctypes = (
        bom + '<?xml version="1.0" encoding="utf-8"?>'
        '<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">'
        '<Default Extension="cui" ContentType="text/xml" />'
        '<Default Extension="rels" '
        'ContentType="application/vnd.openxmlformats-package.relationships+xml" />'
        '<Default Extension="png" ContentType="image/png" />'
        '<Default Extension="xml" ContentType="text/xml" /></Types>'
    )
    rels = [
        bom
        + '<?xml version="1.0" encoding="utf-8"?><Relationships xmlns="http://schemas.openxmlformats.org/'
        'package/2006/relationships">'
    ]
    for i, (n, _) in enumerate(parts):
        rels.append(
            f'<Relationship Type="CUI" Target="/{n}" Id="R{0xD71A000000000000 + i:016x}" />'
        )
    for i, (n, _) in enumerate(imgs):
        rels.append(
            f'<Relationship Type="Image" Target="/{n}" Id="R{0xD71B000000000000 + i:016x}" />'
        )
    rels.append('</Relationships>')
    now = datetime.datetime.now().astimezone().isoformat(timespec='microseconds')
    info = [bom + '<?xml version="1.0" encoding="utf-8"?>', '<MenuPackageParts>']
    for n, _ in parts + imgs:
        info.append(f'  <PartData PartData_Name="/{n}" PartData_Modified="{now}" />')
    info += [
        f'  <PartData PartData_Name="/VirtualMNRRoot" PartData_Modified="{now}" />',
        f'  <PartData PartData_Name="/Menu_Package_Info.xml" PartData_Modified="{now}" />',
        '</MenuPackageParts>',
    ]
    tmp = CUIX + '.tmp'
    with zipfile.ZipFile(tmp, 'w', zipfile.ZIP_DEFLATED) as z:
        z.writestr('[Content_Types].xml', ctypes.encode('utf-8'))
        z.writestr('_rels/.rels', ''.join(rels).encode('utf-8'))
        for n, data in parts:
            z.writestr(n, data)
        for n, data in imgs:
            z.writestr(n, data)
        z.writestr('Menu_Package_Info.xml', '\r\n'.join(info).encode('utf-8'))
    os.replace(tmp, CUIX)


def icon_sheet(path):
    """Draw every icon at 32 and 16 px on the light and dark ribbon backgrounds, to path."""
    from PIL import Image, ImageDraw

    names = list(RibbonIcons.ICONS)
    cols, cw, ch = 8, 150, 64
    im = Image.new(
        'RGBA', (cols * cw, ((len(names) + cols - 1) // cols) * ch), (255, 255, 255, 255)
    )
    d = ImageDraw.Draw(im)
    for i, n in enumerate(names):
        x, y = (i % cols) * cw, (i // cols) * ch
        for j, bg in enumerate([(245, 245, 245, 255), (59, 68, 83, 255)]):
            d.rectangle((x + j * 56, y, x + j * 56 + 55, y + 40), fill=bg)
            im.alpha_composite(RibbonIcons.render(n, 32), (x + j * 56 + 3, y + 4))
            im.alpha_composite(RibbonIcons.render(n, 16), (x + j * 56 + 37, y + 4))
        d.text((x + 2, y + 44), n[:24], fill=(0, 0, 0, 255))
    im.save(path)
    print('Icons:', path)


def main():
    """Write each tab, its translations and the pictures of its docs page."""
    parser = argparse.ArgumentParser(
        description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter
    )
    parser.add_argument('--sheet', metavar='PNG', help='draw every icon on one sheet, nothing else')
    parser.add_argument(
        '--pictures', action='store_true', help='draw the pictures of the docs page only'
    )
    args = parser.parse_args()
    if args.sheet:
        icon_sheet(args.sheet)
        return
    for target in targets():
        use(target)
        menugroup, ribbon, popmenus, b = build()
        if not args.pictures:
            write_cuix(menugroup, ribbon, popmenus, b.images)
        for w in b.warnings:
            print('Warning:', w)
        if not args.pictures:
            print(
                f'Wrote {os.path.relpath(CUIX, REPO)}: {len(b.macro_ids)} commands, '
                f'{len(b.images)} images.'
            )
            done = write_translations(b)
            print('Translations: %s' % (', '.join(done) if done else 'no change'))
        done = RibbonPanels.write(b.panels, b.cmds, b.panel_tr, target.key, TAB)
        print('Docs pictures: %s' % (', '.join(done) if done else 'no change'))


if __name__ == '__main__':
    main()
