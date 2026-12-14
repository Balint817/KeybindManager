using System;
using System.Collections.Generic;
using MelonLoader;
using UnityEngine;

namespace KeybindManager
{
    public static partial class MDKeybinds
    {
        /// <summary>Reads the bindings of the active control scheme. Without a config the game's own copy is loaded.</summary>
        internal static void RefreshSettings(Config config = null)
        {
            try
            {
                config ??= GameResources.instance.LoadFromName<Config>("InputStandlone");
                var buttons = config.buttonKeyEnties[config.CurrentProposal];
                ApplyAll(Copy(buttons["BattleAir"]), Copy(buttons["BattleGround"]), Copy(buttons["Fever"]));
            }
            catch (Exception ex)
            {
                Failed();
                MelonLogger.Error("KeybindManager could not read the game's keybinds: " + ex);
            }
            finally
            {
                InvokeOnReload();
            }
        }

        private static List<KeyCode> Copy(KeyList source)
        {
            var result = new List<KeyCode>(source.Count);
            for (int i = 0; i < source.Count; i++)
            {
                result.Add(source[i]);
            }
            return result;
        }
    }
}
