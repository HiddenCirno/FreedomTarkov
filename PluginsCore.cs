using BepInEx;
using BepInEx.Configuration;
using EFT;
using HarmonyLib;
using System;
using System.IO;
using System.Reflection;

namespace FreedomTarkov
{
    [BepInPlugin(PluginsInfo.GUID, PluginsInfo.NAME, PluginsInfo.VERSION)]
    public class PluginsCore : BaseUnityPlugin
    {
        public static Player CorrectPlayer { get; set; }
        public static string CorrectGroupId { get; set; }
        public static GameWorld CorrectGameWorld { get; set; }

        public static string dllPath = Assembly.GetExecutingAssembly().Location;
        public static string pluginDir = Path.GetDirectoryName(dllPath);
        public void Awake()
        {
            CfgLocaleManager.Initialize(Config);
            CfgManager.Initialize(Config);

            var harmony = new Harmony(PluginsInfo.GUID);
            harmony.PatchAll();
        }
        public void Start()
        {
        }
        public void Update()
        {
        }
        public void OnGUI()
        {
        }
    }

    //游戏启动Patch, 用于捕获关键实例
    [HarmonyPatch(typeof(GameWorld), nameof(GameWorld.OnGameStarted))]
    public class GameStartPatch
    {
        [HarmonyPostfix]
        public static void Postfix(GameWorld __instance)
        {
            PluginsCore.CorrectGameWorld = __instance;
            PluginsCore.CorrectPlayer = __instance.MainPlayer;
            PluginsCore.CorrectGroupId = __instance.MainPlayer.Profile?.Info?.GroupId ?? "";

            if (__instance.gameObject.GetComponent<DangerousZoneManager>() == null)
            {
                __instance.gameObject.AddComponent<DangerousZoneManager>();
            }
        }
    }
}
