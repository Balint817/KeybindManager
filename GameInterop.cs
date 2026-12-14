// The only file that names game types. Everything else in the mod works on plain KeyCode values.
#if DUMPCHECK
global using Config = Assets.Scripts.GameCore.Controller.Configs.StandloneCtrlConfig;
global using GameResources = PeroTools2.Resources.ResourcesManager;
global using KeyList = System.Collections.Generic.List<UnityEngine.KeyCode>;
#else
global using Config = Il2CppAssets.Scripts.GameCore.Controller.Configs.StandloneCtrlConfig;
global using GameResources = Il2CppPeroTools2.Resources.ResourcesManager;
global using KeyList = Il2CppSystem.Collections.Generic.List<UnityEngine.KeyCode>;
#endif
