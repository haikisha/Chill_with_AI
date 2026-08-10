using BepInEx;
using UnityEngine;

namespace ChillAI.Plugin;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
[BepInProcess("Chill With You.exe")]
public sealed class Plugin : BaseUnityPlugin
{
    public const string PluginGuid = "com.haikisha.chillai";
    public const string PluginName = "Chill AI";
    public const string PluginVersion = "0.1.0";

    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
        Logger.LogInfo($"{PluginName} {PluginVersion} loaded");
    }
}
