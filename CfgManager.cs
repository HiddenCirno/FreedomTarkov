using BepInEx.Configuration;
using ImmersiveRaidTime;
using System;

namespace FreedomTarkov
{
    public class CfgManager
    {
        // 1. 常规配置
        public static ConfigEntry<bool> DisableSnipers;
        public static ConfigEntry<bool> DisableMines;
        public static ConfigEntry<bool> DisableMon50;
        public static ConfigEntry<bool> DisableAirWalls;

        // 2. 迷宫陷阱
        public static ConfigEntry<bool> DisableShootGun;
        public static ConfigEntry<bool> DisableSteam;
        public static ConfigEntry<bool> DisableSpike1;
        public static ConfigEntry<bool> DisableFire;
        public static ConfigEntry<bool> DisableAcid;
        public static ConfigEntry<bool> DisablePotion;

        // 静态事件，用于通知局内实时更新
        public static event Action OnSettingsChanged;

        public static void Initialize(ConfigFile config)
        {
            string section1 = "1. 常规配置 / Common";
            string section2 = "2. 迷宫陷阱 / Labyrinth";

            DisableSnipers = config.Bind(
                section1,
                "移除地图狙击手",
                true,
                new ConfigDescription(
                    CfgLocaleManager.Get("cfg_disable_snipers_desc"),
                    null,
                    new ConfigurationManagerAttributes { DispName = CfgLocaleManager.Get("cfg_disable_snipers_name") }
                )
            );

            DisableMines = config.Bind(
                section1,
                "移除雷区",
                true,
                new ConfigDescription(
                    CfgLocaleManager.Get("cfg_disable_mines_desc"),
                    null,
                    new ConfigurationManagerAttributes { DispName = CfgLocaleManager.Get("cfg_disable_mines_name") }
                )
            );

            DisableMon50 = config.Bind(
                section1,
                "移除阔剑地雷",
                true,
                new ConfigDescription(
                    CfgLocaleManager.Get("cfg_disable_mon50_desc"),
                    null,
                    new ConfigurationManagerAttributes { DispName = CfgLocaleManager.Get("cfg_disable_mon50_name") }
                )
            );

            DisableAirWalls = config.Bind(
                section1,
                "移除空气墙",
                false,
                new ConfigDescription(
                    CfgLocaleManager.Get("cfg_disable_airwalls_desc"),
                    null,
                    new ConfigurationManagerAttributes { DispName = CfgLocaleManager.Get("cfg_disable_airwalls_name") }
                )
            );


            DisableShootGun = config.Bind(
                section2,
                "关闭霰弹枪陷阱",
                false,
                new ConfigDescription(
                    CfgLocaleManager.Get("cfg_disable_shootgun_desc"),
                    null,
                    new ConfigurationManagerAttributes { DispName = CfgLocaleManager.Get("cfg_disable_shootgun_name") }
                )
            );

            DisableSteam = config.Bind(
                section2,
                "关闭蒸气陷阱",
                false,
                new ConfigDescription(
                    CfgLocaleManager.Get("cfg_disable_steam_desc"),
                    null,
                    new ConfigurationManagerAttributes { DispName = CfgLocaleManager.Get("cfg_disable_steam_name") }
                )
            );

            DisableSpike1 = config.Bind(
                section2,
                "关闭喷火陷阱",
                false,
                new ConfigDescription(
                    CfgLocaleManager.Get("cfg_disable_spike1_desc"),
                    null,
                    new ConfigurationManagerAttributes { DispName = CfgLocaleManager.Get("cfg_disable_spike1_name") }
                )
            );

            DisableFire = config.Bind(
                section2,
                "关闭地刺陷阱",
                true,
                new ConfigDescription(
                    CfgLocaleManager.Get("cfg_disable_fire_desc"),
                    null,
                    new ConfigurationManagerAttributes { DispName = CfgLocaleManager.Get("cfg_disable_fire_name") }
                )
            );

            DisableAcid = config.Bind(
                section2,
                "关闭强酸陷阱",
                false,
                new ConfigDescription(
                    CfgLocaleManager.Get("cfg_disable_acid_desc"),
                    null,
                    new ConfigurationManagerAttributes { DispName = CfgLocaleManager.Get("cfg_disable_acid_name") }
                )
            );

            DisablePotion = config.Bind(
                section2,
                "关闭毒液陷阱",
                false,
                new ConfigDescription(
                    CfgLocaleManager.Get("cfg_disable_potion_desc"),
                    null,
                    new ConfigurationManagerAttributes { DispName = CfgLocaleManager.Get("cfg_disable_potion_name") }
                )
            );

            config.SettingChanged += (sender, args) =>
            {
                OnSettingsChanged?.Invoke();
            };
        }
    }
}