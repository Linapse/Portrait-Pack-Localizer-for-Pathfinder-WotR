using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

namespace PortraitPackLocalizer
{
    public static class Localizer
    {
        private const BindingFlags Inst = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        private const BindingFlags Stat = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
        private static readonly string[] Prefixes = {
            "CustomNpcPortraits - ", "CompanionCustomPortrait - ", "CustomCompanionPortrait - "
        };

        private static string StripPrefix(string n)
        {
            foreach (var p in Prefixes)
                if (n.StartsWith(p, StringComparison.OrdinalIgnoreCase)) return n.Substring(p.Length);
            return n;
        }

        private static string PrefixOf(string n)
        {
            foreach (var p in Prefixes)
                if (n.StartsWith(p, StringComparison.OrdinalIgnoreCase)) return n.Substring(0, p.Length);
            return null;
        }

        private static string[] SafeDirs(string path, string pattern)
        {
            try { return pattern == null ? Directory.GetDirectories(path) : Directory.GetDirectories(path, pattern); }
            catch { return new string[0]; }
        }

        private static bool HasImages(string dir)
        {
            try { return Directory.GetFiles(dir, "*.png", SearchOption.AllDirectories).Length > 0; }
            catch { return false; }
        }

        private static bool IsJunk(string s)
        {
            if (string.IsNullOrEmpty(s) || s.Length > 90) return true;
            if (s.EndsWith(".") || s.EndsWith("!") || s.EndsWith("?") || s.EndsWith("…")) return true;
            if (s.Contains("...")) return true;
            if (s.StartsWith("О ") || s.StartsWith("Об ") || s.StartsWith("About ")) return true;
            return false;
        }

        private static void CopyTree(string src, string dest, bool overwrite, ref int files, ref int skipped)
        {
            try { Directory.CreateDirectory(dest); }
            catch (Exception e) { Main.Log("Create " + dest + ": " + e.Message); return; }
            foreach (var f in Directory.GetFiles(src))
            {
                var dst = Path.Combine(dest, Path.GetFileName(f));
                if (File.Exists(dst) && !overwrite) { skipped++; continue; }
                try { File.Copy(f, dst, true); files++; }
                catch (Exception e) { Main.Log("Copy " + f + ": " + e.Message); }
            }
            foreach (var d in Directory.GetDirectories(src))
                CopyTree(d, Path.Combine(dest, Path.GetFileName(d)), overwrite, ref files, ref skipped);
        }

        private static object GetMember(Type t, string name, object inst)
        {
            try
            {
                var f = inst == null ? Stat : Inst;
                var p = t.GetProperty(name, f);
                if (p != null && p.GetIndexParameters().Length == 0) return p.GetValue(inst);
                var fi = t.GetField(name, f);
                return fi != null ? fi.GetValue(inst) : null;
            }
            catch { return null; }
        }

        private static HashSet<string> UnitNames(StringBuilder log)
        {
            var res = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var rl = Type.GetType("Kingmaker.Blueprints.ResourcesLibrary, Assembly-CSharp");
            var cache = rl != null ? GetMember(rl, "BlueprintsCache", null) : null;
            if (cache == null) { log.AppendLine("Кэш игры недоступен"); return res; }
            IDictionary dict = null;
            foreach (var fi in cache.GetType().GetFields(Inst))
            {
                object v = null; try { v = fi.GetValue(cache); } catch { }
                var d = v as IDictionary;
                if (d != null && (dict == null || d.Count > dict.Count)) dict = d;
            }
            if (dict == null) return res;
            var entries = new List<object>();
            try { foreach (DictionaryEntry e in dict) if (e.Value != null) entries.Add(e.Value); } catch { }
            foreach (var entry in entries)
            {
                var bp = GetMember(entry.GetType(), "Blueprint", entry);
                if (bp == null) continue;
                var cn = GetMember(bp.GetType(), "CharacterName", bp);
                if (cn == null) continue;
                string s = null; try { s = cn.ToString(); } catch { }
                if (!string.IsNullOrWhiteSpace(s)) res.Add(s.Trim());
            }
            log.AppendLine("Имён персонажей из игры: " + res.Count);
            return res;
        }

        private static List<string> Choose(HashSet<string> set, HashSet<string> units)
        {
            var known = set.Where(t => units.Contains(t)).ToList();
            if (known.Count > 0) return known;
            return new List<string> { set.OrderBy(t => t.Length).First() };
        }

        public static string Run(string data, Dictionary<string, string> en,
            Dictionary<string, string> cur, string locale, bool overwrite)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Алгоритм: v10 (приоритет имён игры)");
            sb.AppendLine("Язык: " + locale);

