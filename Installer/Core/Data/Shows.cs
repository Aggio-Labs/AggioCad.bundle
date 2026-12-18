// Shows.cs - AggioCad.Core.Data: what the Quick Draw window shows of each assembly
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
// What the Quick Draw window shows of each assembly preset (Apps\Draw\Agl-QuickDraw.lsp), with
// the previews and the data of Remote\Agl-Materials.lsp. Each function gives what the Lisp
// function it is named after gives, step for step:
//   Shows.Show           Agl:QuickDrawAsmShow             what is shown of an assembly
//   Shows.All            Agl:QuickDrawAsmShows            the same for every assembly read
//   Shows.Of             Agl:QuickDrawAsmShow             the same for an assembly of no file
//   Shows.Desc           Agl:QuickDrawLayersDesc          the description of its layers
//   Shows.Ratings        Agl:QuickDrawAsmRatingsText      its ratings
//   Shows.Preview        Agl:QuickDrawGalleryLayers       its preview
//   Shows.Band           Remote>>Agl:MaterialBand         a band of a preview
//   Shows.Data           Remote>>Agl:MaterialAssemblyData its thermal resistance and mass
//   Shows.DataText       Remote>>Agl:MaterialAssemblyText the same as text
//   Shows.Sig            Remote>>Agl:MaterialSig          a number of 4 significant digits
//   Shows.Patterns       the patterns whose units the Lisp gives (Remote>>Agl:MaterialPatUnits)
// What depends on the drawing comes from the Lisp: its system variables (Units) and the units
// of each pattern, found by AutoCAD on its support path. A drawing whose lengths are not
// decimal (LUNITS other than 2: rtos then writes feet and inches, or fractions) is left to the
// Lisp (null).

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace AggioCad.Core.Data
{
    public static class Shows
    {
        /// <summary>
        /// *hp:none*: the hatch of a material without hatch preset (no pattern):
        /// </summary>
        public static readonly string[] HpNone =
            new[] { "", "", "", "", "1.0", "1.0", "0", "THIN", "HATCH", "1", "0", "1" }.Concat(Materials.Extra).ToArray();

        /// <summary>
        /// *mt:asmdata*: the factors of the data of an assembly in imperial units (RSI -&gt; R,
        /// kg/m2 -&gt; lb/ft2):
        /// </summary>
        private const double RImp = 5.678263;

        /// <summary>
        /// *mt:asmdata*: the factors of the data of an assembly in imperial units (RSI -&gt; R,
        /// kg/m2 -&gt; lb/ft2):
        /// </summary>
        private const double MImp = 0.2048161;

        /// <summary>
        /// The units of a pattern (Remote&gt;&gt;Agl:MaterialPatUnits): "Imperial" or "Metric" and the
        /// file that defines it, null when no file does:
        /// </summary>
        public delegate (string Units, string File)? PatUnits(string pattern);

        /// <summary>
        /// (Remote&gt;&gt;Agl:MaterialJoinAs m hps "Cut"): the material row m joined to its Cut hatch
        /// preset:
        /// </summary>
        public static string[] Join(string[] m, List<string[]> hps)
        {
            var hp = (m[3] != "" ? Presets.Assoc(m[3], hps) : null) ?? HpNone;
            return new[] { m[0], m[1], m[2] }.Concat(hp.Skip(3)).ToArray();
        }

        /// <summary>
        /// (Remote&gt;&gt;Agl:MaterialJoinAs m hps v): the material row m joined to its hatch preset for
        /// the view v ("Surface": its Surface, the same as Cut when left empty; any other: its
        /// Cut), without hatch (HpNone) when it has none or it no longer exists:
        /// </summary>
        public static string[] JoinAs(string[] m, List<string[]> hps, string v)
        {
            string[] hp;
            if (Lisp.StrCase(v ?? "") == "SURFACE" && (Lisp.Nth(m, 4) ?? "") != "") hp = Presets.Assoc(m[4], hps);
            else hp = m[3] != "" ? Presets.Assoc(m[3], hps) : null;
            return new[] { m[0], m[1], m[2] }.Concat((hp ?? HpNone).Skip(3)).ToArray();
        }

        /// <summary>
        /// (Remote&gt;&gt;Agl:MaterialSig v):
        /// </summary>
        public static string Sig(double v, int dimzin)
        {
            if (!(v > 0)) return Lisp.NumP(v, 4, dimzin);
            double e = Math.Log(v) / Math.Log(10.0);
            int k = (int)Math.Truncate(e);
            if (e < 0) k -= 1;
            return Lisp.NumP(v, Math.Max(0, Math.Min(8, 3 - k)), dimzin);
        }

        /// <summary>
        /// (Agl:QuickDrawAsmShow a) for one assembly a of no file (a Quick Draw preset of an older
        /// file with the layers of its assembly in its own column, fixed: Assemblies.Fix): its
        /// layers, width, preview and description; null when the Lisp makes it (the materials read
        /// by the Lisp, a drawing whose lengths are not decimal, a layer that is not a P layer):
        /// </summary>
        public static string[] Of(Bundle b, Units u, PatUnits pats, string[] a)
        {
            var both = u.Lunits == 2 ? Materials.Both(b, u.Dimzin) : null;
            if (both == null) return null;
            var s = Show(Csv.Fit(a, 15), new Mats(both.Value.Hatches, both.Value.Rows), u, pats ?? (p => null));
            return s?.Skip(1).ToArray();
        }

        /// <summary>
        /// The patterns of the hatched layers of the assemblies (upper case, without SOLID),
        /// whose units the Lisp gives to All (each one found reads a .pat file: only those
        /// previewed); null when the assemblies or the materials are read by the Lisp:
        /// </summary>
        public static List<string> Patterns(Bundle b, Units u)
        {
            var both = Materials.Both(b, u.Dimzin);
            var asms = u.Lunits == 2 ? Assemblies.Read(b, u.Factor, u.Dimzin) : null;
            if (both == null || asms == null) return null;
            var mats = new Mats(both.Value.Hatches, both.Value.Rows);
            var res = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var a in asms)
            {
                foreach (var l in Assemblies.Layers(a[3]))
                {
                    if (l.Kind == "P" && l.Hatch[0] != "0" && mats.Get(l.Ref) is string[] m && m[3] != "")
                        res.Add(Lisp.StrCase(m[3]));
                }
            }

            res.Remove("SOLID");
            return res.ToList();
        }

        /// <summary>
        /// (Agl:QuickDrawAsmShows asms) for the assemblies read (Assemblies.Read, in the order
        /// they are read): ((id layers width preview description) ...), pats the units of each
        /// pattern; null when the Lisp makes them (see the header). Kept while none of the files,
        /// the units nor the patterns changed:
        /// </summary>
        public static List<string[]> All(Bundle b, Units u, IDictionary<string, (string Units, string File)?> pats)
        {
            string stamp = Presets.Stamps(b) + "|" + u.Key + "|" + string.Join(";", pats.OrderBy(p => p.Key, StringComparer.Ordinal)
                                                                            .Select(p => p.Key + "=" + p.Value?.Units + "," + p.Value?.File));
            if (b.Reads.TryGetValue("Shows", out var o) && o is Kept k && k.Stamp == stamp) return k.Rows;
            List<string[]> res = null;
            var both = Materials.Both(b, u.Dimzin);
            var asms = u.Lunits == 2 ? Assemblies.Read(b, u.Factor, u.Dimzin) : null;
            if (both != null && asms != null)
            {
                var mats = new Mats(both.Value.Hatches, both.Value.Rows);
                PatUnits pu = p => pats.TryGetValue(p, out var v) ? v : null;
                res = new List<string[]>(asms.Count);
                foreach (var a in asms)
                {
                    var s = Show(a, mats, u, pu);
                    if (s == null) { res = null; break; }
                    res.Add(s);
                }
            }

            b.Reads["Shows"] = new Kept { Stamp = stamp, Rows = res };
            return res;
        }

        /// <summary>
        /// (atoi s) of C: its leading spaces, a sign, its digits:
        /// </summary>
        internal static int Atoi(string s)
        {
            int i = 0, sign = 1;
            long n = 0;
            while (i < s.Length && (s[i] == ' ' || s[i] == '\t' || s[i] == '\n' || s[i] == '\r' || s[i] == '\f' || s[i] == '\v')) i++;
            if (i < s.Length && (s[i] == '+' || s[i] == '-')) sign = s[i++] == '-' ? -1 : 1;
            while (i < s.Length && s[i] >= '0' && s[i] <= '9' && n < int.MaxValue) n = (n * 10) + (s[i++] - '0');
            return (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, sign * n));
        }

        /// <summary>
        /// (Remote&gt;&gt;Agl:MaterialLayerData m): per drawing unit of thickness, (r-per-unit r-fixed
        /// mass-per-unit), null when not known:
        /// </summary>
        internal static (double? R, double? Fixed, double? M) LayerData(string[] m, Units u)
        {
            double metres = u.Metres;
            double? k = Lisp.Distof(Lisp.Nth(m, 5) ?? ""), d = Lisp.Distof(Lisp.Nth(m, 6) ?? ""), r = Lisp.Distof(Lisp.Nth(m, 7) ?? "");
            double fr = u.Imperial ? RImp : 1.0, fm = u.Imperial ? MImp : 1.0;
            bool kr = k != null || r != null;
            return (kr ? (k is double kk ? fr * (metres / kk) : 0.0) : (double?)null,
                    kr ? (r is double rr ? fr * rr : 0.0) : (double?)null,
                    d is double dd ? fm * dd * metres : (double?)null);
        }

        /// <summary>
        /// (Remote&gt;&gt;Agl:MaterialBand kind mat w), mat with its No hatch off (column 64, see
        /// Remote&gt;&gt;Agl:MaterialNoHatch):
        /// </summary>
        internal static string Band(string kind, string[] mat, double w, Units u, PatUnits pats)
        {
            string ws = Lisp.NumP(w, 6, u.Dimzin);
            if (kind == "S" || kind == "L") return kind + "?" + ws;
            if (mat == null) return "X?" + ws;
            if (mat[3] == "") return "S?" + ws;
            string pat = Lisp.StrCase(mat[3]);
            if (pat == "SOLID") return "F?" + ws;
            var pu = pats(pat);
            double s = Lisp.Distof(mat[4]) ?? 1.0;
            double ds = mat[9] == "1" || mat[10] == "1" ? 1.0 : u.DrawScale;
            if (pu?.Units == "Metric") s = s / 25.4;
            return "P?" + ws + "?" + pat + "?" + (pu?.File ?? "") + "?" + Lisp.NumP(s / ds, 8, u.Dimzin)
                 + "?" + Lisp.NumP(Lisp.Distof(mat[6]) ?? 0.0, 4, u.Dimzin)
                 + "?" + Lisp.NumP(ds, 4, u.Dimzin)
                 + "?" + (mat[63] == "Model" ? "Model" : "Drafting");
        }

        /// <summary>
        /// (rtos v) of the drawing: its LUNITS decimal, LUPREC decimals:
        /// </summary>
        private static string Rtos(double v, Units u) => Lisp.Rtos(v, u.Luprec, u.Dimzin);

        private static double Thick(Layer l) => Lisp.Distof(l.Thick) ?? 0.0;

        /// <summary>
        /// (Remote&gt;&gt;Agl:MaterialLayerOf id th mats):
        /// </summary>
        private static (double? R, double? M) LayerOf(string id, double th, Mats mats, Units u)
        {
            var m = mats.Row(id);
            var d = m != null ? LayerData(m, u) : (null, null, null);
            return (d.R is double r ? (th * r) + d.Fixed.Value : (double?)null, d.M is double mm ? th * mm : (double?)null);
        }

        /// <summary>
        /// (Remote&gt;&gt;Agl:MaterialLayerValues l mats):
        /// </summary>
        private static (double? R, double? M) LayerValues(Layer l, Mats mats, Units u)
        {
            double th = Thick(l);
            var c = LayerOf(l.Ref, th, mats, u);
            if (l.Framing == null) return c;
            var fr = LayerOf(l.Framing[0], th, mats, u);
            double f = Lisp.Distof(l.Framing[1].Replace(',', '.')).Value / 100.0;
            double? r = c.R is double cr && fr.R is double frr
                ? (cr > 0 && frr > 0 ? 1.0 / ((f / frr) + ((1.0 - f) / cr)) : 0.0)
                : (double?)null;
            double? m = c.M is double cm && fr.M is double fmm ? (f * fmm) + ((1.0 - f) * cm) : (double?)null;
            return (r, m);
        }

        private static AsmData Data(List<Layer> ls, Mats mats, string ext, Units u)
        {
            var d = new AsmData();
            foreach (var l in ls)
            {
                var v = LayerValues(l, mats, u);
                if (v.R is double r) d.R += r; else d.NR++;
                if (v.M is double m) d.M += m; else d.NM++;
                if (l.Framing == null)
                {
                    if (v.R is double cr)
                    {
                        d.C = (d.C ?? 0.0) + cr;
                    }
                    else { d.C = d.C ?? 0.0; d.NC++; }
                }
            }

            if (!ls.Any(l => l.Framing != null)) { d.C = null; d.NC = 0; }
            d.Ratio = PermRatio(ls, mats, ext, u);
            return d;
        }

        /// <summary>
        /// (Remote&gt;&gt;Agl:MaterialPermRatio ls mats ext): nil without a layer of low permeance, -1
        /// when a layer has no thermal resistance or nothing is inboard:
        /// </summary>
        private static double? PermRatio(List<Layer> ls, Mats mats, string ext, Units u)
        {
            var lst = Lisp.StrCase(ext ?? "") == "LAST" ? Enumerable.Reverse(ls).ToList() : ls;
            if (!lst.Any(l => l.LowPerm == "1")) return null;
            double o = 0.0, i = 0.0;
            bool past = false, bad = false;
            foreach (var l in lst)
            {
                var d = LayerValues(l, mats, u).R;
                if (d == null) bad = true;
                else if (past) i += d.Value;
                else o += d.Value;
                if (l.LowPerm == "1") past = true;
            }

            return bad ? -1 : i > 0.0 ? o / i : -1;
        }

        private static string Miss(int n) => n == 0 ? "" : n == 1 ? "  (1 layer unknown)" : "  (" + n + " layers unknown)";

        /// <summary>
        /// (Remote&gt;&gt;Agl:MaterialAssemblyText d):
        /// </summary>
        private static string DataText(AsmData d, Units u)
        {
            string rs = u.Imperial ? "R " : "RSI ";
            return "Thermal resistance  " + rs + Sig(d.R, u.Dimzin) + Miss(d.NR)
                 + "\nMass  " + Sig(d.M, u.Dimzin) + (u.Imperial ? " lb/ft2" : " kg/m2") + Miss(d.NM)
                 + (d.C is double c ? "\nContinuous layers  " + rs + Sig(c, u.Dimzin) + Miss(d.NC) : "")
                 + (d.Ratio == null ? "" : d.Ratio < 0 ? "\nLow permeance ratio  unknown" : "\nLow permeance ratio  " + Lisp.Rtos(d.Ratio.Value, 2, u.Dimzin));
        }

        /// <summary>
        /// (Agl:QuickDrawLayersDesc ls ext):
        /// </summary>
        private static string Desc(List<Layer> ls, string ext, Mats mats, Units u)
        {
            if (ls.Count == 0) return "";
            double sum = 0.0;
            foreach (var l in ls) sum += Thick(l);
            var sb = new System.Text.StringBuilder("Total thickness  " + Rtos(sum, u));
            foreach (var l in ls)
            {
                var rec = mats.Get(l.Ref);
                sb.Append('\n').Append(rec != null ? rec[2] : l.Ref);
                if (l.Framing != null)
                {
                    var fr = mats.Get(l.Framing[0]);
                    sb.Append(" + ").Append(fr != null ? fr[2] : l.Framing[0]).Append(' ').Append(l.Framing[1]).Append('%');
                }

                sb.Append("  ").Append(Rtos(Lisp.Distof(l.Thick).Value, u));
                if (l.Bearing == "1") sb.Append("  (load-bearing)");
                if (l.Variable == "1") sb.Append("  (variable)");
                if (l.LowPerm == "1") sb.Append("  (low permeance)");
            }

            sb.Append("\n\n").Append(DataText(Data(ls, mats, ext, u), u));
            return sb.ToString();
        }

        /// <summary>
        /// (Agl:QuickDrawAsmMinutes v):
        /// </summary>
        private static string Minutes(string v, int dimzin)
        {
            int n = Atoi(v);
            return n >= 60 && n % 30 == 0 ? Lisp.NumP(n / 60.0, 4, dimzin) + " h" : n + " min";
        }

        /// <summary>
        /// (Agl:QuickDrawAsmRatingsText a):
        /// </summary>
        private static string Ratings(string[] a, int dimzin)
        {
            var lst = new List<string>();
            if (a[9] != "") lst.Add("Fire-resistance rating " + Minutes(a[9], dimzin));
            if (a[10] != "") lst.Add((lst.Count > 0 ? "non-load-bearing " : "Fire-resistance rating, non-load-bearing ") + Minutes(a[10], dimzin));
            if (a[11] != "") lst.Add("STC " + a[11]);
            if (a[12] != "") lst.Add("IIC " + a[12]);
            return string.Join(", ", lst);
        }

        /// <summary>
        /// (Agl:QuickDrawGalleryLayers ls lines):
        /// </summary>
        private static string Preview(List<Layer> ls, string[] border, string[] dividing, Mats mats, Units u, PatUnits pats)
        {
            var res = new List<string>();   // (as the Lisp list: its first item first)
            foreach (var l in ls)
            {
                string b = Band(l.Hatch[0] == "0" ? "S" : "P", mats.Get(l.Ref), Thick(l), u, pats);
                if (l.Border != null && l.Border[0] == "1")
                {
                    var rest = res.Count > 0 && res[0] == "L?0" ? res.Skip(1) : res;
                    res = new[] { "L?0", b, "L?0" }.Concat(rest).ToList();
                }
                else if (res.Count > 0 && dividing[0] == "1" && res[0] != "L?0")
                {
                    res.InsertRange(0, new[] { b, "L?0" });
                }
                else
                {
                    res.Insert(0, b);
                }
            }

            bool outline = border[0] == "1";
            if (outline && res.Count > 1 && res[0] == "L?0") res.RemoveAt(0);
            res.Reverse();
            if (outline && res.Count > 1 && res[0] == "L?0") res.RemoveAt(0);
            return (outline ? "O*" : "") + string.Join("*", res);
        }

        /// <summary>
        /// (Agl:QuickDrawAsmShow a): what its layers are, their width, its preview and its
        /// description; null when one of its layers is not a P layer (the assemblies fixed have
        /// none):
        /// </summary>
        private static string[] Show(string[] a, Mats mats, Units u, PatUnits pats)
        {
            var ls = Assemblies.Layers(a[3]);
            if (ls.Any(l => l.Kind != "P")) return null;
            string d = Desc(ls, a[6], mats, u), r = Ratings(a, u.Dimzin);
            if (r != "") d = d + (d == "" ? "" : "\n") + r;
            if (a[8] != "") d = d + (d == "" ? "" : "\n\n") + a[8];
            int n = ls.Count;
            double sum = 0.0;
            foreach (var l in ls) sum += Thick(l);
            return new[]
            {
                a[0],
                n == 0 ? "No layers" : n == 1 ? "1 layer" : n + " layers",
                Lisp.NumP(sum, 4, u.Dimzin),
                n > 0 ? Preview(ls, Assemblies.Lines(a[4]), Assemblies.Lines(a[5]), mats, u, pats) : "",
                d,
            };
        }

        /// <summary>
        /// (Remote&gt;&gt;Agl:MaterialAssemblyData ls mats ext): (resistance mass n-resistance n-mass
        /// continuous n-continuous ratio):
        /// </summary>
        public sealed class AsmData
        {
            public double R;
            public double M;
            public int NR;
            public int NM;
            public int NC;
            public double? C;
            public double? Ratio;
        }

        /// <summary>
        /// What a material is looked for in (Agl:QuickDrawGalleryMat): the materials joined
        /// (pst:mats), by id as written, else in any case:
        /// </summary>
        private sealed class Mats
        {
            public readonly List<string[]> Joined;
            public readonly List<string[]> Rows;
            private readonly Dictionary<string, string[]> exact = new Dictionary<string, string[]>(StringComparer.Ordinal);
            private readonly Dictionary<string, string[]> upper = new Dictionary<string, string[]>(StringComparer.Ordinal);
            private readonly Dictionary<string, string[]> rowsUp = new Dictionary<string, string[]>(StringComparer.Ordinal);

            public Mats(List<string[]> hps, List<string[]> rows)
            {
                Rows = rows;
                Joined = rows.Select(m => Join(m, hps)).ToList();
                foreach (var m in Joined)
                {
                    if (!exact.ContainsKey(m[0])) exact[m[0]] = m;
                    var u = Lisp.StrCase(m[0]);
                    if (!upper.ContainsKey(u)) upper[u] = m;
                }

                foreach (var m in rows)
                {
                    var u = Lisp.StrCase(m[0]);
                    if (!rowsUp.ContainsKey(u)) rowsUp[u] = m;
                }
            }

            /// <summary>
            /// (Agl:QuickDrawGalleryMat id): (Remote&gt;&gt;Agl:MaterialGet id) finds no other one, every
            /// material being among them:
            /// </summary>
            public string[] Get(string id) =>
                exact.TryGetValue(id, out var m) ? m : upper.TryGetValue(Lisp.StrCase(id), out m) ? m : null;

            /// <summary>
            /// The row of the material id among the material rows (qd:mrows), in any case:
            /// </summary>
            public string[] Row(string id) => rowsUp.TryGetValue(Lisp.StrCase(id), out var m) ? m : null;
        }

        private sealed class Kept
        {
            public string Stamp;
            public List<string[]> Rows;
        }
    }

    /// <summary>
    /// The system variables of the drawing that what is shown depends on:
    /// </summary>
    public sealed class Units
    {
        public double? CannoScale;  // CANNOSCALEVALUE (nil: null)
        public int Measurement;
        public int Insunits;
        public int Lunits = 2;
        public int Luprec = 4;
        public int Dimzin;

        /// <summary>
        /// (Remote&gt;&gt;Agl:MaterialUnitMetres): the metres of a drawing unit:
        /// </summary>
        public double Metres =>
            Insunits == 1 ? 0.0254 : Insunits == 2 ? 0.3048 : Insunits == 4 ? 0.001 : Insunits == 5 ? 0.01 : Insunits == 6 ? 1.0
            : Measurement == 1 ? 0.001 : 0.0254;

        /// <summary>
        /// (Agl:QuickDrawAsmFactor): the drawing units in a millimetre:
        /// </summary>
        public double Factor => 0.001 / Metres;

        /// <summary>
        /// (Remote&gt;&gt;Agl:MaterialImperial-p):
        /// </summary>
        public bool Imperial => Measurement == 0;

        /// <summary>
        /// (Remote&gt;&gt;Agl:MaterialDrawScale): 1:50 -&gt; 50.0, 1.0 when it cannot be read:
        /// </summary>
        public double DrawScale => CannoScale is double v && v > 0 ? 1.0 / v : 1.0;

        public string Key => string.Join(",", CannoScale?.ToString("R", CultureInfo.InvariantCulture) ?? "nil", Measurement, Insunits, Lunits, Luprec, Dimzin);
    }
}
