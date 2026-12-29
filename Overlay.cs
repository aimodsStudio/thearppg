using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

namespace ThearPPG
{
    internal class Overlay : MonoBehaviour
    {
        public static readonly List<string[]> Mods = new List<string[]>();
        private const float StudioTime = 2.5f, TotalTime = 6f;

        private Texture2D thear, studio;
        private string domain = "";
        private float start = -1, nextScan;
        private bool menu, intro = true, hinted;
        private Vector2 scroll;
        private int tab, nextTab;
        private string[] shown = new string[0];
        private string command = "";
        private Rect window;
        private GUIStyle frame, card, tabOff, tabOn, input, title, line, dim;
        private GUIStyle big, mid, small;

        private static string Asset(string name) => Path.Combine(Log.GameDir, "ThearPPG", name);

        private void Awake()
        {
            Application.logMessageReceived += OnUnityLog;
            try
            {
                thear = LoadPng("thear.png");
                studio = LoadPng("studiominus.png");
                if (File.Exists(Asset("domain.txt"))) domain = File.ReadAllText(Asset("domain.txt")).Trim();
            }
            catch (Exception e) { Log.Write("Ресурсы титров не загружены: " + e.Message); }
        }

        private static Texture2D LoadPng(string name)
        {
            if (!File.Exists(Asset(name))) return null;
            var texture = new Texture2D(2, 2) { hideFlags = HideFlags.HideAndDontSave };
            ImageConversion.LoadImage(texture, File.ReadAllBytes(Asset(name)));
            return texture;
        }

        private void Update()
        {
            if (Time.unscaledTime < nextScan) return;
            nextScan = Time.unscaledTime + 1f;
            try { AddHint(); }
            catch (Exception e) { Log.Write("Подсказка: " + e.Message); nextScan = float.MaxValue; }
        }

        private void OnDestroy() => Application.logMessageReceived -= OnUnityLog;

        private void OnUnityLog(string message, string stack, LogType type)
        {
            Log.Remember($"[Unity {type}] {message}");
            if (menu && tab == 1) scroll.y = float.MaxValue;
        }

        // Дописываем ThearPPG в список "Registered mod loaders" на экране information.
        private void AddHint()
        {
            foreach (var component in FindObjectsOfType<MonoBehaviour>())
            {
                var property = component.GetType().GetProperty("text", BindingFlags.Public | BindingFlags.Instance, null, typeof(string), Type.EmptyTypes, null);
                if (property == null || !property.CanWrite) continue;
                var text = property.GetValue(component) as string;
                if (text == null || text.Contains("ThearPPG")) continue;
                var plain = Regex.Replace(text, "<.*?>", "").Trim();
                // Список может быть отдельной надписью ("Lua ...") или частью блока с заголовком.
                bool list = plain.StartsWith("Lua (") || (plain.Contains("Registered mod loaders") && plain.Contains("Lua ("));
                if (!list) continue;
                property.SetValue(component, text.TrimEnd() + "\nThearPPG (F9 — моды)");
                if (!hinted) Log.Write("Подсказка добавлена в объект " + component.name);
                hinted = true;
            }
        }

        private static GUIStyle Style(int size, FontStyle font)
        {
            var style = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = font, alignment = TextAnchor.MiddleCenter };
            style.normal.textColor = Color.white;
            return style;
        }

        private void OnGUI()
        {
            if (big == null)
            {
                big = Style(84, FontStyle.Bold);
                mid = Style(32, FontStyle.Normal);
                small = Style(24, FontStyle.Normal);
                BuildSkin();
                window = new Rect(Screen.width / (Screen.height / 1080f) / 2 - 450, 190, 900, 700);
            }
            float scale = Screen.height / 1080f, width = Screen.width / scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            GUI.depth = -1000;

            var e = Event.current;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.F9) { menu = !menu; e.Use(); }

