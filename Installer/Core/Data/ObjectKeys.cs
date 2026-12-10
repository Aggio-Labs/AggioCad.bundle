// ObjectKeys.cs - DynALisp.Core.Data: the layer keys of the kinds of objects (Auto layer keys)
// Copyright (C) 2026  Samuel Martineau
//
// This program is free software: you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// (at your option) any later version.
//
// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU General Public License for more details.
//
// You should have received a copy of the GNU General Public License
// along with this program.  If not, see <https://www.gnu.org/licenses/>.
//
// The kinds of objects of Auto layer keys and the key of each (ObjectLayerKeys.csv), as
// Remote\Dyl-LayerKey.lsp gives them (*olk:objects*, Remote>>Agl:ObjectKeysRead,
// Remote>>Agl:ObjectKeysKind), for the reactor in C#. Checked by the witness (Reactors.txt).

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace DynALisp.Core.Data
{
    public static class ObjectKeys
    {
        public static readonly string[] Header = { "Object", "Key" };

        // *olk:objects*: (id label types commands key): the entity types (wcmatch of the DXF
        // names), the commands that make them (null: any) and the default key. The first kind
        // that matches an object is its kind:
        public static readonly string[][] Objects =
        {
            new[] { "Dimension", "Dimensions", "DIMENSION,ARC_DIMENSION,LARGE_RADIAL_DIMENSION", null, "DIMLINE" },
            new[] { "Tolerance", "Geometric tolerances", "TOLERANCE", null, "DIMLINE" },
            new[] { "Leader", "Leaders", "LEADER", null, "ANNOBJ" },
            new[] { "Multileader", "Multileaders", "MULTILEADER", null, "ANNOBJ" },
            new[] { "Text", "Text", "TEXT", null, "ANNOBJ" },
            new[] { "Mtext", "Mtext", "MTEXT", null, "ANNOBJ" },
            new[] { "Table", "Tables", "ACAD_TABLE", null, "SCHEDOBJ" },
            new[] { "RevisionCloud", "Revision clouds", "LWPOLYLINE,POLYLINE", "REVCLOUD", "ANNREV" },
            new[] { "Hatch", "Hatches", "HATCH", null, "HATCH" },
            new[] { "Wipeout", "Wipeouts", "WIPEOUT", null, "ANNMASK" },
            new[] { "Viewport", "Viewports", "VIEWPORT", null, "VIEWPORT" },
            new[] { "Image", "Raster images", "IMAGE", null, "" },
        };

        // *olk:skip*: the commands whose new objects are left on their layer:
        public const string Skip = "COPY,MIRROR,ARRAY*,-ARRAY*,OFFSET,ROTATE,SCALE,MOVE,STRETCH,GRIP_*,COPYCLIP,CUTCLIP,COPYBASE,INSERT,-INSERT,CLASSICINSERT,XATTACH,XREF,-XREF,IMAGEATTACH,BLOCK,-BLOCK,WBLOCK,ATTSYNC,BATTMAN,DIMDISASSOCIATE,DIMREASSOCIATE,DIMBREAK,DIMSPACE,TXT2MTXT,TEXTALIGN,MLEADERCOLLECT,MLEADERALIGN,COPYM,LAYOUT,-LAYOUT,LAYOUTWIZARD,MVSETUP,CHSPACE,MATCHPROP,PURGE,-PURGE,UNDO,U";

        // (Remote>>Agl:ObjectKeysSkip): Skip and those of auto-phase (Phases.Skip):
        public static string SkipAll() => Skip + "," + Phases.Skip;

        // *olk:file*: the default file (read from its user copy when there is one):
        public static string File(Bundle b) => Path.Combine(b.Res, "ObjectLayerKeys.csv");

        // The keys of the kinds ((id key) ...) of rows (Remote>>Dyl:CsvRead of the file, 2 cells
        // each), in the order of Objects: the key of its first row (in capitals), else its default:
        public static List<string[]> Of(IEnumerable<string[]> rows)
        {
            var keys = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var x in rows)
            {
                string id = Lisp.StrCase(Lisp.Nth(x, 0));
                if (id != null && !keys.ContainsKey(id)) keys[id] = Lisp.StrCase(Lisp.Nth(x, 1));
            }
            return Objects.Select(o => new[] { o[0], keys.TryGetValue(Lisp.StrCase(o[0]), out var k) ? k : o[4] }).ToList();
        }

        // (Remote>>Agl:ObjectKeysRead): the keys of the kinds of the file of b:
        public static List<string[]> Read(Bundle b) => Of(b.Rows(b.UserFile(File(b)), 2));

        // (Remote>>Agl:ObjectKeysKind typ cmd): the kind of an object of the DXF type typ made
        // by the command cmd (both in capitals), null when none:
        public static string[] Kind(string typ, string cmd) =>
            Objects.FirstOrDefault(o => Lisp.Wcmatch(typ, o[2]) && (o[3] == null || Lisp.Wcmatch(cmd, o[3])));
    }
}
