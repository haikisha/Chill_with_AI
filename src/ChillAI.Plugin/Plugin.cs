using BepInEx;
using ChillAI.Plugin.Runtime;
using UnityEngine;

namespace ChillAI.Plugin;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
[BepInProcess("Chill With You.exe")]
public class Plugin : BaseUnityPlugin
{
    public const string PluginGuid = "com.haikisha.chillai";
    public const string PluginName = "Chill AI";
    public const string PluginVersion = "0.3.0";

    private void Awake()
    {
        var toggleKey = Config.Bind(
            "General",
            "ToggleKey",
            KeyCode.F8,
            "Key used to show or hide the Chill AI window.").Value;

        var showOnStartup = Config.Bind(
            "General",
            "ShowOnStartup",
            false,
            "Show the Chill AI window when the game starts.").Value;

        AiRuntime.Initialize(Logger, toggleKey, showOnStartup);

        Logger.LogInfo($"{PluginName} {PluginVersion} loaded");
        Logger.LogInfo($"PlayerLoop UI requested; show on startup: {showOnStartup}; toggle key: {toggleKey}");
    }

    private void OnDestroy()
    {
        AiRuntime.Shutdown();
    }
}
