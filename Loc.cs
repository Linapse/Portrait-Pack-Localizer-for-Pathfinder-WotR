using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;

namespace PortraitPackLocalizer
{
    public static class Loc
    {
        private static readonly Dictionary<string, Dictionary<string, string>> Cache =
            new Dictionary<string, Dictionary<string, string>>();

        public static Dictionary<string, string> Load(string path)
        {
            Dictionary<string, string> cached;
            if (Cache.TryGetValue(path, out cached)) return cached;
            var dict = ParseFile(path);
            // overlay the ACTUAL in-game translation (fan translations / Modifications)
            try
            {
                var loc = Path.GetFileNameWithoutExtension(path);
                var cur = CurrentLocale();
                if (cur != null && string.Equals(loc, cur, StringComparison.OrdinalIgnoreCase))
                {
                    var gameRoot = GameRootFromLocFile(path);
                    if (gameRoot != null)
                        foreach (var mod in Directory.GetDirectories(Path.Combine(gameRoot, "Modifications")))
                        {
                            var mf = Path.Combine(mod, "Localization", loc + ".json");
                            if (File.Exists(mf))
                                foreach (var kv in ParseFile(mf)) dict[kv.Key] = kv.Value;
                        }
                    foreach (var kv in CurrentPackStrings()) dict[kv.Key] = kv.Value;
                    Main.Log("Наложен актуальный перевод игры для " + loc);
                }
            }
            catch (Exception e) { Main.Log("Overlay: " + e.Message); }
            Cache[path] = dict;
            return dict;
        }

        private static string GameRootFromLocFile(string path)
        {
            var d = Path.GetDirectoryName(path);           // Localization
            d = Directory.GetParent(d)?.FullName;          // StreamingAssets
            d = Directory.GetParent(d)?.FullName;          // Wrath_Data
            d = Directory.GetParent(d)?.FullName;          // game root
            return d;
        }

        private static Dictionary<string, string> ParseFile(string path)
        {
            var dict = new Dictionary<string, string>(StringComparer.Ordinal);
            try
            {
                var text = File.ReadAllText(path);
                var root = JToken.Parse(text);
                var node = root;
                var ro = root as JObject;
                if (ro != null)
                    foreach (var p in ro.Properties())
                        if (p.Name.Equals("strings", StringComparison.OrdinalIgnoreCase)) { node = p.Value; break; }
                var arr = node as JArray;
                var mo = node as JObject;
                if (arr != null)
                {
                    foreach (var it in arr)
                    {
                        var o = it as JObject;
                        if (o == null) continue;
                        var k = Str(o, "Key");
                        var v = Str(o, "Value") ?? Str(o, "Text");
                        if (k != null && v != null) dict[k] = v;
                    }
                }
                else if (mo != null)
                {
                    foreach (var p in mo.Properties())
                    {
                        if (p.Name.StartsWith("$")) continue;
                        if (p.Value.Type == JTokenType.String) dict[p.Name] = (string)p.Value;
                        else
                        {
                            var vo = p.Value as JObject;
                            if (vo == null) continue;
                            var v = Str(vo, "Text") ?? Str(vo, "Value");
                            if (v != null) dict[p.Name] = v;
                        }
                    }
                }
            }
            catch (Exception e) { Main.Log("Ошибка чтения " + path + ": " + e.Message); }
            return dict;
        }

        private static string Str(JObject o, string name)
        {
            foreach (var p in o.Properties())
                if (p.Name.Equals(name, StringComparison.OrdinalIgnoreCase) && p.Value.Type == JTokenType.String)
                    return (string)p.Value;
            return null;
        }

        public static string CurrentLocale()
        {
            try
            {
                var t = Type.GetType("Kingmaker.Localization.LocalizationManager, Assembly-CSharp");
                if (t == null) return null;
                foreach (var name in new[] { "CurrentLocale", "CurrentLanguage", "Locale", "Language" })
                {
                    var flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
                    var p = t.GetProperty(name, flags);
                    var f = p == null ? t.GetField(name, flags) : null;
                    var val = p != null ? p.GetValue(null) : f != null ? f.GetValue(null) : null;
                    if (val == null) continue;
                    var s = val.ToString();
                    if (Regex.IsMatch(s, "^[a-z]{2}[A-Z]{2}$")) return s;
                    var m = MapName(s);
                    if (m != null) return m;
                }
            }
            catch { }
            return null;
        }

