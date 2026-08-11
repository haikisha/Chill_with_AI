using System;
using System.Threading.Tasks;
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
    private static BridgeClient _bridge;
    private static Task<string> _bridgeConnectionTask;
    private static Task<BridgeChatResult> _chatTask;
    private static bool _initialized;
    private static bool _panelCreationAttempted;
    private static bool _bridgeReady;
    private static bool _shuttingDown;
    private static float _nextConnectAttemptAt;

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
        if (_shuttingDown)
        {
            return;
        }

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
                _panel.MessageSubmitted += SubmitMessage;
                _bridge = new BridgeClient(_logger);
                StartBridgeConnection();
                _logger?.LogInfo($"AI panel created in {scene.name}; visible: {_panel.IsVisible}");
            }
            catch (Exception exception)
            {
                _logger?.LogError($"AI panel creation failed: {exception}");
                return;
            }
        }

        UpdateBridgeConnection();
        UpdateChatRequest();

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

    public static void Shutdown()
    {
        if (_shuttingDown)
        {
            return;
        }

        _shuttingDown = true;
        if (_panel != null)
        {
            _panel.MessageSubmitted -= SubmitMessage;
        }

        _bridge?.Dispose();
        _bridge = null;
    }

    private static void StartBridgeConnection()
    {
        if (_bridge == null || _bridgeConnectionTask != null)
        {
            return;
        }

        _panel.SetBridgeConnecting();
        _bridgeConnectionTask = _bridge.EnsureAvailableAsync();
    }

    private static void UpdateBridgeConnection()
    {
        if (_bridgeConnectionTask == null)
        {
            if (!_bridgeReady && Time.unscaledTime >= _nextConnectAttemptAt)
            {
                StartBridgeConnection();
            }

            return;
        }

        if (!_bridgeConnectionTask.IsCompleted)
        {
            return;
        }

        string error;
        try
        {
            error = _bridgeConnectionTask.GetAwaiter().GetResult();
        }
        catch (Exception exception)
        {
            error = "Bridge connection failed.";
            _logger?.LogWarning($"Bridge connection task failed: {exception.Message}");
        }

        _bridgeConnectionTask = null;
        _bridgeReady = string.IsNullOrEmpty(error);
        if (_bridgeReady)
        {
            _panel.SetBridgeReady();
            _logger?.LogInfo("Bridge connection ready");
            return;
        }

        _panel.SetBridgeUnavailable();
        _nextConnectAttemptAt = Time.unscaledTime + 5f;
        _logger?.LogWarning(error);
    }

    private static void SubmitMessage(string message)
    {
        if (!_bridgeReady || _bridge == null || _chatTask != null)
        {
            _panel.SetRequestPending(false);
            return;
        }

        _panel.SetRequestPending(true);
        _chatTask = _bridge.SendMessageAsync(message);
    }

    private static void UpdateChatRequest()
    {
        if (_chatTask == null || !_chatTask.IsCompleted)
        {
            return;
        }

        BridgeChatResult result;
        try
        {
            result = _chatTask.GetAwaiter().GetResult();
        }
        catch (Exception exception)
        {
            result = BridgeChatResult.Failed("Bridge request failed.", true);
            _logger?.LogWarning($"Bridge chat task failed: {exception.Message}");
        }

        _chatTask = null;
        _panel.SetRequestPending(false);
        if (result.Success)
        {
            _panel.AddAssistantMessage(result.Message);
            return;
        }

        _panel.AddSystemMessage(result.Error);
        if (result.ConnectionLost)
        {
            _bridgeReady = false;
            _panel.SetBridgeUnavailable();
            _nextConnectAttemptAt = Time.unscaledTime + 1f;
        }
    }
}
