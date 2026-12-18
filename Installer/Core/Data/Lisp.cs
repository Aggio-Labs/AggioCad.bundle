// Lisp.cs - AggioCad.Core.Data: the functions of AutoLISP the data of DynALisp is made with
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
// What the C# of the core does as the Lisp code it replaces does, so both give the same rows:
// strcase, wcmatch, atoi, snvalid, nth on a row that may be short. The
// witness files (Tests\Witness) check them against AutoCAD itself.

using System;
using System.Collections.Generic;
using System.Globalization;

namespace AggioCad.Core.Data
{
    public static class Lisp
    {
        // (distof s 2): the number of a text in decimal units, null (nil) for a text that is not
        // one, as the witness of AutoCAD reads them: digits with a point (".5", "5." too), a sign
        // before them, an exponent after them ("1e3"; "5e" is 5), or a fraction ("1/2", "1 1/2");
        // spaces around them; never a comma, feet or inches:
        private static readonly System.Text.RegularExpressions.Regex Number = new System.Text.RegularExpressions.Regex(
            @"^\s*(?<sign>[+-]?)(?:(?<whole>\d+)\s+(?<num>\d+)/(?<den>\d+)|(?<num>\d+)/(?<den>\d+)|(?<dec>(?:\d+\.?\d*|\.\d+))(?:[eE](?<exp>[+-]?\d+)?)?)\s*$");

        /// <summary>
        /// (strcase s): s in capitals, letters with accents too; nil stays nil:
        /// </summary>
        public static string StrCase(string s) => s?.ToUpperInvariant();

        /// <summary>
        /// (= (strcase a) (strcase b)): the same names in any case:
        /// </summary>
        public static bool SameCase(string a, string b) => a != null && b != null && StrCase(a) == StrCase(b);

        /// <summary>
        /// (nth i row): null past its end, as nil (and (/= "" nil) is true, as in Lisp):
        /// </summary>
        public static string Nth(string[] row, int i) => row != null && i >= 0 && i < row.Length ? row[i] : null;

        /// <summary>
        /// (wcmatch s pattern), as AutoCAD matches it: the pattern divided at each comma (not
        /// one escaped by a backquote), s matching one of them; in each, "*" any characters (none
        /// too), "?" one character, "#" a digit, "@" a letter, "." a character neither letter
        /// nor digit, "[...]" one of the characters between the brackets ("a-z" a range of them,
        /// "[~...]" one character not between them), "`" the next character itself, "~" first
        /// the opposite of the rest; any other character itself, case counting:
        /// </summary>
        public static bool Wcmatch(string s, string pattern)
        {
            if (s == null || pattern == null) return false;
            foreach (var alt in Alternatives(pattern))
            {
                bool not = alt.Length > 0 && alt[0] == '~';
                var toks = Tokens(not ? alt.Substring(1) : alt);
                if (Match(s, 0, toks, 0) != not) return true;
            }

            return false;
        }

        // (atoi s): the whole number s starts with (after its spaces, a sign), 0 when none;
        // past what an integer of AutoLISP holds, its largest or smallest value:
        public static int Atoi(string s)
        {
            if (s == null) return 0;
            int i = 0;
            while (i < s.Length && (s[i] == ' ' || (s[i] >= '\t' && s[i] <= '\r'))) i++;
            bool neg = false;
            if (i < s.Length && (s[i] == '+' || s[i] == '-')) neg = s[i++] == '-';
            long v = 0;
            while (i < s.Length && s[i] >= '0' && s[i] <= '9')
            {
                v = (v * 10) + (s[i++] - '0');
                if (v > 2147483648L) break;
            }

            if (neg) v = -v;

            // clamped to +-2147483647 (the witness: (atoi "-99999999999") is -2147483647):
            return v > int.MaxValue ? int.MaxValue : v < -int.MaxValue ? -int.MaxValue : (int)v;
        }

        /// <summary>
        /// (snvalid s), EXTNAMES 1: a name of a symbol table (a layer...): 1 to 255 characters,
        /// none of &lt; &gt; / \ " : ; ? * | , = ` nor a control character:
        /// </summary>
        public static bool Snvalid(string s)
        {
            if (string.IsNullOrEmpty(s) || s.Length > 255) return false;
            foreach (char c in s)
                if (c < ' ' || "<>/\\\":;?*|,=`".IndexOf(c, StringComparison.Ordinal) >= 0) return false;
            return true;
        }

        public static double? Distof(string s)
        {
            if (s == null) return null;
            var m = Number.Match(s);
            if (!m.Success) return null;
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            double v;
            if (m.Groups["den"].Success)
            {
                double den = double.Parse(m.Groups["den"].Value, inv);
                if (den == 0) return null;
                v = double.Parse(m.Groups["num"].Value, inv) / den;
                if (m.Groups["whole"].Success) v += double.Parse(m.Groups["whole"].Value, inv);
            }
            else
            {
                string t = m.Groups["dec"].Value + (m.Groups["exp"].Success ? "e" + m.Groups["exp"].Value : "");
                if (!double.TryParse(t, System.Globalization.NumberStyles.Float, inv, out v)) return null;
            }

            return m.Groups["sign"].Value == "-" ? -v : v;
        }

