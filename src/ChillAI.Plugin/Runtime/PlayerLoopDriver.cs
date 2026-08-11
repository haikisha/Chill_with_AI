using System;
using BepInEx.Logging;
using UnityEngine.LowLevel;
using UnityEngine.PlayerLoop;

namespace ChillAI.Plugin.Runtime;

internal static class PlayerLoopDriver
{
    private static ManualLogSource _logger;
    private static bool _installed;
    private static bool _firstTickLogged;

    private struct ChillAiUpdate
    {
    }

    public static void Install(ManualLogSource logger)
    {
        if (_installed)
        {
            return;
        }

        _installed = true;
        _logger = logger;
        Inject("initial");
    }

    private static void Inject(string reason)
    {
        var loop = PlayerLoop.GetCurrentPlayerLoop();
        var phases = loop.subSystemList;
        if (phases == null)
        {
            _logger?.LogError($"PlayerLoop injection failed ({reason}): no phases found");
            return;
        }

        for (var phaseIndex = 0; phaseIndex < phases.Length; phaseIndex++)
        {
            if (phases[phaseIndex].type != typeof(Update))
            {
                continue;
            }

            var phase = phases[phaseIndex];
            var systems = phase.subSystemList ?? Array.Empty<PlayerLoopSystem>();
            foreach (var system in systems)
            {
                if (system.type == typeof(ChillAiUpdate))
                {
                    _logger?.LogInfo($"PlayerLoop already installed ({reason})");
                    return;
                }
            }

            var updatedSystems = new PlayerLoopSystem[systems.Length + 1];
            updatedSystems[0] = new PlayerLoopSystem
            {
                type = typeof(ChillAiUpdate),
                updateDelegate = Tick
            };
            Array.Copy(systems, 0, updatedSystems, 1, systems.Length);
            phase.subSystemList = updatedSystems;
            phases[phaseIndex] = phase;
            loop.subSystemList = phases;
            PlayerLoop.SetPlayerLoop(loop);
            _logger?.LogInfo($"PlayerLoop installed ({reason})");
            return;
        }

        _logger?.LogError($"PlayerLoop injection failed ({reason}): Update phase not found");
    }

    private static void Tick()
    {
        if (!_firstTickLogged)
        {
            _firstTickLogged = true;
            _logger?.LogInfo("PlayerLoop first tick");
        }

        AiRuntime.Tick();
    }
}
