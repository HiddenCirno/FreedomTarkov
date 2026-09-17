using BepInEx.Configuration;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using UnityEngine;

namespace FreedomTarkov
{
    /// <summary>
    /// F12 配置菜单的本地化。
    ///
    /// ⚠ 从 `Newtonsoft.Json` 换成了 `System.Text.Json`，原因同 LocaleData.cs ——
    ///   interop 里的 Newtonsoft 是代理壳，`JsonPropertyAttribute` 不是特性类。
    /// </summary>
    public static class CfgLocaleManager
    {
        public static ConfigEntry<string> CurrentLanguage;

        private static readonly Dictionary<string, Dictionary<string, string>> _loadedTranslations
            = new Dictionary<string, Dictionary<string, string>>();

        private const string FallbackLangName = "English";

        public static void Initialize(ConfigFile config)
        {
            string dirPath = Path.Combine(PluginsCore.pluginDir, "locales");

            _loadedTranslations.Clear();
            List<string> availableLanguages = new List<string>();

            if (!Directory.Exists(dirPath))
            {
                Debug.LogWarning($"[自由塔科夫] 本地化目录不存在: {dirPath}");
            }
            else
            {
                string[] jsonFiles = Directory.GetFiles(dirPath, "*.json");
                foreach (string file in jsonFiles)
                {
                    try
                    {
                        string json = File.ReadAllText(file);
                        // Newtonsoft → System.Text.Json
                        LocaleData data = JsonSerializer.Deserialize<LocaleData>(json);

                        if (data != null && !string.IsNullOrEmpty(data.Language) && data.Translate != null)
                        {
                            _loadedTranslations[data.Language] = data.Translate;
                            availableLanguages.Add(data.Language);
                        }
                    }
                    catch (Exception e)
                    {
                        // 原版用 Console.WriteLine，进了 IL2CPP 那是黑洞 —— 日志里什么都看不到
                        Debug.LogError($"[自由塔科夫] 本地化文件读取失败 ({file}): {e.Message}");
                    }
                }
            }

            if (availableLanguages.Count == 0)
            {
                availableLanguages.Add(FallbackLangName);
                _loadedTranslations[FallbackLangName] = new Dictionary<string, string>();
            }

            CurrentLanguage = config.Bind(
                "Language / 语言",
                "Menu Language / 配置菜单语言",
                availableLanguages.Contains(FallbackLangName) ? FallbackLangName : availableLanguages[0],
                new ConfigDescription(
                    "Change Configuration menu's language (Requires game restart). / " +
                    "更改 F12 配置菜单的显示语言（需要重启游戏生效）。",
                    new AcceptableValueList<string>(availableLanguages.ToArray())));
        }

        public static string Get(string key)
        {
            if (CurrentLanguage != null &&
                _loadedTranslations.TryGetValue(CurrentLanguage.Value, out var currentDict))
            {
                if (currentDict.TryGetValue(key, out var text)) return text;
            }

            if (_loadedTranslations.TryGetValue(FallbackLangName, out var fallbackDict))
            {
                if (fallbackDict.TryGetValue(key, out var fallbackText)) return fallbackText;
            }

            return key;
        }
    }
}
