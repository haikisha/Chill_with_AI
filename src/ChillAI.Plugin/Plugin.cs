using System;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace ChillAI.Plugin
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    [BepInProcess("Chill With You.exe")]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "com.haikisha.chillai";
        public const string PluginName = "Chill AI";
        public const string PluginVersion = "0.5.0";

        /// <summary>供 Worker 组件复用的 BepInEx 日志器。</summary>
        public static ManualLogSource StaticLogger;

        private void Awake()
        {
            StaticLogger = Logger;
            Logger.LogInfo($"{PluginName} {PluginVersion} loaded");
            InstallTickPatch();
        }

        /// <summary>
        /// 用 Harmony 挂钩游戏自己的每帧方法 RoomGameManager.Update。
        /// 本游戏对 BepInEx 插件/自建组件的 Unity 生命周期消息（Start/Update/OnGUI）
        /// 一律不驱动，但 Harmony 补丁（其他 mod 大量使用）验证过 100% 有效。
        /// </summary>
        private static void InstallTickPatch()
        {
            try
            {
                var gameAsm = AppDomain.CurrentDomain.GetAssemblies()
                    .FirstOrDefault(a => a.GetName().Name == "Assembly-CSharp");
                if (gameAsm == null)
                {
                    StaticLogger?.LogWarning("[ChillAI] 未找到 Assembly-CSharp");
                    return;
                }

                var roomType = gameAsm.GetType("Bulbul.RoomGameManager");
                var updateMethod = roomType?.GetMethod("Update",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (updateMethod == null)
                {
                    StaticLogger?.LogWarning("[ChillAI] 未找到 RoomGameManager.Update");
                    return;
                }

                var harmony = new Harmony(PluginGuid);
                harmony.Patch(updateMethod, postfix: new HarmonyMethod(
                    typeof(Plugin).GetMethod(nameof(TickPostfix), BindingFlags.Static | BindingFlags.NonPublic)));
                StaticLogger?.LogInfo("[ChillAI] 已挂钩 RoomGameManager.Update（每帧驱动）");
            }
            catch (Exception ex)
            {
                StaticLogger?.LogError("[ChillAI] 挂钩失败: " + ex);
            }
        }

        private static void TickPostfix()
        {
            StatusWorker.EnsureInstance();
            StatusWorker.Instance?.Tick();
        }
    }
}
