using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace ChillAI.Plugin
{
    /// <summary>
    /// 轮询 Bridge 状态的工作组件。
    /// 不依赖 Unity 生命周期消息（本游戏不驱动插件的 Start/Update），
    /// 由 Plugin 通过 Harmony 挂钩 RoomGameManager.Update 每帧驱动 Tick()。
    /// OnGUI 浮层保留尝试（若仍不渲染，后续换 Win32 悬浮窗方案）。
    /// </summary>
    public sealed class StatusWorker : MonoBehaviour
    {
        public static StatusWorker Instance { get; private set; }

        private const string BridgeBaseUrl = "http://127.0.0.1:17860";
        private const float PollIntervalSeconds = 1f;
        private const float HeartbeatIntervalSeconds = 15f;

        // Win32 虚拟键码：F10 = 0x79（F9 被 Chill Env Sync 占用）
        private const int VK_F10 = 0x79;

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        private CodexStatusClient _client;
        private string _lastLoggedState = "";
        private bool _overlayVisible = true;
        private bool _keyWasDown;
        private float _lastHeartbeatTime;
        private int _lastTickedFrame = -1;

        private void Log(string message)
        {
            Debug.Log("[ChillAI] " + message);
            Plugin.StaticLogger?.LogInfo("[ChillAI] " + message);
        }

        /// <summary>由 Harmony 补丁调用：确保 Worker 存在。</summary>
        public static void EnsureInstance()
        {
            if (Instance != null)
            {
                return;
            }
            var go = new GameObject("ChillAI_Worker");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<StatusWorker>();
            Plugin.StaticLogger?.LogInfo("[ChillAI] Worker 已创建");
        }

        private void OnEnable()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            if (_client == null)
            {
                _client = new CodexStatusClient(BridgeBaseUrl, PollIntervalSeconds);
            }
            Log("StatusWorker OnEnable 触发");
        }

        private void Start()
        {
            Log($"StatusWorker Start，轮询 {BridgeBaseUrl}（F10 切换浮层）");
        }

        /// <summary>
        /// 核心心跳：轮询 + F10 + 状态日志。
        /// 可能被 Harmony 补丁和 Unity Update 各调一次，用帧号去重。
        /// </summary>
        public void Tick()
        {
            if (_client == null)
            {
                return;
            }
            if (Time.frameCount == _lastTickedFrame)
            {
                return;
            }
            _lastTickedFrame = Time.frameCount;

            _client.Update();

            // F10 切换浮层（Win32 原生读键 + 下降沿检测）
            bool keyDown = (GetAsyncKeyState(VK_F10) & 0x8000) != 0;
            if (keyDown && !_keyWasDown)
            {
                _overlayVisible = !_overlayVisible;
                Log("调试浮层 " + (_overlayVisible ? "显示" : "隐藏"));
            }
            _keyWasDown = keyDown;

            // 心跳：证明 Tick 在跑（每 15 秒一条）
            if (Time.unscaledTime - _lastHeartbeatTime >= HeartbeatIntervalSeconds)
            {
                _lastHeartbeatTime = Time.unscaledTime;
                var hb = _client.Current;
                Log($"心跳: connected={hb.Connected}, state={hb.State}, error={hb.Error}");
            }

            // 状态变化日志
            var snap = _client.Current;
            if (snap.Connected && snap.State != _lastLoggedState)
            {
                _lastLoggedState = snap.State;
                Log($"状态 -> {snap.State} (lastEvent={snap.LastEvent}, detail={snap.Detail})");
            }
        }

        private void Update()
        {
            Tick();
        }

        private void OnGUI()
        {
            if (!_overlayVisible)
            {
                return;
            }

            var snap = _client?.Current;
            var style = new GUIStyle(GUI.skin.box)
            {
                fontSize = 15,
                alignment = TextAnchor.UpperLeft,
                padding = new RectOffset(12, 12, 8, 8)
            };

            string display;
            if (snap != null && snap.Connected)
            {
                display = "Codex: " + StateToChinese(snap.State)
                          + "\n事件: " + (string.IsNullOrEmpty(snap.LastEvent) ? "-" : snap.LastEvent)
                          + "  | 距今 " + snap.SecondsSinceLastEvent + "s"
                          + (string.IsNullOrEmpty(snap.Detail) ? "" : "\n" + Truncate(snap.Detail, 44));
            }
            else
            {
                display = "Codex: Bridge 未连接\n" + (snap == null ? "" : Truncate(snap.Error, 44));
            }

            style.normal.textColor = StateColor(snap);
            GUI.Box(new Rect(10, 10, 360, 100), display, style);
        }

        private static string StateToChinese(string state)
        {
            switch (state)
            {
                case "working": return "正在工作";
                case "justdone": return "刚完成任务";
                case "waiting": return "休息 / 待命中";
                case "waitingreview": return "等待审批";
                case "idle": return "空闲";
                default: return state;
            }
        }

        private static Color StateColor(CodexStatusClient.Snapshot snap)
        {
            if (snap == null || !snap.Connected)
            {
                return new Color(0.9f, 0.3f, 0.3f); // 红：未连接
            }
            switch (snap.State)
            {
                case "working": return new Color(1f, 0.55f, 0.1f);         // 橙：干活中
                case "justdone": return new Color(1f, 0.84f, 0f);          // 金：刚完成
                case "waiting": return new Color(0.2f, 0.75f, 0.35f);      // 绿：休息
                case "waitingreview": return new Color(0.1f, 0.75f, 0.8f); // 青：等你审批
                case "idle": return new Color(0.6f, 0.6f, 0.6f);           // 灰：空闲
                default: return Color.white;
            }
        }

        private static string Truncate(string text, int max)
        {
            if (string.IsNullOrEmpty(text) || text.Length <= max)
            {
                return text;
            }
            return text.Substring(0, max) + "...";
        }
    }
}
