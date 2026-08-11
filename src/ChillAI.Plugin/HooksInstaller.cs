using System;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace ChillAI.Plugin
{
    /// <summary>
    /// 自动写入 ~/.codex/hooks.json，把钩子命令路径指向插件所在目录的 codex-hook.ps1。
    /// 跨机器通用：不需要用户手动改任何绝对路径。
    /// 若 ~/.codex/hooks.json 已存在且不是本插件的（不含 codex-hook.ps1），则不覆盖。
    /// </summary>
    public static class HooksInstaller
    {
        private static readonly string[] Events =
        {
            "SessionStart", "UserPromptSubmit", "PostToolUse",
            "PermissionRequest", "Stop", "SessionEnd"
        };

        public static void EnsureHooksJson()
        {
            var codexHome = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".codex");
            var hooksPath = Path.Combine(codexHome, "hooks.json");

            var pluginDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            if (string.IsNullOrEmpty(pluginDir))
            {
                return;
            }
            var scriptPath = Path.Combine(pluginDir, "codex-hook.ps1");
            if (!File.Exists(scriptPath))
            {
                Log($"未找到 codex-hook.ps1（{scriptPath}），跳过 hooks.json 写入");
                return;
            }

            if (File.Exists(hooksPath))
            {
                var existing = File.ReadAllText(hooksPath);
                if (!existing.Contains("codex-hook.ps1"))
                {
                    Log("检测到已有其他插件的 hooks.json，为避免冲突不覆盖。");
                    return;
                }
            }

            try
            {
                Directory.CreateDirectory(codexHome);
                File.WriteAllText(hooksPath, BuildJson(scriptPath));
                Log(File.Exists(hooksPath) ? "已更新 ~/.codex/hooks.json（钩子路径指向插件目录）" : "已写入 ~/.codex/hooks.json");
            }
            catch (Exception ex)
            {
                Log("写入 hooks.json 失败: " + ex.Message);
            }
        }

        private static string BuildJson(string scriptPath)
        {
            var cmd = $"powershell -NoProfile -ExecutionPolicy Bypass -File \"{scriptPath}\" -EventName ";
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("{");
            sb.AppendLine("  \"hooks\": {");
            for (int i = 0; i < Events.Length; i++)
            {
                var evt = Events[i];
                sb.AppendLine($"    \"{evt}\": [");
                sb.AppendLine("      {");
                sb.AppendLine("        \"hooks\": [");
                sb.AppendLine("          {");
                sb.AppendLine($"            \"type\": \"command\",");
                sb.AppendLine($"            \"command\": \"{cmd + evt}\",");
                sb.AppendLine("            \"timeout\": 3");
                sb.AppendLine("          }");
                sb.AppendLine("        ]");
                sb.AppendLine("      }");
                if (i < Events.Length - 1)
                {
                    sb.AppendLine("    ],");
                }
                else
                {
                    sb.AppendLine("    ]");
                }
            }
            sb.AppendLine("  }");
            sb.AppendLine("}");
            return sb.ToString();
        }

        private static void Log(string message)
        {
            Debug.Log("[ChillAI] " + message);
            Plugin.StaticLogger?.LogInfo("[ChillAI] " + message);
        }
    }
}