            var units = UnitNames(sb);

            var bareNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var root in SafeDirs(data, "Portraits*"))
                foreach (var d in SafeDirs(root, null))
                    bareNames.Add(StripPrefix(Path.GetFileName(d)));

            var resolve = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
            foreach (var kv in en)
            {
                var e = kv.Value;
                if (string.IsNullOrEmpty(e) || !bareNames.Contains(e)) continue;
                string t;
                if (!cur.TryGetValue(kv.Key, out t) || string.IsNullOrWhiteSpace(t)) continue;
                t = t.Trim();
                if (IsJunk(t)) continue;
                HashSet<string> set;
                if (!resolve.TryGetValue(e, out set))
                    resolve[e] = set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                set.Add(t);
            }
            sb.AppendLine("Сопоставлено имён: " + resolve.Count);

            int totalFiles = 0, totalFolders = 0, totalSkipped = 0, totalCreated = 0;
            foreach (var root in SafeDirs(data, "Portraits*"))
            {
                var dirs = SafeDirs(root, null);
                var byName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (var d in dirs)
                {
                    var n = Path.GetFileName(d);
                    if (!byName.ContainsKey(n)) byName[n] = d;
                }
                int files = 0, folders = 0, skipped = 0;
                var created = new List<string>();
                var unmatched = new List<string>();

                foreach (var src in dirs)
                {
                    var name = Path.GetFileName(src);
                    if (!HasImages(src)) continue;
                    var prefix = PrefixOf(name);
                    var bare = StripPrefix(name);

                    List<string> targets = null;
                    HashSet<string> set;
                    if (resolve.TryGetValue(bare, out set))
                    {
                        targets = Choose(set, units);
                    }
                    else if (bare.EndsWith("_Portrait", StringComparison.OrdinalIgnoreCase))
                    {
                        var stem = bare.Substring(0, bare.Length - "_Portrait".Length);
                        string best = null;
                        foreach (var k in resolve.Keys)
                            if (k.Length >= 3 && stem.StartsWith(k, StringComparison.OrdinalIgnoreCase))
                                if (best == null || k.Length > best.Length) best = k;
                        targets = best != null
                            ? Choose(resolve[best], units).Select(t => t + stem.Substring(best.Length) + "_Portrait").ToList()
                            : new List<string> { bare };
                    }
                    else
                    {
                        var idx = bare.LastIndexOf(" - ", StringComparison.Ordinal);
                        if (idx > 0)
                        {
                            var baseName = bare.Substring(0, idx);
                            var suffix = bare.Substring(idx);
                            HashSet<string> bset;
                            targets = resolve.TryGetValue(baseName, out bset)
                                ? Choose(bset, units).Select(t => t + suffix).ToList()
                                : new List<string>();
                            targets.Add(bare);
                        }
                    }

                    if (targets == null || targets.Count == 0)
                    {
                        if (!units.Contains(bare)) unmatched.Add(name);
                        continue;
                    }

                    var touched = false;
                    foreach (var t in targets)
                    {
                        var targetName = prefix != null ? prefix + t : t;
                        string dest;
                        if (!byName.TryGetValue(targetName, out dest))
                        {
                            dest = Path.Combine(root, targetName);
                            try { Directory.CreateDirectory(dest); byName[targetName] = dest; created.Add(targetName); }
                            catch (Exception e) { Main.Log("Create " + dest + ": " + e.Message); continue; }
                        }
                        if (string.Equals(Path.GetFullPath(dest).TrimEnd('\\'),
                                Path.GetFullPath(src).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) continue;
                        var before = files;
                        CopyTree(src, dest, overwrite, ref files, ref skipped);
                        if (files > before) touched = true;
                    }
                    if (touched) folders++;
                }

                sb.AppendLine();
                sb.AppendLine(root);
                sb.AppendLine("  скопировано файлов: " + files + " (папок: " + folders + "), пропущено: " + skipped);
                if (created.Count > 0) sb.AppendLine("  создано: " + string.Join(", ", created.ToArray()));
                if (unmatched.Count > 0) sb.AppendLine("  без соответствия: " + string.Join(", ", unmatched.ToArray()));
                totalFiles += files; totalFolders += folders; totalSkipped += skipped; totalCreated += created.Count;
            }

            sb.AppendLine();
            sb.AppendLine("ИТОГО: файлов " + totalFiles + ", папок " + totalFolders + ", пропущено " + totalSkipped + ", создано " + totalCreated);
            return sb.ToString();
        }
    }
}