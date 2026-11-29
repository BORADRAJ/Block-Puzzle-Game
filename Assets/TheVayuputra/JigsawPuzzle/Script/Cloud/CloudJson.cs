using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace JigsawPuzzleGame.Cloud
{
    /// <summary>Small JSON reader / writer for the cloud services: objects, lists, string, long, double, bool, null.</summary>
    public static class CloudJson
    {
        public static object Parse(string json)
        {
            if (string.IsNullOrEmpty(json))
                return null;
            int i = 0;
            object value = ReadValue(json, ref i);
            SkipSpace(json, ref i);
            if (i != json.Length)
                throw new FormatException("Unexpected text after JSON at " + i);
            return value;
        }

        /// <summary>The parsed object, or null when the text is not a JSON object.</summary>
        public static Dictionary<string, object> ParseObject(string json)
        {
            try { return Parse(json) as Dictionary<string, object>; }
            catch (FormatException) { return null; }
        }

        public static string Write(object value)
        {
            StringBuilder sb = new StringBuilder();
            WriteValue(sb, value);
            return sb.ToString();
        }

        // ---------------------------------------------------------------- typed access

        public static Dictionary<string, object> Map(Dictionary<string, object> map, string key) =>
            map != null && map.TryGetValue(key, out object v) ? v as Dictionary<string, object> : null;

        public static string Str(Dictionary<string, object> map, string key, string fallback = "") =>
            map != null && map.TryGetValue(key, out object v) && v is string s ? s : fallback;

        public static long Long(Dictionary<string, object> map, string key, long fallback = 0)
        {
            if (map == null || !map.TryGetValue(key, out object v))
                return fallback;
            if (v is long l) return l;
            if (v is int n) return n;
            if (v is double d && d >= -9e18 && d <= 9e18) return (long)d;
            return fallback;
        }

        public static int Int(Dictionary<string, object> map, string key, int fallback = 0)
        {
            long v = Long(map, key, fallback);
            return v > int.MaxValue ? int.MaxValue : v < int.MinValue ? int.MinValue : (int)v;
        }

        public static bool Bool(Dictionary<string, object> map, string key, bool fallback = false) =>
            map != null && map.TryGetValue(key, out object v) && v is bool b ? b : fallback;

        // ---------------------------------------------------------------- reader

        private static object ReadValue(string s, ref int i)
        {
            SkipSpace(s, ref i);
            switch (Peek(s, i))
            {
                case '{': return ReadObject(s, ref i);
                case '[': return ReadList(s, ref i);
                case '"': return ReadString(s, ref i);
                case 't': Expect(s, ref i, "true"); return true;
                case 'f': Expect(s, ref i, "false"); return false;
                case 'n': Expect(s, ref i, "null"); return null;
                default: return ReadNumber(s, ref i);
            }
        }

        private static Dictionary<string, object> ReadObject(string s, ref int i)
        {
            Dictionary<string, object> map = new Dictionary<string, object>();
            i++;
            SkipSpace(s, ref i);
            if (Peek(s, i) == '}') { i++; return map; }
            while (true)
            {
                SkipSpace(s, ref i);
                string key = ReadString(s, ref i);
                SkipSpace(s, ref i);
                Expect(s, ref i, ":");
                map[key] = ReadValue(s, ref i);
                SkipSpace(s, ref i);
                char c = Peek(s, i++);
                if (c == '}') return map;
                if (c != ',') throw new FormatException("Expected , or } at " + (i - 1));
            }
        }

        private static List<object> ReadList(string s, ref int i)
        {
            List<object> list = new List<object>();
            i++;
            SkipSpace(s, ref i);
            if (Peek(s, i) == ']') { i++; return list; }
            while (true)
            {
                list.Add(ReadValue(s, ref i));
                SkipSpace(s, ref i);
                char c = Peek(s, i++);
                if (c == ']') return list;
                if (c != ',') throw new FormatException("Expected , or ] at " + (i - 1));
            }
        }

        private static string ReadString(string s, ref int i)
        {
            if (Peek(s, i) != '"')
                throw new FormatException("Expected string at " + i);
            StringBuilder sb = new StringBuilder();
            for (i++; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '"') { i++; return sb.ToString(); }
                if (c != '\\') { sb.Append(c); continue; }
                i++;
                switch (Peek(s, i))
                {
                    case 'n': sb.Append('\n'); break;
                    case 't': sb.Append('\t'); break;
                    case 'r': sb.Append('\r'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'u':
                        if (i + 4 >= s.Length || !int.TryParse(s.Substring(i + 1, 4), NumberStyles.HexNumber,
                                CultureInfo.InvariantCulture, out int code))
                            throw new FormatException("Bad \\u escape");
                        sb.Append((char)code);
                        i += 4;
                        break;
                    default: sb.Append(s[i]); break;
                }
            }
            throw new FormatException("Unterminated string");
        }

        private static object ReadNumber(string s, ref int i)
        {
            int start = i;
            while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0)
                i++;
            string text = s.Substring(start, i - start);
            if (long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long l))
                return l;
            if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double d))
                return d;
            throw new FormatException("Bad number at " + start);
        }

        private static char Peek(string s, int i)
        {
            if (i >= s.Length)
                throw new FormatException("Unexpected end of JSON");
            return s[i];
        }

        private static void Expect(string s, ref int i, string text)
        {
            if (string.CompareOrdinal(s, i, text, 0, text.Length) != 0)
                throw new FormatException("Expected " + text + " at " + i);
            i += text.Length;
        }

        private static void SkipSpace(string s, ref int i)
        {
            while (i < s.Length && char.IsWhiteSpace(s[i]))
                i++;
        }

        // ---------------------------------------------------------------- writer

        private static void WriteValue(StringBuilder sb, object value)
        {
            switch (value)
            {
                case null: sb.Append("null"); break;
                case string s: WriteString(sb, s); break;
                case bool b: sb.Append(b ? "true" : "false"); break;
                case int n: sb.Append(n.ToString(CultureInfo.InvariantCulture)); break;
                case long l: sb.Append(l.ToString(CultureInfo.InvariantCulture)); break;
                case double d: sb.Append(d.ToString("R", CultureInfo.InvariantCulture)); break;
                case IDictionary<string, object> map:
                {
                    sb.Append('{');
                    bool first = true;
                    foreach (KeyValuePair<string, object> pair in map)
                    {
                        if (!first) sb.Append(',');
                        first = false;
                        WriteString(sb, pair.Key);
                        sb.Append(':');
                        WriteValue(sb, pair.Value);
                    }
                    sb.Append('}');
                    break;
                }
                case IEnumerable<object> list:
                {
                    sb.Append('[');
                    bool first = true;
                    foreach (object item in list)
                    {
                        if (!first) sb.Append(',');
                        first = false;
                        WriteValue(sb, item);
                    }
                    sb.Append(']');
                    break;
                }
                default: throw new FormatException("Cannot write " + value.GetType());
            }
        }

        private static void WriteString(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 32) sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }
    }
}
