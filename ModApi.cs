using System;
using UnityEngine;

namespace ThearPPG
{
    [Serializable]
    public class ModManifest
    {
        public string id, name, version, author, entryAssembly, entryClass;
    }

    public class ModContext
    {
        public ModManifest Manifest { get; internal set; }
        /// <summary>Объект, который переживает смену сцен.</summary>
        public GameObject Host { get; internal set; }
        public void Log(string message) => ThearPPG.Log.Write($"[{Manifest.id}] {message}");
    }
}
