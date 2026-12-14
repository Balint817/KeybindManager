using System;
using HarmonyLib;
using MelonLoader;

#if DUMPCHECK
using Panel = PnlInputPc;
#else
using Panel = Il2Cpp.PnlInputPc;
#endif

namespace KeybindManager.Patches
{
    /// <summary>The player may change the controls on this page. Reread them once it closes.</summary>
    [HarmonyPatch(typeof(Panel), nameof(Panel.OnDisablePnl))]
    internal static class PnlInputDisablePatch
    {
        private static void Postfix(Panel __instance)
        {
            try
            {
#if DUMPCHECK
                var field = typeof(Panel).GetField("m_Config", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
                MDKeybinds.RefreshSettings((Config)field.GetValue(__instance));
#else
                MDKeybinds.RefreshSettings(__instance.m_Config);
#endif
            }
            catch (Exception ex)
            {
                MelonLogger.Error(ex.ToString());
            }
        }
    }
}
