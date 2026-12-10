using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityModManagerNet;

namespace PortraitPackLocalizer
{
    public static class Main
    {
        public static UnityModManager.ModEntry.ModLogger Logger;
        private static string _status;
        private static string _report = "";
        private static Vector2 _scroll;
        private static int _lang;
        private static string[] _langs = { "auto" };
        private static bool _overwrite;
        private static string _gameLocale;

        public static bool Load(UnityModManager.ModEntry modEntry)
        {
            Logger = modEntry.Logger;
            modEntry.OnGUI = OnGUI;
            try
            {
                var list = new List<string> { "auto" };
                foreach (var f in Directory.GetFiles(LocDir(), "*.json"))
                {
                    var n = Path.GetFileNameWithoutExtension(f);
                    if (Regex.IsMatch(n, "^[a-z]{2}[A-Z]{2}$")) list.Add(n);
                }
                _langs = list.ToArray();
            }
            catch (Exception e) { Log("Init error: " + e); }
            return true;
        }

        private static string LocDir()
        {
            return Path.Combine(Application.dataPath, "StreamingAssets", "Localization");
        }

        public static void Log(string s)
        {
            try { if (Logger != null) Logger.Log(s); } catch { }
        }

        private static string GameLocale()
        {
            if (_gameLocale != null) return _gameLocale;
            try
            {
                var t = Type.GetType("Kingmaker.Localization.LocalizationManager, Assembly-CSharp");
                if (t != null)
                    foreach (var name in new[] { "CurrentLocale", "CurrentLanguage", "Locale", "Language" })
                    {
                        var flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
                        var p = t.GetProperty(name, flags);
                        var f = p == null ? t.GetField(name, flags) : null;
                        var val = p != null ? p.GetValue(null) : f != null ? f.GetValue(null) : null;
                        if (val == null) continue;
                        var s = val.ToString();
                        if (Regex.IsMatch(s, "^[a-z]{2}[A-Z]{2}$")) { _gameLocale = s; return s; }
                        switch (s.ToLowerInvariant())
                        {
                            case "russian": _gameLocale = "ruRU"; return _gameLocale;
                            case "german": _gameLocale = "deDE"; return _gameLocale;
                            case "french": _gameLocale = "frFR"; return _gameLocale;
                            case "english": _gameLocale = "enGB"; return _gameLocale;
                            case "spanish": _gameLocale = "esES"; return _gameLocale;
                            case "portuguese": case "brazilianportuguese": _gameLocale = "ptBR"; return _gameLocale;
                            case "japanese": _gameLocale = "jaJP"; return _gameLocale;
                            case "simplifiedchinese": case "chinese": _gameLocale = "zhCN"; return _gameLocale;
                            case "traditionalchinese": _gameLocale = "zhTW"; return _gameLocale;
                        }
                    }
            }
            catch { }
            return "enGB";
        }

        private static void OnGUI(UnityModManager.ModEntry modEntry)
        {
            var ui = GameLocale();
            if (_status == null) _status = Ui.Get(ui, "init");
            GUILayout.Label(Ui.Get(ui, "title"));
            GUILayout.BeginHorizontal();
            GUILayout.Label(Ui.Get(ui, "lang"), GUILayout.Width(70));
            var display = (string[])_langs.Clone();
            display[0] = Ui.Get(ui, "auto");
            _lang = GUILayout.Toolbar(_lang, display);
            GUILayout.EndHorizontal();
            _overwrite = GUILayout.Toggle(_overwrite, Ui.Get(ui, "overwrite"));
            if (GUILayout.Button(Ui.Get(ui, "button"), GUILayout.Width(260)))
            {
                try { Run(ui); }
                catch (Exception e) { _status = Ui.Get(ui, "error") + e.Message; Log(e.ToString()); }
            }
            GUILayout.Label(_status);
            _scroll = GUILayout.BeginScrollView(_scroll, GUILayout.Height(220));
            GUILayout.Label(_report);
            GUILayout.EndScrollView();
        }

        private static void Run(string ui)
        {
            var data = Application.persistentDataPath;
            var locDir = LocDir();
            var en = Loc.Load(Path.Combine(locDir, "enGB.json"));
            if (en.Count == 0) { _status = Ui.Get(ui, "errEn"); return; }
            var locale = _lang > 0 ? _langs[_lang] : Loc.DetectLocale(locDir, data, en);
            if (locale == "enGB") { _status = Ui.Get(ui, "errPick"); return; }
            var cur = Loc.Load(Path.Combine(locDir, locale + ".json"));
            if (cur.Count == 0) { _status = string.Format(Ui.Get(ui, "errLocale"), locale); return; }
            _report = Localizer.Run(data, en, cur, locale, _overwrite);
            _status = string.Format(Ui.Get(ui, "done"), locale);
        }
    }

    public static class Ui
    {
        private static readonly string[] Locales = { "enGB", "ruRU", "frFR", "deDE", "zhCN", "zhTW", "esES", "ptBR", "jaJP" };
        private static readonly Dictionary<string, string[]> T = new Dictionary<string, string[]>();
        private static void Add(string key, params string[] vals) { T[key] = vals; }