        /// <summary>
        /// (rtos v 2 n), as the witness of AutoCAD writes it: v read to 16 significant digits,
        /// then rounded half away from zero to n decimals (2.675 -&gt; "2.68", 0.5 -&gt; "1"), no more
        /// decimals than 16 digits hold ("1000.000000000000"), never "-0"; then the zeros of
        /// DIMZIN suppressed (4 the zero before the point, 8 the zeros after the last digit):
        /// </summary>
        public static string Rtos(double v, int n, int dimzin)
        {
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            n = Math.Max(0, n);
            string s;
            if (double.IsNaN(v) || double.IsInfinity(v) || Math.Abs(v) >= 7.9e27)
            {
                s = v.ToString("F" + n, inv);
            }
            else
            {
                decimal d = decimal.Parse(v.ToString("G16", inv), System.Globalization.NumberStyles.Float, inv);
                decimal a = Math.Abs(decimal.Truncate(d));
                int digits = a == 0 ? 0 : a.ToString(inv).Length;
                int k = Math.Min(n, Math.Max(0, 16 - digits));
                decimal r = Math.Round(d, k, MidpointRounding.AwayFromZero);
                if (r == 0) r = Math.Abs(r);
                s = r.ToString("F" + k, inv);
                if (s.StartsWith("-", StringComparison.Ordinal) && s.Trim('-', '0', '.') == "") s = s.Substring(1);
            }

            if ((dimzin & 8) != 0 && s.Contains('.', StringComparison.Ordinal)) s = s.TrimEnd('0').TrimEnd('.');
            if ((dimzin & 4) != 0)
            {
                if (s.StartsWith("0.", StringComparison.Ordinal)) s = s.Substring(1);
                else if (s.StartsWith("-0.", StringComparison.Ordinal)) s = "-" + s.Substring(2);
            }

            return s;
        }

        /// <summary>
        /// (Remote&gt;&gt;Agl:MaterialNumP v n): v with n decimals at most, without its trailing zeros
        /// (50.0 -&gt; "50", 2.5 -&gt; "2.5"):
        /// </summary>
        public static string NumP(double v, int n, int dimzin)
        {
            string s = Rtos(v, n, dimzin);
            return s.Contains('.', StringComparison.Ordinal) ? s.TrimEnd('0').TrimEnd('.') : s;
        }

        /// <summary>
        /// (Remote&gt;&gt;Agl:ListSubst row i v): a copy of row with its cell i made v (unchanged when
        /// it has no cell i):
        /// </summary>
        public static string[] Subst(string[] row, int i, string v)
        {
            var res = (string[])row.Clone();
            if (i >= 0 && i < res.Length) res[i] = v;
            return res;
        }

        /// <summary>
        /// The patterns of pattern, divided at each comma that is not escaped (the backquotes kept):
        /// </summary>
        private static List<string> Alternatives(string pattern)
        {
            var res = new List<string>();
            var cur = new System.Text.StringBuilder();
            for (int i = 0; i < pattern.Length; i++)
            {
                char c = pattern[i];
                if (c == '`' && i + 1 < pattern.Length)
                {
                    cur.Append(c).Append(pattern[++i]);
                    continue;
                }

                if (c == ',')
                {
                    res.Add(cur.ToString());
                    cur.Clear();
                    continue;
                }

                cur.Append(c);
            }

            res.Add(cur.ToString());
            return res;
        }

        private static List<Tok> Tokens(string p)
        {
            var res = new List<Tok>();
            for (int i = 0; i < p.Length; i++)
            {
                char c = p[i];
                if (c == '`' && i + 1 < p.Length)
                {
                    res.Add(new Tok { Kind = 'c', Char = p[++i] });
                }
                else if (c == '*' || c == '?' || c == '#' || c == '@' || c == '.')
                {
                    res.Add(new Tok { Kind = c });
                }
                else if (c == '[')
                {
                    int j = i + 1;
                    bool not = j < p.Length && p[j] == '~';
                    if (not) j++;
                    var set = new List<(char, char)>();
                    int first = j;
                    while (j < p.Length && (p[j] != ']' || j == first))
                    {
                        char a = p[j];
                        if (a == '`' && j + 1 < p.Length) a = p[++j];
                        if (j + 2 < p.Length && p[j + 1] == '-' && p[j + 2] != ']')
                        {
                            set.Add((a, p[j + 2]));
                            j += 3;
                        }
                        else
                        {
                            set.Add((a, a));
                            j++;
                        }
                    }

                    // a set never closed matches nothing (the witness: (wcmatch "[bc" "[bc") is nil):
                    if (j >= p.Length) { res.Add(new Tok { Kind = '!' }); i = j; }
                    else
                    {
                        res.Add(new Tok { Kind = '[', Set = set, Not = not });
                        i = j;
                    }
                }
                else
                {
                    res.Add(new Tok { Kind = 'c', Char = c });
                }
            }

            return res;
        }

        private static bool One(Tok t, char c)
        {
            switch (t.Kind)
            {
                case '?': return true;
                case '!': return false;
                case '#': return c >= '0' && c <= '9';
                case '@': return char.IsLetter(c);
                case '.': return !char.IsLetterOrDigit(c);
                case '[':
                    bool any = false;
                    foreach (var (a, b) in t.Set) if (c >= a && c <= b) { any = true; break; }
                    return any != t.Not;
                default: return c == t.Char;
            }
        }

        private static bool Match(string s, int i, List<Tok> p, int j)
        {
            while (j < p.Count)
            {
                if (p[j].Kind == '*')
                {
                    for (int k = i; k <= s.Length; k++)
                        if (Match(s, k, p, j + 1)) return true;
                    return false;
                }

                if (i >= s.Length || !One(p[j], s[i])) return false;
                i++;
                j++;
            }

            return i == s.Length;
        }

        /// <summary>
        /// One sign of a pattern: its kind ('*', '?', '#', '@', '.', '[' a set, '!' a set never closed, 'c' a character),
        /// the character, the set (its characters and ranges) and whether it is the opposite:
        /// </summary>
        private sealed class Tok
        {
            public char Kind;
            public char Char;
            public List<(char, char)> Set;
            public bool Not;
        }
    }
}
