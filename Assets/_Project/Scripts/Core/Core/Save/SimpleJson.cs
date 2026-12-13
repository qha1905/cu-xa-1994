using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace HorrorGame.Core
{
    /// <summary>
    /// Minimal dependency-free RFC 8259 JSON serializer/parser compatible with Unity 2022.3 LTS / Unity 6 LTS and .NET test suites.
    /// </summary>
    public static class SimpleJson
    {
        public static string Serialize(object value)
        {
            var sb = new StringBuilder();
            WriteValue(sb, value);
            return sb.ToString();
        }

        public static object Deserialize(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new FormatException("JSON input is empty.");
            }

            var parser = new Parser(json);
            object result = parser.ParseValue();
            parser.SkipWhitespace();
            if (!parser.IsAtEnd)
            {
                throw new FormatException("Unexpected trailing characters in JSON.");
            }
            return result;
        }

        public static Dictionary<string, object> DeserializeObject(string json)
        {
            object parsed = Deserialize(json);
            if (parsed is Dictionary<string, object> dict)
            {
                return dict;
            }

            throw new FormatException("Expected a JSON object.");
        }

        public static string GetString(Dictionary<string, object> obj, string key, string defaultValue = "")
        {
            if (obj != null && obj.TryGetValue(key, out object val) && val != null)
            {
                return Convert.ToString(val, CultureInfo.InvariantCulture);
            }
            return defaultValue;
        }

        public static float GetFloat(Dictionary<string, object> obj, string key, float defaultValue = 0f)
        {
            if (obj != null && obj.TryGetValue(key, out object val) && val != null)
            {
                return Convert.ToSingle(val, CultureInfo.InvariantCulture);
            }
            return defaultValue;
        }

        public static int GetInt(Dictionary<string, object> obj, string key, int defaultValue = 0)
        {
            if (obj != null && obj.TryGetValue(key, out object val) && val != null)
            {
                return Convert.ToInt32(val, CultureInfo.InvariantCulture);
            }
            return defaultValue;
        }

        public static bool GetBool(Dictionary<string, object> obj, string key, bool defaultValue = false)
        {
            if (obj != null && obj.TryGetValue(key, out object val) && val is bool b)
            {
                return b;
            }
            return defaultValue;
        }

        public static List<string> GetStringList(Dictionary<string, object> obj, string key)
        {
            var result = new List<string>();
            if (obj != null && obj.TryGetValue(key, out object val) && val is List<object> list)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i] != null)
                    {
                        result.Add(Convert.ToString(list[i], CultureInfo.InvariantCulture));
                    }
                }
            }
            return result;
        }

        public static List<int> GetIntList(Dictionary<string, object> obj, string key)
        {
            var result = new List<int>();
            if (obj != null && obj.TryGetValue(key, out object val) && val is List<object> list)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i] != null)
                    {
                        result.Add(Convert.ToInt32(list[i], CultureInfo.InvariantCulture));
                    }
                }
            }
            return result;
        }

        private static void WriteValue(StringBuilder sb, object value)
        {
            if (value == null)
            {
                sb.Append("null");
                return;
            }

            switch (value)
            {
                case string s:
                    WriteString(sb, s);
                    return;
                case bool b:
                    sb.Append(b ? "true" : "false");
                    return;
                case int i:
                    sb.Append(i.ToString(CultureInfo.InvariantCulture));
                    return;
                case long l:
                    sb.Append(l.ToString(CultureInfo.InvariantCulture));
                    return;
                case float f:
                    sb.Append(float.IsNaN(f) || float.IsInfinity(f) ? "0" : f.ToString("R", CultureInfo.InvariantCulture));
                    return;
                case double d:
                    sb.Append(double.IsNaN(d) || double.IsInfinity(d) ? "0" : d.ToString("R", CultureInfo.InvariantCulture));
                    return;
                case IDictionary dict:
                    WriteObject(sb, dict);
                    return;
                case IEnumerable enumerable:
                    WriteArray(sb, enumerable);
                    return;
                default:
                    WriteString(sb, Convert.ToString(value, CultureInfo.InvariantCulture));
                    return;
            }
        }

        private static void WriteObject(StringBuilder sb, IDictionary dict)
        {
            sb.Append('{');
            bool first = true;
            foreach (DictionaryEntry entry in dict)
            {
                if (!first)
                {
                    sb.Append(',');
                }
                first = false;
                WriteString(sb, Convert.ToString(entry.Key, CultureInfo.InvariantCulture) ?? string.Empty);
                sb.Append(':');
                WriteValue(sb, entry.Value);
            }
            sb.Append('}');
        }

        private static void WriteArray(StringBuilder sb, IEnumerable enumerable)
        {
            sb.Append('[');
            bool first = true;
            foreach (object item in enumerable)
            {
                if (!first)
                {
                    sb.Append(',');
                }
                first = false;
                WriteValue(sb, item);
            }
            sb.Append(']');
        }

        private static void WriteString(StringBuilder sb, string str)
        {
            sb.Append('"');
            for (int i = 0; i < str.Length; i++)
            {
                char c = str[i];
                switch (c)
                {
                    case '"':
                        sb.Append("\\\"");
                        break;
                    case '\\':
                        sb.Append("\\\\");
                        break;
                    case '\b':
                        sb.Append("\\b");
                        break;
                    case '\f':
                        sb.Append("\\f");
                        break;
                    case '\n':
                        sb.Append("\\n");
                        break;
                    case '\r':
                        sb.Append("\\r");
                        break;
                    case '\t':
                        sb.Append("\\t");
                        break;
                    default:
                        if (c < ' ')
                        {
                            sb.Append("\\u");
                            sb.Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            sb.Append(c);
                        }
                        break;
                }
            }
            sb.Append('"');
        }

        private sealed class Parser
        {
            private readonly string _json;
            private int _index;

            public bool IsAtEnd => _index >= _json.Length;

            public Parser(string json)
            {
                _json = json;
            }

            public void SkipWhitespace()
            {
                while (_index < _json.Length && char.IsWhiteSpace(_json[_index]))
                {
                    _index++;
                }
            }

            public object ParseValue()
            {
                SkipWhitespace();
                if (IsAtEnd)
                {
                    throw new FormatException("Unexpected end of JSON.");
                }

                char c = _json[_index];
                switch (c)
                {
                    case '{':
                        return ParseObject();
                    case '[':
                        return ParseArray();
                    case '"':
                        return ParseString();
                    case 't':
                        ExpectLiteral("true");
                        return true;
                    case 'f':
                        ExpectLiteral("false");
                        return false;
                    case 'n':
                        ExpectLiteral("null");
                        return null;
                    default:
                        if (c == '-' || (c >= '0' && c <= '9'))
                        {
                            return ParseNumber();
                        }
                        throw new FormatException("Unexpected character '" + c + "' at index " + _index + ".");
                }
            }

            private Dictionary<string, object> ParseObject()
            {
                var dict = new Dictionary<string, object>();
                _index++; // '{'
                SkipWhitespace();

                if (!IsAtEnd && _json[_index] == '}')
                {
                    _index++;
                    return dict;
                }

                while (true)
                {
                    SkipWhitespace();
                    if (IsAtEnd || _json[_index] != '"')
                    {
                        throw new FormatException("Expected string key in JSON object.");
                    }

                    string key = ParseString();
                    SkipWhitespace();
                    if (IsAtEnd || _json[_index] != ':')
                    {
                        throw new FormatException("Expected ':' after key in JSON object.");
                    }
                    _index++;

                    object value = ParseValue();
                    dict[key] = value;

                    SkipWhitespace();
                    if (IsAtEnd)
                    {
                        throw new FormatException("Unterminated JSON object.");
                    }

                    if (_json[_index] == '}')
                    {
                        _index++;
                        return dict;
                    }

                    if (_json[_index] != ',')
                    {
                        throw new FormatException("Expected ',' or '}' in JSON object.");
                    }
                    _index++;
                }
            }

            private List<object> ParseArray()
            {
                var list = new List<object>();
                _index++; // '['
                SkipWhitespace();

                if (!IsAtEnd && _json[_index] == ']')
                {
                    _index++;
                    return list;
                }

                while (true)
                {
                    list.Add(ParseValue());
                    SkipWhitespace();
                    if (IsAtEnd)
                    {
                        throw new FormatException("Unterminated JSON array.");
                    }

                    if (_json[_index] == ']')
                    {
                        _index++;
                        return list;
                    }

                    if (_json[_index] != ',')
                    {
                        throw new FormatException("Expected ',' or ']' in JSON array.");
                    }
                    _index++;
                }
            }

            private string ParseString()
            {
                _index++; // opening '"'
                var sb = new StringBuilder();
                while (!IsAtEnd)
                {
                    char c = _json[_index++];
                    if (c == '"')
                    {
                        return sb.ToString();
                    }

                    if (c == '\\')
                    {
                        if (IsAtEnd)
                        {
                            throw new FormatException("Unterminated escape sequence.");
                        }

                        char esc = _json[_index++];
                        switch (esc)
                        {
                            case '"':
                                sb.Append('"');
                                break;
                            case '\\':
                                sb.Append('\\');
                                break;
                            case '/':
                                sb.Append('/');
                                break;
                            case 'b':
                                sb.Append('\b');
                                break;
                            case 'f':
                                sb.Append('\f');
                                break;
                            case 'n':
                                sb.Append('\n');
                                break;
                            case 'r':
                                sb.Append('\r');
                                break;
                            case 't':
                                sb.Append('\t');
                                break;
                            case 'u':
                                if (_index + 4 > _json.Length)
                                {
                                    throw new FormatException("Invalid unicode escape.");
                                }
                                string hex = _json.Substring(_index, 4);
                                sb.Append((char)int.Parse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                                _index += 4;
                                break;
                            default:
                                throw new FormatException("Invalid escape character '\\" + esc + "'.");
                        }
                    }
                    else
                    {
                        sb.Append(c);
                    }
                }

                throw new FormatException("Unterminated JSON string.");
            }

            private object ParseNumber()
            {
                int start = _index;
                if (_json[_index] == '-')
                {
                    _index++;
                }

                bool isFloating = false;
                while (!IsAtEnd)
                {
                    char c = _json[_index];
                    if (c >= '0' && c <= '9')
                    {
                        _index++;
                    }
                    else if (c == '.' || c == 'e' || c == 'E' || c == '+' || c == '-')
                    {
                        if (c == '+' || c == '-')
                        {
                            char prev = _json[_index - 1];
                            if (prev != 'e' && prev != 'E')
                            {
                                break;
                            }
                        }
                        isFloating = true;
                        _index++;
                    }
                    else
                    {
                        break;
                    }
                }

                string token = _json.Substring(start, _index - start);
                if (isFloating)
                {
                    return double.Parse(token, CultureInfo.InvariantCulture);
                }

                if (long.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out long l))
                {
                    return l;
                }

                return double.Parse(token, CultureInfo.InvariantCulture);
            }

            private void ExpectLiteral(string literal)
            {
                if (_index + literal.Length > _json.Length ||
                    string.CompareOrdinal(_json, _index, literal, 0, literal.Length) != 0)
                {
                    throw new FormatException("Expected '" + literal + "' at index " + _index + ".");
                }
                _index += literal.Length;
            }
        }
    }
}