        static Ui()
        {
            Add("title",
                "Copy English portrait folders into your game language",
                "Перенос английских папок портретов на язык игры",
                "Copier les dossiers de portraits anglais vers la langue du jeu",
                "Englische Porträt-Ordner in die Spielsprache übertragen",
                "将英文肖像文件夹转换为游戏语言",
                "將英文肖像資料夾轉換為遊戲語言",
                "Copiar las carpetas de retratos en inglés al idioma del juego",
                "Copiar pastas de retratos em inglês para o idioma do jogo",
                "英語のポートレートフォルダをゲームの言語に変換");
            Add("lang", "Language:", "Язык:", "Langue :", "Sprache:", "语言：", "語言：", "Idioma:", "Idioma:", "言語：");
            Add("auto", "auto", "авто", "auto", "auto", "自动", "自動", "auto", "auto", "自動");
            Add("overwrite",
                " Overwrite existing images",
                " Перезаписывать уже существующие картинки",
                " Écraser les images existantes",
                " Vorhandene Bilder überschreiben",
                " 覆盖已有图片",
                " 覆寫現有圖片",
                " Sobrescribir imágenes existentes",
                " Substituir imagens existentes",
                " 既存の画像を上書き");
            Add("button",
                "Localize portrait packs",
                "Локализовать паки портретов",
                "Localiser les packs de portraits",
                "Porträt-Packs lokalisieren",
                "本地化肖像包",
                "本地化肖像包",
                "Localizar packs de retratos",
                "Localizar pacotes de retratos",
                "ポートレートパックをローカライズ");
            Add("init",
                "Recommended: press 'Create all NPC portrait dirs' in the base mod first, then press the button below.",
                "Рекомендуется: сначала нажми «Create all NPC portrait dirs» в оригинальном моде, потом кнопку ниже.",
                "Recommandé : appuyez d'abord sur « Create all NPC portrait dirs » dans le mod d'origine, puis sur le bouton ci-dessous.",
                "Empfohlen: Drücke zuerst 'Create all NPC portrait dirs' im Original-Mod, dann den Button unten.",
                "建议：先在原模组中点击「Create all NPC portrait dirs」，再点击下方按钮。",
                "建議：先在原模組中點擊「Create all NPC portrait dirs」，再點擊下方按鈕。",
                "Recomendado: pulsa primero 'Create all NPC portrait dirs' en el mod base y luego el botón de abajo.",
                "Recomendado: pressione primeiro 'Create all NPC portrait dirs' no mod base e depois o botão abaixo.",
                "推奨：先にベースMODで「Create all NPC portrait dirs」を押してから、下のボタンを押してください。");
            Add("errEn",
                "Failed to read enGB.json. See Unity Mod Manager log.",
                "Не прочитан enGB.json. Смотри лог Unity Mod Manager.",
                "Impossible de lire enGB.json. Voir le journal Unity Mod Manager.",
                "enGB.json konnte nicht gelesen werden. Siehe Unity Mod Manager-Log.",
                "无法读取 enGB.json。请查看 Unity Mod Manager 日志。",
                "無法讀取 enGB.json。請查看 Unity Mod Manager 日誌。",
                "No se pudo leer enGB.json. Consulta el registro de Unity Mod Manager.",
                "Falha ao ler enGB.json. Veja o log do Unity Mod Manager.",
                "enGB.json を読み込めません。Unity Mod Manager のログを確認してください。");
            Add("errPick",
                "Language not detected or English. Pick a language above.",
                "Язык не определён или английский. Выбери язык кнопками выше.",
                "Langue non détectée ou anglais. Choisissez une langue ci-dessus.",
                "Sprache nicht erkannt oder Englisch. Wähle oben eine Sprache.",
                "未检测到语言或为英语。请在上方选择语言。",
                "未偵測到語言或為英語。請在上方選擇語言。",
                "Idioma no detectado o inglés. Elige un idioma arriba.",
                "Idioma não detectado ou inglês. Escolha um idioma acima.",
                "言語を検出できないか英語です。上で言語を選択してください。");
            Add("errLocale",
                "Failed to read {0}.json. See Unity Mod Manager log.",
                "Не прочитан {0}.json. Смотри лог Unity Mod Manager.",
                "Impossible de lire {0}.json. Voir le journal Unity Mod Manager.",
                "{0}.json konnte nicht gelesen werden. Siehe Unity Mod Manager-Log.",
                "无法读取 {0}.json。请查看 Unity Mod Manager 日志。",
                "無法讀取 {0}.json。請查看 Unity Mod Manager 日誌。",
                "No se pudo leer {0}.json. Consulta el registro de Unity Mod Manager.",
                "Falha ao ler {0}.json. Veja o log do Unity Mod Manager.",
                "{0}.json を読み込めません。Unity Mod Manager のログを確認してください。");
            Add("done",
                "Done. Language: {0}. Report below.",
                "Готово. Язык: {0}. Отчёт ниже.",
                "Terminé. Langue : {0}. Rapport ci-dessous.",
                "Fertig. Sprache: {0}. Bericht unten.",
                "完成。语言：{0}。报告见下方。",
                "完成。語言：{0}。報告見下方。",
                "Hecho. Idioma: {0}. Informe abajo.",
                "Concluído. Idioma: {0}. Relatório abaixo.",
                "完了。言語：{0}。レポートは下にあります。");
            Add("error", "Error: ", "Ошибка: ", "Erreur : ", "Fehler: ", "错误：", "錯誤：", "Error: ", "Erro: ", "エラー：");
        }

        public static string Get(string locale, string key)
        {
            string[] vals;
            if (!T.TryGetValue(key, out vals)) return key;
            var i = Array.IndexOf(Locales, locale);
            if (i < 0 || i >= vals.Length || string.IsNullOrEmpty(vals[i])) i = 0;
            return vals[i];
        }
    }
}