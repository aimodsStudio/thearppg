using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ThearPPG
{
    internal static class Loader
    {
        private static readonly Dictionary<string, byte[]> Libraries = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, Assembly> Loaded = new Dictionary<string, Assembly>(StringComparer.OrdinalIgnoreCase);

        public static void Hook()
        {
            AppDomain.CurrentDomain.AssemblyResolve += Resolve;
            SceneManager.sceneLoaded += OnFirstScene;
        }

        private static void OnFirstScene(Scene scene, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= OnFirstScene;
            var host = new GameObject("ThearPPG") { hideFlags = HideFlags.HideAndDontSave };
            UnityEngine.Object.DontDestroyOnLoad(host);

            host.AddComponent<Overlay>();

            var files = Directory.GetFiles(Path.Combine(Log.GameDir, "mods"), "*.tppg");
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int ok = 0;
            foreach (var file in files)
            {
                try { Load(file, host, ids); ok++; }
                catch (Exception e) { Overlay.Mods.Add(new[] { Path.GetFileName(file), "Ошибка загрузки, подробности в консоли", "" }); Log.Write($"{Path.GetFileName(file)}: не загружен. {e}"); }
            }
            Log.Write($"Загружено модов: {ok} из {files.Length}");
        }

        private static void Load(string path, GameObject host, HashSet<string> ids)
        {
            var zip = Zip.Read(File.ReadAllBytes(path));
            if (!zip.TryGetValue("manifest.json", out var json)) throw new InvalidDataException("нет manifest.json в корне архива");
            var m = JsonUtility.FromJson<ModManifest>(Encoding.UTF8.GetString(json).TrimStart('\uFEFF'));

            foreach (var value in new[] { m.id, m.name, m.version, m.author, m.entryAssembly, m.entryClass })
                if (string.IsNullOrWhiteSpace(value)) throw new InvalidDataException("в manifest.json не заполнены все поля");
            if (!Regex.IsMatch(m.id, @"^[A-Za-z0-9_.\-]+$")) throw new InvalidDataException("недопустимый id: " + m.id);
            if (ids.Contains(m.id)) throw new InvalidDataException("дубликат id: " + m.id);
            if (!zip.TryGetValue(m.entryAssembly, out var dll)) throw new InvalidDataException("в архиве нет " + m.entryAssembly);

            foreach (var entry in zip)
                if (entry.Key.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                    Libraries[Path.GetFileNameWithoutExtension(entry.Key)] = entry.Value;

            var assembly = Assembly.Load(dll);
            Loaded[assembly.GetName().Name] = assembly;
            var type = assembly.GetType(m.entryClass, true);

            const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;
            var method = type.GetMethod("Initialize", flags, null, new[] { typeof(ModContext) }, null)
                         ?? type.GetMethod("Initialize", flags, null, Type.EmptyTypes, null);
            if (method == null) throw new MissingMethodException(m.entryClass, "Initialize");

            var target = method.IsStatic ? null : Activator.CreateInstance(type);
            var args = method.GetParameters().Length == 0 ? null : new object[] { new ModContext { Manifest = m, Host = host } };
            method.Invoke(target, args);
            ids.Add(m.id);
            Overlay.Mods.Add(new[] { m.name, $"версия {m.version}, автор {m.author}", "ok" });
            Log.Write($"{m.name} {m.version} ({m.author}) загружен");
        }

        private static Assembly Resolve(object sender, ResolveEventArgs args)
        {
            string name = new AssemblyName(args.Name).Name;
            if (name == "ThearPPG") return typeof(Loader).Assembly;
            if (Loaded.TryGetValue(name, out var assembly)) return assembly;
            return Libraries.TryGetValue(name, out var bytes) ? Loaded[name] = Assembly.Load(bytes) : null;
        }
    }
}
