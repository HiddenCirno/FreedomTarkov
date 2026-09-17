using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace FreedomTarkov
{
    /// <summary>
    /// 本地化文件定义。
    ///
    /// ⚠ 从 `Newtonsoft.Json` 换成了 `System.Text.Json`，原因同 WeaponBuildMaster：
    ///   `BepInEx/interop/Newtonsoft.Json.dll` 是 Il2CppInterop 生成的**代理壳**，
    ///   里面的 `JsonPropertyAttribute` 并不继承 `System.Attribute`，
    ///   拿来做特性标注会直接编译失败（error CS0616）。
    ///   `System.Text.Json` 是 .NET 6 共享框架自带的真库，可以放心用。
    /// </summary>
    public class LocaleData
    {
        [JsonPropertyName("Language")]
        public string Language { get; set; }

        [JsonPropertyName("Translate")]
        public Dictionary<string, string> Translate { get; set; }
    }
}
