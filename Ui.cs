using Il2CppInterop.Runtime;
using System;
using UnityEngine;

namespace FreedomTarkov
{
    /// <summary>
    /// Unity 组件的非泛型访问。
    ///
    /// IL2CPP 下 `GetComponent&lt;T&gt;` / `AddComponent&lt;T&gt;` 都要求泛型实参
    /// 已被 AOT 实例化，没实例化就是空指针级故障（不可 catch）。
    /// 5.0 的 interop 保留了 `Type` 版重载，配合 `Il2CppType.Of&lt;T&gt;()`（托管侧助手）
    /// 与 `TryCast&lt;T&gt;()` 即可完全避开泛型原生调用。
    /// </summary>
    internal static class Ui
    {
        internal static T Comp<T>(GameObject go) where T : Component
        {
            if (go == null || go.Pointer == IntPtr.Zero) return null;
            try
            {
                var c = go.GetComponent(Il2CppType.Of<T>());
                return c == null ? null : c.TryCast<T>();
            }
            catch { return null; }
        }

        internal static T Add<T>(GameObject go) where T : Component
        {
            if (go == null || go.Pointer == IntPtr.Zero) return null;
            try
            {
                var c = go.AddComponent(Il2CppType.Of<T>());
                return c == null ? null : c.TryCast<T>();
            }
            catch (Exception e)
            {
                Debug.LogError($"[自由塔科夫] 挂载组件 {typeof(T).Name} 失败: {e}");
                return null;
            }
        }

        /// <summary>
        /// 判断一个 interop 对象是否可用。
        ///
        /// ⚠ 不能只写 `obj != null` —— Il2CppObjectBase 没有重载 Unity 的
        ///   「假空对象」比较，代理非空但底层指针失效时 `!= null` 依然为 true，
        ///   接着访问成员就是访问违例（不可捕获，进程直接消失）。
        /// </summary>
        internal static bool Alive(UnityEngine.Object o)
        {
            if (o == null) return false;
            try { return o.Pointer != IntPtr.Zero; }
            catch { return false; }
        }
    }
}