            if (intro) DrawIntro(width);
            else if (menu) window = GUI.Window(0x7EA2, window, DrawMenu, GUIContent.none, frame);
        }

        private void DrawIntro(float width)
        {
            if (start < 0) start = Time.unscaledTime;
            float t = Time.unscaledTime - start;
            if (t >= TotalTime) { intro = false; return; }

            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(0, 0, width, 1080), Texture2D.whiteTexture);

            bool first = t < StudioTime;
            float from = first ? 0 : StudioTime, to = first ? StudioTime : TotalTime;
            float alpha = Mathf.Clamp01(Mathf.Min(t - from, to - t) / 0.6f);
            GUI.color = new Color(1, 1, 1, alpha);

            if (first)
            {
                if (studio != null) GUI.DrawTexture(new Rect(width / 2 - 300, 340, 600, 400), studio, ScaleMode.ScaleToFit);
                else GUI.Label(new Rect(0, 480, width, 120), "studio minus", big);
            }
            else
            {
                if (thear != null) GUI.DrawTexture(new Rect(width / 2 - 200, 180, 400, 400), thear, ScaleMode.ScaleToFit);
                GUI.Label(new Rect(0, 600, width, 120), "ThearPPG", big);
                GUI.Label(new Rect(0, 720, width, 50), "made by itry", mid);
            }
            GUI.Label(new Rect(0, 1000, width, 40), domain, small);
            GUI.color = Color.white;
        }

        private static Texture2D Fill(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var color);
            var texture = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }

        private static GUIStyle Box(string background, string foreground, int size, TextAnchor anchor)
        {
            var style = new GUIStyle { fontSize = size, alignment = anchor, wordWrap = true, richText = false };
            style.padding = new RectOffset(14, 14, 8, 8);
            style.margin = new RectOffset(0, 0, 0, 8);
            if (background != null) style.normal.background = style.hover.background = style.focused.background = Fill(background);
            ColorUtility.TryParseHtmlString(foreground, out var color);
            style.normal.textColor = style.hover.textColor = style.focused.textColor = color;
            return style;
        }

        private void BuildSkin()
        {
            frame = Box("#1b2029f5", "#ffffff", 20, TextAnchor.UpperLeft);
            frame.onNormal.background = frame.normal.background;
            frame.padding = new RectOffset(24, 24, 20, 20);
            card = Box("#262e3b", "#ffffff", 24, TextAnchor.MiddleLeft);
            tabOff = Box("#262e3b", "#9aa7b8", 22, TextAnchor.MiddleCenter);
            tabOn = Box("#f2b705", "#1b2029", 22, TextAnchor.MiddleCenter);
            input = Box("#0f1319", "#ffffff", 20, TextAnchor.MiddleLeft);
            title = Box(null, "#ffffff", 34, TextAnchor.MiddleLeft);
            line = Box(null, "#d5dde8", 17, TextAnchor.UpperLeft);
            line.margin = new RectOffset();
            line.padding = new RectOffset(4, 4, 2, 2);
            dim = Box(null, "#9aa7b8", 18, TextAnchor.MiddleLeft);
        }

        private void DrawMenu(int id)
        {
            var e = Event.current;
            // Меняем содержимое только на Layout, иначе IMGUI сбивается со счёта элементов.
            if (e.type == EventType.Layout) { tab = nextTab; shown = Log.History.ToArray(); }
            bool enter = e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter);

            GUILayout.BeginHorizontal();
            if (thear != null) GUILayout.Label(thear, GUILayout.Width(80), GUILayout.Height(70));
            GUILayout.Label("ThearPPG", title, GUILayout.Height(70));
            if (GUILayout.Button("Закрыть (F9)", tabOff, GUILayout.Width(180))) menu = false;
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button($"Моды ({Mods.Count})", tab == 0 ? tabOn : tabOff)) { nextTab = 0; scroll = Vector2.zero; }
            if (GUILayout.Button("Консоль", tab == 1 ? tabOn : tabOff)) { nextTab = 1; scroll.y = float.MaxValue; }
            GUILayout.EndHorizontal();

            scroll = GUILayout.BeginScrollView(scroll);
            if (tab == 0)
            {
                if (Mods.Count == 0) GUILayout.Label("Моды не найдены. Положите .tppg в папку mods.", card);
                foreach (var mod in Mods)
                {
                    GUILayout.BeginVertical(card);
                    GUILayout.Label((mod[2] == "ok" ? "" : "⚠ ") + mod[0], title);
                    GUILayout.Label(mod[1], dim);
                    GUILayout.EndVertical();
                }
            }
            else
                foreach (var entry in shown) GUILayout.Label(entry, line);
            GUILayout.EndScrollView();

            if (tab == 1)
            {
                GUILayout.BeginHorizontal();
                command = GUILayout.TextField(command, 100, input, GUILayout.Height(40));
                if (GUILayout.Button("Выполнить", tabOn, GUILayout.Width(170)) || enter) Run();
                GUILayout.EndHorizontal();
                GUILayout.Label("Команды: help, mods, clear, time 0.5", dim);
            }
            GUI.DragWindow(new Rect(0, 0, 10000, 90));
        }

        private void Run()
        {
            var parts = command.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            command = "";
            if (parts.Length == 0) return;
            float value;
            if (parts[0] == "clear") Log.History.Clear();
            else if (parts[0] == "help") Log.Remember("help, mods, clear, time <0..10>");
            else if (parts[0] == "mods") foreach (var mod in Mods) Log.Remember(mod[0] + ": " + mod[1]);
            else if (parts[0] == "time" && parts.Length == 2 && float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out value) && value >= 0 && value <= 10)
            {
                Time.timeScale = value;
                Log.Remember("Скорость времени: " + parts[1]);
            }
            else Log.Remember("Неизвестная команда. Введите help");
            scroll.y = float.MaxValue;
        }
    }
}
