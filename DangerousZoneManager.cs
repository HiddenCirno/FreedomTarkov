using EFT.GameTriggers;
using EFT.Interactive;
using Il2CppInterop.Runtime;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace FreedomTarkov
{
    /// <summary>
    /// 战局开始时扫描场景里的危险区，并按配置开关它们的 SetActive。
    ///
    /// ══════════════════════════════════════════════════════════════════════
    ///  5.0 移植要点（改这个文件前先读）
    ///
    ///  ① **`FindObjectsOfType&lt;T&gt;()` 是泛型方法** —— 原版用了六处。
    ///     IL2CPP 下泛型方法要求实参已被 AOT 实例化，否则是空指针级故障。
    ///     5.0 保留了非泛型 `FindObjectsOfType(Type)`，配合 `Il2CppType.Of&lt;T&gt;()`
    ///     即可完全避开。
    ///
    ///  ② **原版对整场景 Transform 扫了 7 遍**（每类一次 LINQ）。
    ///     地图里 Transform 有上万级，这里压成**一次遍历 + 一次分类**，
    ///     既避开 `Il2CppReferenceArray` 上的 LINQ（泛型集合边界），又快得多。
    ///
    ///  ③ **判空必须带 `.Pointer != IntPtr.Zero`** —— interop 代理上
    ///     `!= null` 判不出「代理非空但底层指针已失效」，
    ///     接着访问成员就是访问违例（不可捕获，进程静默消失）。
    ///
    ///  ④ `FindObjectsOfType` **只返回激活对象**，本来就 inactive 的陷阱找不到。
    ///     这是原版行为，保持一致。
    /// ══════════════════════════════════════════════════════════════════════
    /// </summary>
    public class DangerousZoneManager : MonoBehaviour
    {
        // ⚠ IL2CPP 强制要求：(IntPtr) 构造函数，且类型须先经 ClassInjector 注册
        public DangerousZoneManager(IntPtr ptr) : base(ptr) { }

        // 按类型收集的（组件 → 取其 gameObject）
        private readonly List<GameObject> _sniperZone = new List<GameObject>();
        private readonly List<GameObject> _mineZone = new List<GameObject>();
        private readonly List<GameObject> _mon50 = new List<GameObject>();
        private readonly List<GameObject> _shootGun = new List<GameObject>();

        // 按名字分类的（迷宫陷阱）
        private readonly List<GameObject> _steam = new List<GameObject>();
        private readonly List<GameObject> _fire = new List<GameObject>();
        private readonly List<GameObject> _potion = new List<GameObject>();
        private readonly List<GameObject> _acid = new List<GameObject>();
        private readonly List<GameObject> _spike1 = new List<GameObject>();
        private readonly List<GameObject> _airWall = new List<GameObject>();

        public void Start()
        {
            try
            {
                // ① 按类型收集
                CollectByType<SniperFiringZone>(_sniperZone, "狙击区");
                CollectByType<Minefield>(_mineZone, "雷区");
                CollectByType<MineDirectionalColliders>(_mon50, "阔剑(MineDirectionalColliders)");
                CollectByType<MineDirectional>(_mon50, "阔剑(MineDirectional)");
                CollectByType<HandlerShoot>(_shootGun, "霰弹枪陷阱");

                // ② 按名字分类（一次遍历搞定）
                ClassifyByName();

                // 首次应用状态
                UpdateAllStatus();

                // 订阅设置更改事件，实现 F12 即时生效
                CfgManager.OnSettingsChanged += UpdateAllStatus;

                LogCounts();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[自由塔科夫] 场景扫描异常: {ex}");
            }
        }

        private void OnDestroy()
        {
            CfgManager.OnSettingsChanged -= UpdateAllStatus;
        }

        /// <summary>
        /// 按组件类型收集（非泛型 FindObjectsOfType）。
        ///
        /// 这里的泛型是我自己方法的泛型（托管侧 JIT），不是游戏的原生泛型方法 ——
        /// 真正调用的 `FindObjectsOfType(Type)` 是非泛型重载，安全。
        /// </summary>
        private static void CollectByType<T>(List<GameObject> into, string label) where T : Component
        {
            try
            {
                var arr = UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<T>());
                if (arr == null) return;

                int n = arr.Length;
                for (int i = 0; i < n; i++)
                {
                    var o = arr[i];
                    if (!Ui.Alive(o)) continue;

                    var c = o.TryCast<T>();
                    if (c == null) continue;

                    var go = c.gameObject;
                    if (!Ui.Alive(go)) continue;

                    into.Add(go);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[自由塔科夫] 收集 [{label}] 失败: {e.Message}");
            }
        }

        /// <summary>
        /// 按名字给迷宫陷阱分类。
        ///
        /// ⚠ 原版这里串了 5 次 `FindObjectsOfType&lt;Transform&gt;()` + LINQ，
        ///   也就是把整场景上万个 Transform 扫了 5 遍。这里压成一遍。
        ///
        /// ⚠ 用的是「名字包含」匹配 —— 游戏若改过场景对象命名，对应类别会**静默为空**。
        ///   所以 Start 末尾会打印每类的匹配数量，一看便知。
        /// </summary>
        private void ClassifyByName()
        {
            var all = UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<Transform>());
            if (all == null) return;

            int n = all.Length;
            for (int i = 0; i < n; i++)
            {
                var o = all[i];
                if (!Ui.Alive(o)) continue;

                var t = o.TryCast<Transform>();
                if (t == null) continue;

                var go = t.gameObject;
                if (!Ui.Alive(go)) continue;

                string name;
                try { name = go.name; }
                catch { continue; }
                if (string.IsNullOrEmpty(name)) continue;

                // ⚠ 注意变量名与配置项标签的对应关系是【故意的】：
                //   `_spike1` 收的是 INTERACTIVE_Flame（喷火），
                //   `_fire`   收的是 INTERACTIVE_Spikes（地刺）。
                //   配置项标签 DisableSpike1="关闭喷火陷阱"、DisableFire="关闭地刺陷阱"
                //   与之吻合，所以不是笔误，不要"顺手改正"。
                if (name.Contains("INTERACTIVE_Valve")) _steam.Add(go);
                if (name.Contains("INTERACTIVE_Flame")) _spike1.Add(go);
                if (name.Contains("INTERACTIVE_Spikes")) _fire.Add(go);
                if (name.Contains("INTERACTIVE_Water")) _acid.Add(go);
                if (name.Contains("Luquid_damage")) _potion.Add(go);
                if (IsAirWall(name)) _airWall.Add(go);
            }
        }

        private static bool IsAirWall(string name)
        {
            return name.Contains("Cube (") || name.Contains("Cube(") ||
                   name.Contains("blocker_") ||
                   name.Contains("Cylinder (") || name.Contains("Cylinder(") ||
                   name.Contains("BLOCKER (") || name.Contains("BLOCKER(");
        }

        private void UpdateAllStatus()
        {
            try
            {
                // 配置为 true 表示「移除危险区」，所以 activeSelf 要设成 false
                SetListStatus(_sniperZone, !CfgManager.DisableSnipers.Value);
                SetListStatus(_mineZone, !CfgManager.DisableMines.Value);
                SetListStatus(_mon50, !CfgManager.DisableMon50.Value);
                SetListStatus(_shootGun, !CfgManager.DisableShootGun.Value);

                SetListStatus(_steam, !CfgManager.DisableSteam.Value);
                SetListStatus(_spike1, !CfgManager.DisableSpike1.Value);
                SetListStatus(_fire, !CfgManager.DisableFire.Value);
                SetListStatus(_acid, !CfgManager.DisableAcid.Value);
                SetListStatus(_potion, !CfgManager.DisablePotion.Value);
                SetListStatus(_airWall, !CfgManager.DisableAirWalls.Value);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[自由塔科夫] 应用状态异常: {ex}");
            }
        }

        private static void SetListStatus(List<GameObject> list, bool targetActiveState)
        {
            for (int i = 0; i < list.Count; i++)
            {
                var obj = list[i];
                if (!Ui.Alive(obj)) continue;

                try
                {
                    if (obj.activeSelf != targetActiveState)
                    {
                        obj.SetActive(targetActiveState);
                    }
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[自由塔科夫] 切换对象状态失败: {e.Message}");
                }
            }
        }

        /// <summary>
        /// 把每类的匹配数量打出来。
        ///
        /// 这是本插件最重要的可观测性 —— 原版全靠「名字包含」匹配，
        /// 游戏一改命名就静默失效、玩家只会觉得「功能没生效」。
        /// 有了这几行，一眼就能看出是哪一类变成了 0。
        ///
        /// 注：迷宫那几类在非迷宫地图上为 0 是正常的。
        /// </summary>
        private void LogCounts()
        {
            Debug.Log($"[自由塔科夫] 常规危险区：狙击区 {_sniperZone.Count}，雷区 {_mineZone.Count}，" +
                      $"阔剑 {_mon50.Count}，霰弹枪陷阱 {_shootGun.Count}，空气墙 {_airWall.Count}");
            Debug.Log($"[自由塔科夫] 迷宫陷阱：喷火 {_spike1.Count}，蒸气 {_steam.Count}，" +
                      $"地刺 {_fire.Count}，强酸 {_acid.Count}，毒液 {_potion.Count}");
        }
    }
}
