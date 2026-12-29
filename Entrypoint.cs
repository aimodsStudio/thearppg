using System;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Doorstop
{
    internal static class Entrypoint
    {
        // Вызывается Doorstop до инициализации Unity: здесь нельзя трогать Unity API.
        public static void Start()
        {
            try
            {
                ThearPPG.Log.Init();
                if (AppDomain.CurrentDomain.GetAssemblies().Any(IsGame)) Hook();
                else AppDomain.CurrentDomain.AssemblyLoad += OnAssemblyLoad;
            }
            catch (Exception e) { ThearPPG.Log.Write("Ошибка старта: " + e); }
        }

        private static bool IsGame(System.Reflection.Assembly a) => a.GetName().Name == "Assembly-CSharp";

        private static void OnAssemblyLoad(object sender, AssemblyLoadEventArgs args)
        {
            if (!IsGame(args.LoadedAssembly)) return;
            AppDomain.CurrentDomain.AssemblyLoad -= OnAssemblyLoad;
            try { Hook(); }
            catch (Exception e) { ThearPPG.Log.Write("Ошибка хука: " + e); }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Hook() => ThearPPG.Loader.Hook();
    }
}
