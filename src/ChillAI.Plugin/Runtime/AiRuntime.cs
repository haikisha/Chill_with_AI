using System;
using BepInEx.Logging;
using ChillAI.Plugin.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ChillAI.Plugin.Runtime;

internal static class AiRuntime
{
    private static ManualLogSource _logger;
    private static KeyCode _toggleKey;
    private static bool _showOnStartup;
    private static AiPanel _panel;
    private static bool _initialized;
    private static bool _panelCreationAttempted;

    public static void Initialize(ManualLogSource logger, KeyCode toggleKey, bool showOnStartup)
    {
        if (_initialized)
        {
            return;
        }

        _initialized = true;
        _logger = logger;
        _toggleKey = toggleKey;
        _showOnStartup = showOnStartup;
        PlayerLoopDriver.Install(logger);
    }

    public static void Tick()
    {
        if (_panel == null)
        {
            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.name != "RoomScene")
            {
                return;
            }

            if (_panelCreationAttempted)
            {
                return;
            }

            _panelCreationAttempted = true;
            try
            {
                _panel = AiPanel.Create(_showOnStartup, _logger);
                _logger?.LogInfo($"AI panel created in {scene.name}; visible: {_panel.IsVisible}");
            }
            catch (Exception exception)
            {
                _logger?.LogError($"AI panel creation failed: {exception}");
                return;
            }
        }

        if (Input.GetKeyDown(_toggleKey))
        {
            _panel.Toggle();
            _logger?.LogInfo($"AI panel visible: {_panel.IsVisible}");
        }

        if (_panel.IsVisible && Input.GetKeyDown(KeyCode.Escape))
        {
            _panel.Hide();
            _logger?.LogInfo("AI panel closed with Escape");
        }
    }
}
