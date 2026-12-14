using System;
using MelonLoader;

namespace KeybindManager
{
    public class ModMain : MelonMod
    {
        public override void OnUpdate()
        {
            KeybindListener.UpdateAll();
        }

        public override void OnSceneWasLoaded(int buildIndex, string sceneName)
        {
            // The settings only load once the menu scene exists. If the first try failed, try again here.
            if (sceneName == "UISystem_PC" && !MDKeybinds.LastKeybindReloadSuccess)
            {
                MDKeybinds.RefreshSettings();
            }
        }
    }
}
