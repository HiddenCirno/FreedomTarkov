using BepInEx;
using BepInEx.Unity.IL2CPP;
using EFT;
using HarmonyLib;
using Il2CppInterop.Runtime.Injection;
using System;
using System.IO;
using System.Reflection;

namespace FreedomTarkov
{
    /// <summary>
    /// FreedomTarkov (自由塔科夫) —— SPT 5.0 (BepInEx 6 / Unity IL2CPP) 移植版。
    ///
    /// ══════════════ 与原版（4.x / Mono）的差异 ══════════════
    ///
    ///   1. `BaseUnityPlugin` → `BasePlugin`，入口 `Awake()` → `Load()`
    ///      （BasePlugin **不是** MonoBehaviour —— 原版那三个空的
    ///        Start/Update/OnGUI 在 5.0 里根本不会被调用，已删除）
    ///   2. `harmony.PatchAll()`（无参，扫整个程序集）→ 显式 `PatchAll(typeof(GameStartPatch))`
    ///   3. 自定义 MonoBehaviour 必须先注册进 il2cpp 域才能 AddComponent
    /// </summary>
    [BepInPlugin(PluginsInfo.GUID, PluginsInfo.NAME, PluginsInfo.VERSION)]
    [BepInProcess("EscapeFromTarkov.exe")]
    public class PluginsCore : BasePlugin
    {
        public static Player CorrectPlayer { get; set; }
        public static string CorrectGroupId { get; set; }
        public static GameWorld CorrectGameWorld { get; set; }

        public static string dllPath = Assembly.GetExecutingAssembly().Location;
        public static string pluginDir = Path.GetDirectoryName(dllPath);

        public override void Load()
        {
            Log.LogInfo("自由塔科夫 (5.0 移植版) 正在加载...");

            try
            {
                CfgLocaleManager.Initialize(Config);
                CfgManager.Initialize(Config);
                Log.LogInfo($"[自由塔科夫] 配置已就绪，菜单语言 = {CfgLocaleManager.CurrentLanguage?.Value}");
            }
            catch (Exception ex)
            {
                Log.LogError($"[自由塔科夫] 配置初始化失败: {ex}");
            }

            // ★ IL2CPP：托管侧新增的 MonoBehaviour 必须先注册，否则 AddComponent 挂不上
            try
            {
                ClassInjector.RegisterTypeInIl2Cpp(typeof(DangerousZoneManager));
                Log.LogInfo("[自由塔科夫] 已注入组件类型: DangerousZoneManager");
            }
            catch (Exception ex)
            {
                Log.LogWarning($"[自由塔科夫] 注入 DangerousZoneManager 失败（重复注册可忽略）: {ex.Message}");
            }

            try
            {
                new Harmony(PluginsInfo.GUID).PatchAll(typeof(GameStartPatch));
                Log.LogInfo("[自由塔科夫] 战局启动补丁挂载成功");
            }
            catch (Exception ex)
            {
                // 挂不上必须吵出来，不能静默
                Log.LogError($"[自由塔科夫] 补丁挂载失败，功能将不可用: {ex}");
            }
        }
    }

    /// <summary>
    /// 游戏启动 Patch, 用于捕获关键实例。
    ///
    /// ⚠ 不用 `nameof(GameWorld.OnGameStarted)` —— `OnGameStarted` 在游戏里是
    ///   protected/private，`nameof` 要求编译期可见性，直接编译不过
    ///   （FACT.md 里 `Handbook.IsDataKnown` 的同一个坑）。用字符串 + AccessTools。
    /// </summary>
    [HarmonyPatch]
    public class GameStartPatch
    {
        private static MethodBase TargetMethod()
        {
            var m = AccessTools.Method(typeof(GameWorld), "OnGameStarted");
            if (m == null)
            {
                // 返回 null 会让 PatchAll 静默通过、整个插件失效
                throw new MissingMethodException("GameWorld.OnGameStarted 未找到");
            }
            return m;
        }

        [HarmonyPostfix]
        public static void Postfix(GameWorld __instance)
        {
            try
            {
                if (__instance == null) return;

                PluginsCore.CorrectGameWorld = __instance;

                var player = __instance.MainPlayer;
                PluginsCore.CorrectPlayer = player;
                PluginsCore.CorrectGroupId = player?.Profile?.Info?.GroupId ?? "";

                var go = __instance.gameObject;
                if (go == null) return;

                // 已经挂过就不重复挂（非泛型 GetComponent）
                if (Ui.Comp<DangerousZoneManager>(go) != null) return;

                var mgr = Ui.Add<DangerousZoneManager>(go);
                if (mgr == null)
                {
                    UnityEngine.Debug.LogError("[自由塔科夫] DangerousZoneManager 挂载失败，危险区不会被处理");
                }
                else
                {
                    UnityEngine.Debug.Log("[自由塔科夫] 危险区管理器已挂载，开始扫描场景");
                }
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError($"[自由塔科夫] 战局启动处理异常: {ex}");
            }
        }
    }
}
