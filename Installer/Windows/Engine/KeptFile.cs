// KeptFile - a data file of the user rewritten only by code that knows its format.
//
// The files AggioCad keeps for the user (the active time, the pins, the previews, the tasks,
// the colours of the projects) outlive the code that wrote them: a git clone switched to a
// branch made before a format changed, an older AggioCad on another computer writing the tasks
// kept with a project. Each of these files starts with a header that names its columns; a new
// format changes the header. A writer reads the header first and rewrites the file only when it
// knows it (or the file is empty): a file of a newer format is left as it is, read for what can
// be read, and said in the report, never rewritten in an older format (its new columns lost).
//
// Shared by AggioCad.Windows and AggioCad.Ribbon (linked in its .csproj).

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace AggioCad.Shared
{
    internal static class KeptFile
    {
        /// <summary>
        /// The files left alone in this session, as the report names them:
        /// </summary>
        private static readonly List<string> _refused = new List<string>();

        internal static List<string> Refused { get { lock (_refused) return _refused.ToList(); } }

        /// <summary>
        /// The first line of a text (its header), without its end of line and BOM:
        /// </summary>
        internal static string Head(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            int n = text.IndexOf('\n', StringComparison.Ordinal);
            return (n < 0 ? text : text.Substring(0, n)).TrimEnd('\r').TrimStart('﻿');
        }

        /// <summary>
        /// True when a text may be rewritten: empty, or its header one of the formats known
        /// (an older format too, which the reader keeps reading).
        /// </summary>
        internal static bool Known(string text, params string[] heads)
        {
            string h = Head(text);
            return h.Trim().Length == 0 || heads.Any(k => string.Equals(h, k, StringComparison.Ordinal));
        }

        /// <summary>
        /// Known or not (on a file): a missing file is known. A file of another format is
        /// refused: it is noted for the report and an exception says it to the user.
        /// </summary>
        internal static void Check(string file, string text, params string[] heads)
        {
            if (Known(text, heads)) return;
            string name = Path.GetFileName(file);
            lock (_refused)
                if (!_refused.Contains(Label(file), StringComparer.OrdinalIgnoreCase)) _refused.Add(Label(file));
            throw new NewerFormat(name + " was written by a newer AggioCad: it is left as it is. Update AggioCad to change it.");
        }

        // The same on a file read for its header (before a write that needs no read): throws
        // for a file of another format.
        internal static void Ensure(string file, params string[] heads)
        {
            string first;
            try
            {
                if (!File.Exists(file)) return;
                using (var r = new StreamReader(new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)))
                    first = r.ReadLine() ?? "";
            }
            catch { return; }
            Check(file, first, heads);
        }

        internal static bool Writable(string file, params string[] heads)
        {
            try { Ensure(file, heads); return true; }
            catch (NewerFormat) { return false; }
        }

        /// <summary>
        /// The lines of the report: the files left alone, when there are any:
        /// </summary>
        internal static IEnumerable<string> Report()
        {
            foreach (var f in Refused) yield return "Left as it is (newer format): " + f;
        }

        /// <summary>
        /// A file as the report names it: its folder and name, never a path (the user's) nor
        /// the name of a project (the tasks):
        /// </summary>
        private static string Label(string file)
        {
            string dir = Path.GetFileName(Path.GetDirectoryName(file) ?? "");
            if (string.Equals(dir, "Tasks", StringComparison.OrdinalIgnoreCase) || string.Equals(Path.GetFileName(file), "Tasks.csv", StringComparison.OrdinalIgnoreCase))
                return "the tasks of a project";
            return dir.Length > 0 ? dir + "\\" + Path.GetFileName(file) : Path.GetFileName(file);
        }
    }

    /// <summary>
    /// A file of a format this code does not know: left as it is.
    /// </summary>
    internal sealed class NewerFormat : Exception
    {
        public NewerFormat(string msg) : base(msg) { }
    }
}
