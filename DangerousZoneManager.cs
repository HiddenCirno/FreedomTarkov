using EFT.GameTriggers;
using EFT.Interactive;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FreedomTarkov
{
    class DangerousZoneManager : MonoBehaviour
    {
        // 严格按照原代码的列表划分
        private List<SniperFiringZone> _sniperZone = new List<SniperFiringZone>();
        private List<Minefield> _mineZone = new List<Minefield>();
        private List<MineDirectionalColliders> Mon50Zones1 = new List<MineDirectionalColliders>();
        private List<MineDirectional> Mon50Zones2 = new List<MineDirectional>();
        private List<HandlerShoot> ShootGun = new List<HandlerShoot>();

        private List<GameObject> Steam = new List<GameObject>();
        private List<GameObject> Fire = new List<GameObject>();
        private List<GameObject> Potion = new List<GameObject>();
        private List<GameObject> Acid = new List<GameObject>();
        private List<GameObject> Spike1 = new List<GameObject>();
        private List<GameObject> AirWall = new List<GameObject>();

        public void Start()
        {
            // --- 还原原本的同步搜索模式 ---
            _sniperZone = new List<SniperFiringZone>(FindObjectsOfType<SniperFiringZone>());
            _mineZone = new List<Minefield>(FindObjectsOfType<Minefield>());
            Mon50Zones1 = new List<MineDirectionalColliders>(FindObjectsOfType<MineDirectionalColliders>());
            Mon50Zones2 = new List<MineDirectional>(FindObjectsOfType<MineDirectional>());
            ShootGun = new List<HandlerShoot>(FindObjectsOfType<HandlerShoot>());

            List<Transform> AllObjects = new List<Transform>(FindObjectsOfType<Transform>());

            Steam = AllObjects
                .Where(t => t.gameObject.name.Contains("INTERACTIVE_Valve"))
                .Select(t => t.gameObject).ToList();

            Spike1 = AllObjects
                .Where(t => t.gameObject.name.Contains("INTERACTIVE_Flame"))
                .Select(t => t.gameObject).ToList();

            Fire = AllObjects
                .Where(t => t.gameObject.name.Contains("INTERACTIVE_Spikes"))
                .Select(t => t.gameObject).ToList();

            Acid = AllObjects
                .Where(t => t.gameObject.name.Contains("INTERACTIVE_Water"))
                .Select(t => t.gameObject).ToList();

            Potion = AllObjects
                .Where(t => t.gameObject.name.Contains("Luquid_damage"))
                .Select(t => t.gameObject).ToList();

            AirWall = AllObjects
                .Where(t => t.gameObject.name.Contains("Cube (") || t.gameObject.name.Contains("Cube(") ||
                            t.gameObject.name.Contains("blocker_") || t.gameObject.name.Contains("Cylinder (") ||
                            t.gameObject.name.Contains("Cylinder(") || t.gameObject.name.Contains("BLOCKER (") ||
                            t.gameObject.name.Contains("BLOCKER("))
                .Select(t => t.gameObject).ToList();

            // 首次应用状态
            UpdateAllStatus();

            // 订阅设置更改事件，实现F12即时生效
            CfgManager.OnSettingsChanged += UpdateAllStatus;
        }

        private void OnDestroy()
        {
            CfgManager.OnSettingsChanged -= UpdateAllStatus;
        }

        private void UpdateAllStatus()
        {
            // 根据配置项的布尔值决定目标状态 (true表示关闭危险区，所以activeSelf应该设为false)
            SetListStatus(_sniperZone.Select(x => x.gameObject), !CfgManager.DisableSnipers.Value);
            SetListStatus(_mineZone.Select(x => x.gameObject), !CfgManager.DisableMines.Value);
            SetListStatus(Mon50Zones1.Select(x => x.gameObject), !CfgManager.DisableMon50.Value);
            SetListStatus(Mon50Zones2.Select(x => x.gameObject), !CfgManager.DisableMon50.Value);

            SetListStatus(ShootGun.Select(x => x.gameObject), !CfgManager.DisableShootGun.Value);
            SetListStatus(Steam, !CfgManager.DisableSteam.Value);
            SetListStatus(Spike1, !CfgManager.DisableSpike1.Value);
            SetListStatus(Fire, !CfgManager.DisableFire.Value);
            SetListStatus(Acid, !CfgManager.DisableAcid.Value);
            SetListStatus(Potion, !CfgManager.DisablePotion.Value);
            SetListStatus(AirWall, !CfgManager.DisableAirWalls.Value);
        }

        // 统一的状态切换器
        private void SetListStatus(IEnumerable<GameObject> list, bool targetActiveState)
        {
            foreach (var obj in list)
            {
                if (obj != null && obj.activeSelf != targetActiveState)
                {
                    obj.SetActive(targetActiveState);
                }
            }
        }
    }
}