// Bundle.cs - AggioCad.Core.Data: the folders of DynALisp and the user copies of its files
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
// The folders the data files are read from, as the Lisp side names them:
//   Contents   *agl:contents  DynALisp.bundle\Contents, the defaults (in git)
//   User       *agl:user      DynALisp.bundle\User, the user's copies (out of git)
//   Res        *agl:res       Contents\Resources\Res, the data files of the host
//   Resources  *agl:resources       Contents\Resources, the files of the core (Aliases.csv)
// A file under Contents is read from its copy at the same path under User when there is one
// (Agl:UserFile of AggioCad.mnl), else from the copy made before its default moved (Moved,
// *agl:moved*), and always written at the same path (Agl:UserFileW). The files are read
// through the store of the session (Store.cs), and written as Agl:LM:writecsv writes them
// (Csv.WriteFile), with the list separator of Windows and the ANSI code page the plugin gives.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace AggioCad.Core.Data
{
    public sealed class Bundle
    {
        /// <summary>
        /// (*agl:moved*) The folders of defaults that moved, (new, former) under Contents: a user
        /// copy made before keeps its former path, read while the new one has none. The data
        /// files of the host left the Dynalisp module:
        /// </summary>
        public static readonly (string New, string Former)[] Moved =
        {
            (@"\Resources\Res\", @"\Modules\Dynalisp\Res\"),
        };

        public readonly string Contents;
        public readonly string User;
        public readonly string Res;
        public readonly string Resources;
        public readonly string Sep;
        public readonly Encoding Enc;
        public readonly Store Store;

        /// <summary>
        /// The presets read (Presets.Read), dropped by each write:
        /// </summary>
        internal readonly Dictionary<string, object> Reads = new Dictionary<string, object>(StringComparer.Ordinal);

        /// <summary>
        /// The bundle whose Contents folder is contents (its User folder beside it):
        /// </summary>
        public Bundle(string contents, string sep, Encoding enc, Store store)
        {
            Contents = Path.GetFullPath(contents).TrimEnd('\\', '/');
            User = Path.Combine(Path.GetDirectoryName(Contents), "User");
            Res = Path.Combine(Contents, "Resources", "Res");
            Resources = Path.Combine(Contents, "Resources");
            Sep = string.IsNullOrEmpty(sep) ? "," : sep;
            Enc = enc;
            Store = store ?? new Store(enc);
        }

        /// <summary>
        /// The files written by DynALisp in the session (Agl:CsvWrite counts them in
        /// *agl:datawrites*): what is made from them is made again after a write:
        /// </summary>
        public int Writes { get; private set; }

        /// <summary>
        /// The date and size of the file at path ("" when it does not exist), for what is kept
        /// while none of its files changed:
        /// </summary>
        public static string Stamp(string path)
        {
            var fi = new FileInfo(path);
            return fi.Exists ? fi.LastWriteTimeUtc.Ticks + ":" + fi.Length : "";
        }

        /// <summary>
        /// (Agl:UserPath path): the user copy of a path under Contents (any case), null for a path
        /// that is not under it:
        /// </summary>
        public string UserPath(string path)
        {
            string pre = Contents + Path.DirectorySeparatorChar;
            if (path == null || !path.StartsWith(pre, StringComparison.OrdinalIgnoreCase)) return null;
            return User + path.Substring(Contents.Length);
        }

        /// <summary>
        /// (Agl:UserFormer usr): the former user copy of the user path usr of a moved default,
        /// null when it did not move:
        /// </summary>
        public string UserFormer(string usr)
        {
            if (usr == null || !usr.StartsWith(User, StringComparison.OrdinalIgnoreCase)) return null;
            string rel = usr.Substring(User.Length).Replace('/', '\\');
            foreach (var m in Moved)
            {
                if (rel.StartsWith(m.New, StringComparison.OrdinalIgnoreCase))
                    return User + (m.Former + rel.Substring(m.New.Length)).Replace('\\', Path.DirectorySeparatorChar);
            }

            return null;
        }

        /// <summary>
        /// (Agl:UserFile path): the file to read, its user copy when it exists, else the copy made
        /// before its default moved, else path:
        /// </summary>
        public string UserFile(string path)
        {
            string usr = UserPath(path);
            if (usr != null && File.Exists(usr)) return usr;
            string old = UserFormer(usr);
            return old != null && File.Exists(old) ? old : path;
        }

        /// <summary>
        /// (Agl:UserDir dir): the folder to read, the same way:
        /// </summary>
        public string UserDir(string dir)
        {
            string usr = UserPath(dir);
            if (usr != null && Directory.Exists(usr)) return usr;
            string old = UserFormer(usr);
            return old != null && Directory.Exists(old) ? old : dir;
        }

        /// <summary>
        /// (Agl:UserFileW path): the file to write, its user copy, its folders made:
        /// </summary>
        public string UserFileW(string path)
        {
            string usr = UserPath(path);
            if (usr == null) return path;
            try { Directory.CreateDirectory(Path.GetDirectoryName(usr)); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return usr;
        }

        /// <summary>
        /// The file at path read (kept for the session), null when it does not exist:
        /// </summary>
        public Table Read(string path) => Store.Get(path);

        /// <summary>
        /// (Agl:CsvHead path): its header, null when it has none:
        /// </summary>
        public string[] Head(string path) => Read(path)?.Header;

        /// <summary>
        /// (Agl:CsvRead path n): its rows, each cut or padded to n cells:
        /// </summary>
        public List<string[]> Rows(string path, int n)
        {
            var res = new List<string[]>();
            var t = Read(path);
            if (t != null) foreach (var r in t.Rows) res.Add(Csv.Fit(r, n));
            return res;
        }

        /// <summary>
        /// (Agl:CsvWrite rows path): the rows (header first) written to path, then the
        /// file dropped from the store and what was made from the files dropped. True once
        /// written, false when it cannot be (open in Excel):
        /// </summary>
        public bool Write(IEnumerable<IList<string>> rows, string path)
        {
            bool ok = Csv.WriteFile(path, rows, Sep, Enc);
            Store.Drop(path);
            Reads.Clear();
            Writes++;
            return ok;
        }
    }
}
