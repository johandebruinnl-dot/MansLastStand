using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;

namespace MLS.Sim
{
    /// <summary>Small JSON reader/writer. Maps to public fields of plain classes, lists, arrays and string dictionaries.</summary>
    public static class Json
    {
        public static T Read<T>(string text) => (T)Map(new Parser(text).Parse(), typeof(T));

        public static string Write(object o)
        {
            var sb = new StringBuilder(4096);
            Emit(sb, o);
            return sb.ToString();
        }

        static object Map(object v, Type t)
        {
            if (v == null) return t.IsValueType ? Activator.CreateInstance(t) : null;
            if (t == typeof(string)) return v as string ?? Convert.ToString(v, CultureInfo.InvariantCulture);
            if (t == typeof(bool)) return (bool)v;
            if (t.IsEnum) return v is string es ? Enum.Parse(t, es) : Enum.ToObject(t, Convert.ToInt32(v));
            if (t == typeof(int)) return (int)Math.Round((double)v);
            if (t == typeof(uint)) return (uint)(double)v;
            if (t == typeof(float)) return (float)(double)v;
            if (t == typeof(double)) return (double)v;
            if (t == typeof(byte[])) return Convert.FromBase64String((string)v);
            if (t.IsArray)
            {
                var src = (List<object>)v; var et = t.GetElementType();
                var arr = Array.CreateInstance(et, src.Count);
                for (int i = 0; i < src.Count; i++) arr.SetValue(Map(src[i], et), i);
                return arr;
            }
            if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(List<>))
            {
                var src = (List<object>)v; var et = t.GetGenericArguments()[0];
                var list = (IList)Activator.CreateInstance(t);
                foreach (var e in src) list.Add(Map(e, et));
                return list;
            }
            if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(Dictionary<,>))
            {
                var vt = t.GetGenericArguments()[1];
                var d = (IDictionary)Activator.CreateInstance(t);
                foreach (var kv in (Dictionary<string, object>)v) d.Add(kv.Key, Map(kv.Value, vt));
                return d;
            }
            var o = Activator.CreateInstance(t);
            foreach (var kv in (Dictionary<string, object>)v)
            {
                var f = t.GetField(kv.Key, BindingFlags.Public | BindingFlags.Instance);
                if (f != null && !f.IsNotSerialized) f.SetValue(o, Map(kv.Value, f.FieldType));
            }
            return o;
        }

        static void Emit(StringBuilder sb, object o)
        {
            switch (o)
            {
                case null: sb.Append("null"); return;
                case string s: Str(sb, s); return;
                case bool b: sb.Append(b ? "true" : "false"); return;
                case float f: sb.Append((float.IsNaN(f) || float.IsInfinity(f) ? 0f : f).ToString("R", CultureInfo.InvariantCulture)); return;
                case double d: sb.Append((double.IsNaN(d) || double.IsInfinity(d) ? 0d : d).ToString("R", CultureInfo.InvariantCulture)); return;
                case int i: sb.Append(i.ToString(CultureInfo.InvariantCulture)); return;
                case uint u: sb.Append(u.ToString(CultureInfo.InvariantCulture)); return;
                case Enum e: Str(sb, e.ToString()); return;
                case byte[] bytes: Str(sb, Convert.ToBase64String(bytes)); return;
                case IDictionary dict:
                {
                    sb.Append('{'); bool first = true;
                    foreach (DictionaryEntry kv in dict) { if (!first) sb.Append(','); first = false; Str(sb, (string)kv.Key); sb.Append(':'); Emit(sb, kv.Value); }
                    sb.Append('}'); return;
                }
                case IEnumerable en:
                {
                    sb.Append('['); bool first = true;
                    foreach (var x in en) { if (!first) sb.Append(','); first = false; Emit(sb, x); }
                    sb.Append(']'); return;
                }
            }
            sb.Append('{'); bool any = false;
            foreach (var f in o.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                if (f.IsNotSerialized) continue;
                if (any) sb.Append(','); any = true;
                Str(sb, f.Name); sb.Append(':'); Emit(sb, f.GetValue(o));
            }
            sb.Append('}');
        }

        static void Str(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (char c in s)
            {
                if (c == '"' || c == '\\') sb.Append('\\').Append(c);
                else if (c == '\n') sb.Append("\\n");
                else if (c == '\r') sb.Append("\\r");
                else if (c == '\t') sb.Append("\\t");
                else if (c < 32) sb.Append("\\u").Append(((int)c).ToString("x4"));
                else sb.Append(c);
            }
            sb.Append('"');
        }

        class Parser
        {
            readonly string s; int p;
            public Parser(string text) { s = text; if (s.Length > 0 && s[0] == '\uFEFF') p = 1; }
            public object Parse() { var v = Value(); Ws(); return v; }
            void Ws() { while (p < s.Length && char.IsWhiteSpace(s[p])) p++; }
            Exception Bad(string m) => new FormatException("JSON: " + m + " at " + p);

            object Value()
            {
                Ws();
                if (p >= s.Length) throw Bad("unexpected end");
                char c = s[p];
                if (c == '{')
                {
                    p++; var d = new Dictionary<string, object>(); Ws();
                    if (s[p] == '}') { p++; return d; }
                    while (true)
                    {
                        Ws(); string k = String(); Ws(); if (s[p++] != ':') throw Bad("':' expected");
                        d[k] = Value(); Ws();
                        char n = s[p++]; if (n == '}') return d; if (n != ',') throw Bad("',' expected");
                    }
                }
                if (c == '[')
                {
                    p++; var l = new List<object>(); Ws();
                    if (s[p] == ']') { p++; return l; }
                    while (true)
                    {
                        l.Add(Value()); Ws();
                        char n = s[p++]; if (n == ']') return l; if (n != ',') throw Bad("',' expected");
                    }
                }
                if (c == '"') return String();
                if (string.CompareOrdinal(s, p, "true", 0, 4) == 0) { p += 4; return true; }
                if (string.CompareOrdinal(s, p, "false", 0, 5) == 0) { p += 5; return false; }
                if (string.CompareOrdinal(s, p, "null", 0, 4) == 0) { p += 4; return null; }
                int st = p;
                while (p < s.Length && "+-0123456789.eE".IndexOf(s[p]) >= 0) p++;
                if (st == p) throw Bad("value expected");
                return double.Parse(s.Substring(st, p - st), CultureInfo.InvariantCulture);
            }

            string String()
            {
                if (s[p] != '"') throw Bad("string expected");
                p++; var sb = new StringBuilder();
                while (s[p] != '"')
                {
                    char c = s[p++];
                    if (c != '\\') { sb.Append(c); continue; }
                    c = s[p++];
                    switch (c)
                    {
                        case 'n': sb.Append('\n'); break;
                        case 't': sb.Append('\t'); break;
                        case 'r': sb.Append('\r'); break;
                        case 'u': sb.Append((char)Convert.ToInt32(s.Substring(p, 4), 16)); p += 4; break;
                        default: sb.Append(c); break;
                    }
                }
                p++;
                return sb.ToString();
            }
        }
    }
}