        private static Dictionary<string, string> CurrentPackStrings()
        {
            var res = new Dictionary<string, string>(StringComparer.Ordinal);
            try
            {
                var t = Type.GetType("Kingmaker.Localization.LocalizationManager, Assembly-CSharp");
                if (t == null) return res;
                var flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
                var pp = t.GetProperty("CurrentPack", flags);
                var pf = pp == null ? t.GetField("CurrentPack", flags) : null;
                var pack = pp != null ? pp.GetValue(null) : pf != null ? pf.GetValue(null) : null;
                if (pack == null) return res;
                var pt = pack.GetType();
                object strings = null;
                foreach (var n in new[] { "Strings", "m_Strings" })
                {
                    var sp = pt.GetProperty(n, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                    var sf = sp == null ? pt.GetField(n, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance) : null;
                    strings = sp != null ? sp.GetValue(pack) : sf != null ? sf.GetValue(pack) : null;
                    if (strings != null) break;
                }
                var id = strings as IDictionary;
                if (id == null) return res;
                foreach (DictionaryEntry e in id)
                    if (e.Key is string k && e.Value is string v) res[k] = v;
                Main.Log("CurrentPack: " + res.Count + " строк");
            }
            catch (Exception e) { Main.Log("CurrentPack: " + e.Message); }
            return res;
        }

        public static string Norm(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = Regex.Replace(s, @"\{[^}]*\}", "");
            s = Regex.Replace(s, "<[^>]*>", "");
            var sb = new StringBuilder(s.Length);
            foreach (var c in s) if (char.IsLetterOrDigit(c)) sb.Append(char.ToLowerInvariant(c));
            return sb.ToString();
        }

        public static string Clean(string s)
        {
            s = Regex.Replace(s ?? "", @"\{[^}]*\}", "");
            s = Regex.Replace(s, "<[^>]*>", "");
            foreach (var c in Path.GetInvalidFileNameChars()) s = s.Replace(c.ToString(), "");
            return Regex.Replace(s, @"\s+", " ").Trim();
        }

        public static string DetectLocale(string locDir, string data, Dictionary<string, string> en)
        {
            var cur = CurrentLocale();
            if (cur != null && File.Exists(Path.Combine(locDir, cur + ".json")))
            { Main.Log("Язык из игры: " + cur); return cur; }
            var enSet = new HashSet<string>(en.Values.Select(Norm));
            var dirNames = new List<string>();
            foreach (var root in Directory.GetDirectories(data, "Portraits*"))
                foreach (var d in Directory.GetDirectories(root))
                {
                    var n = Norm(Path.GetFileName(d));
                    if (!enSet.Contains(n)) dirNames.Add(n);
                }
            string best = null; var bestScore = 0;
            foreach (var f in Directory.GetFiles(locDir, "*.json"))
            {
                var loc = Path.GetFileNameWithoutExtension(f);
                if (loc == "enGB" || !Regex.IsMatch(loc, "^[a-z]{2}[A-Z]{2}$")) continue;
                var set = new HashSet<string>(Load(f).Values.Select(Norm));
                var score = dirNames.Count(n => set.Contains(n));
                if (score > bestScore) { bestScore = score; best = loc; }
            }
            if (best != null && bestScore >= 3) { Main.Log("Язык по папкам: " + best); return best; }
            return "enGB";
        }

        private static string MapName(string s)
        {
            if (Regex.IsMatch(s, "^[a-z]{2}[A-Z]{2}$")) return s;
            switch (s.ToLowerInvariant())
            {
                case "russian": return "ruRU";
                case "german": return "deDE";
                case "french": return "frFR";
                case "english": return "enGB";
                case "spanish": return "esES";
                case "portuguese": case "brazilianportuguese": return "ptBR";
                case "japanese": return "jaJP";
                case "simplifiedchinese": case "chinese": return "zhCN";
                case "traditionalchinese": return "zhTW";
                default: return null;
            }
        }
    }
}